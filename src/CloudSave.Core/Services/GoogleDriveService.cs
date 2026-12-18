using CloudSave.Core.Configuration;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Flows;
using Google.Apis.Auth.OAuth2.Responses;
using Google.Apis.Drive.v3;
using Google.Apis.Services;
using Google.Apis.Util.Store;
using DriveFile = Google.Apis.Drive.v3.Data.File;
using CloudSave.Core.Localization;

namespace CloudSave.Core.Services;

/// <summary>Cuenta de Google conectada.</summary>
public sealed record DriveAccount(string Email, string DisplayName);

/// <summary>
/// Acceso a Google Drive. Autentica una sola vez (no en cada llamada, como el código
/// antiguo) y todas las operaciones son asíncronas para no congelar la interfaz.
/// </summary>
public sealed class GoogleDriveService
{
    public const string FolderMimeType = "application/vnd.google-apps.folder";
    private const string UserKey = "cloudsave-user";

    private readonly GoogleOptions _options;
    private readonly FileDataStore _tokenStore;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private readonly bool _allowInteractiveLogin;
    private DriveService? _service;
    private UserCredential? _credential;
    // Con qué claves y qué token se creó _service: si cambian (otra cuenta, claves
    // propias, sesión cerrada desde la interfaz…) se vuelve a crear.
    private string? _serviceClientId;
    private DateTime? _serviceTokenStamp;

    /// <param name="allowInteractiveLogin">
    /// false en el servicio: sin sesión guardada no se abre el navegador (no hay nadie
    /// para aceptar el permiso), sino que se pide iniciar sesión desde la interfaz.
    /// </param>
    public GoogleDriveService(GoogleOptions options, bool allowInteractiveLogin = true)
    {
        _options = options;
        _allowInteractiveLogin = allowInteractiveLogin;
        // Ruta absoluta (fullPath: true): el token queda en ~/.config/CloudSave/google-token,
        // una carpeta con permisos 700 (ver AppPaths.GoogleTokenDir)
        _tokenStore = new FileDataStore(AppPaths.GoogleTokenDir, fullPath: true);
    }

    public bool IsConfigured => _options.IsConfigured;

    /// <summary>
    /// Se llama con la dirección de inicio de sesión de Google al abrir el navegador, para
    /// mostrarla por si el navegador no se abre (o se abre en otra ventana).
    /// </summary>
    public Action<string>? LoginUrlReady { get; set; }

    /// <summary>¿Hay un token guardado de una sesión anterior?</summary>
    public bool HasStoredToken => TokenStamp() != null;

    /// <summary>Fecha del último cambio del token guardado (null si no hay sesión).</summary>
    private static DateTime? TokenStamp()
    {
        var dir = AppPaths.GoogleTokenDir;
        DateTime? latest = null;
        foreach (var file in Directory.EnumerateFiles(dir))
        {
            var t = File.GetLastWriteTimeUtc(file);
            if (latest == null || t > latest) latest = t;
        }
        return latest;
    }

    /// <summary>
    /// Devuelve el servicio autenticado con la sesión guardada. Nunca abre el navegador: si no
    /// hay sesión o ya no sirve, lanza <see cref="SessionExpiredException"/> (iniciar sesión es
    /// solo cosa de <see cref="SignInAsync"/>, cuando el usuario pulsa «Conectar»).
    /// </summary>
    public Task<DriveService> GetServiceAsync(CancellationToken ct = default) => GetServiceCoreAsync(interactive: false, ct);

    /// <summary>
    /// Inicia sesión: si la sesión guardada no sirve, abre el navegador para que el usuario
    /// elija su cuenta de Google y dé permiso. Devuelve la cuenta conectada.
    /// </summary>
    public async Task<DriveAccount> SignInAsync(CancellationToken ct = default)
    {
        await GetServiceCoreAsync(interactive: _allowInteractiveLogin, ct).ConfigureAwait(false);
        return await GetAccountAsync(ct).ConfigureAwait(false);
    }

    private string NoSessionMessage => _allowInteractiveLogin
        ? L.T("No hay sesión de Google Drive. Pulsa «Conectar» en Ajustes.")
        : L.T("No hay sesión de Google Drive. Abre CloudSave y pulsa «Conectar».");

    private string ExpiredMessage => _allowInteractiveLogin
        ? L.T("La sesión de Google ha caducado o se ha retirado el permiso desde tu cuenta. Vuelve a conectar Google Drive.")
        : L.T("La sesión de Google ha caducado o se ha retirado el permiso. Abre CloudSave y vuelve a conectar Google Drive.");

    private async Task<DriveService> GetServiceCoreAsync(bool interactive, CancellationToken ct)
    {
        if (_service != null && IsCurrent()) return _service;
        if (!IsConfigured)
            throw new CloudSaveException(
                L.T("CloudSave no tiene claves de Google. Ponlas en Ajustes → «Usar mis propias claves»."));

        if (!interactive && !HasStoredToken)
            throw new SessionExpiredException(NoSessionMessage);

        await _lock.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            if (_service != null && IsCurrent()) return _service;
            DropService();

            // PKCE: el código que vuelve a localhost no sirve sin el secreto generado aquí
            var flow = new PkceGoogleAuthorizationCodeFlow(new GoogleAuthorizationCodeFlow.Initializer
            {
                ClientSecrets = new ClientSecrets { ClientId = _options.ClientId, ClientSecret = _options.ClientSecret },
                Scopes = new[] { DriveService.Scope.DriveFile },
                DataStore = _tokenStore,
                // Muestra siempre el selector de cuentas: si el navegador tiene varias
                // sesiones de Google, el usuario elige con cuál guardar las partidas.
                Prompt = "select_account",
            });

            // Primero la sesión guardada, comprobando que sirve (se renueva si caducó)
            var hadSession = HasStoredToken;
            _credential = await LoadStoredCredentialAsync(flow, ct).ConfigureAwait(false);
            if (_credential == null)
            {
                if (!interactive)
                    throw new SessionExpiredException(hadSession ? ExpiredMessage : NoSessionMessage);
                _credential = await new AuthorizationCodeInstalledApp(flow, new UrlReportingReceiver(LoginUrlReady))
                    .AuthorizeAsync(UserKey, ct).ConfigureAwait(false);
            }

            _service = new DriveService(new BaseClientService.Initializer
            {
                HttpClientInitializer = _credential,
                ApplicationName = "CloudSave",
            });
            _serviceClientId = _options.ClientId;
            _serviceTokenStamp = TokenStamp();
            return _service;
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>
    /// Credencial de la sesión guardada, renovada si hacía falta, o null si no hay sesión o
    /// ya no sirve (en ese caso se borra el token, para que «Conectar» abra el navegador).
    /// Sin conexión, el error de red se propaga: no se borra nada.
    /// </summary>
    private async Task<UserCredential?> LoadStoredCredentialAsync(IAuthorizationCodeFlow flow, CancellationToken ct)
    {
        TokenResponse? token;
        try
        {
            token = await flow.LoadTokenAsync(UserKey, ct).ConfigureAwait(false);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            token = null; // token ilegible
        }

        if (token == null || string.IsNullOrEmpty(token.RefreshToken))
        {
            if (HasStoredToken) await _tokenStore.ClearAsync().ConfigureAwait(false);
            return null;
        }

        var credential = new UserCredential(flow, UserKey, token);
        try
        {
            await credential.GetAccessTokenForRequestAsync(cancellationToken: ct).ConfigureAwait(false);
            return credential;
        }
        catch (Exception e) when (IsSessionRejected(e))
        {
            await _tokenStore.ClearAsync().ConfigureAwait(false);
            return null;
        }
    }

    /// <summary>
    /// ¿Ha rechazado Google la sesión (permiso retirado, token caducado o de otras claves)?
    /// Un error de red no cuenta: la sesión puede seguir siendo buena.
    /// </summary>
    public static bool IsSessionRejected(Exception e) => e switch
    {
        SessionExpiredException => true,
        TokenResponseException t => t.Error?.Error is "invalid_grant" or "invalid_client" or "unauthorized_client",
        // La credencial lo lanza cuando no ha podido renovar el token (ver UserCredential)
        InvalidOperationException { InnerException: null } i => i.Message.Contains("could not be refreshed", StringComparison.OrdinalIgnoreCase),
        AggregateException a => a.InnerExceptions.Any(IsSessionRejected),
        _ => e.InnerException != null && IsSessionRejected(e.InnerException),
    };

    /// <summary>
    /// Olvida la sesión que Google ha rechazado (sin intentar revocarla: ya no vale), para que
    /// la próxima vez «Conectar» abra el navegador.
    /// </summary>
    public async Task ForgetRejectedSessionAsync()
    {
        await _lock.WaitAsync().ConfigureAwait(false);
        try
        {
            DropService();
            await _tokenStore.ClearAsync().ConfigureAwait(false);
        }
        finally
        {
            _lock.Release();
        }
    }

    private bool IsCurrent()
    {
        if (_serviceClientId != _options.ClientId) return false;
        var stamp = TokenStamp();
        if (stamp == null) return false;        // se cerró la sesión (p. ej. desde la interfaz)
        if (stamp == _serviceTokenStamp) return true;
        // El token cambió: puede ser una renovación normal (la hace la propia credencial)
        // o un inicio de sesión con otra cuenta desde otro proceso. Se vuelve a cargar.
        return false;
    }

    private void DropService()
    {
        // Sin Dispose: otra operación (p. ej. una subida en curso) puede seguir usándolo
        _service = null;
        _credential = null;
    }

    /// <summary>Correo y nombre de la cuenta de Google conectada (con la sesión guardada).</summary>
    public async Task<DriveAccount> GetAccountAsync(CancellationToken ct = default)
    {
        var service = await GetServiceAsync(ct).ConfigureAwait(false);
        var request = service.About.Get();
        request.Fields = "user(emailAddress, displayName)";
        var about = await request.ExecuteAsync(ct).ConfigureAwait(false);
        return new DriveAccount(about.User?.EmailAddress ?? "", about.User?.DisplayName ?? "");
    }

    /// <summary>
    /// Cierra la sesión: revoca el permiso en Google (lo mejor posible: sin conexión solo
    /// se borra el token local) y borra el token guardado.
    /// </summary>
    public async Task SignOutAsync()
    {
        await _lock.WaitAsync().ConfigureAwait(false);
        try
        {
            var credential = _credential;
            if (credential == null && HasStoredToken && IsConfigured)
            {
                try
                {
                    var flow = new GoogleAuthorizationCodeFlow(new GoogleAuthorizationCodeFlow.Initializer
                    {
                        ClientSecrets = new ClientSecrets { ClientId = _options.ClientId, ClientSecret = _options.ClientSecret },
                        Scopes = new[] { DriveService.Scope.DriveFile },
                        DataStore = _tokenStore,
                    });
                    var token = await flow.LoadTokenAsync(UserKey, CancellationToken.None).ConfigureAwait(false);
                    if (token != null) credential = new UserCredential(flow, UserKey, token);
                }
                catch { /* token ilegible: basta con borrarlo */ }
            }

            if (credential != null)
            {
                try
                {
                    using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                    await credential.RevokeTokenAsync(cts.Token).ConfigureAwait(false);
                }
                catch { /* sin conexión o ya revocado */ }
            }

            DropService();
            await _tokenStore.ClearAsync().ConfigureAwait(false);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<string> CreateFolderAsync(string name, string parentId, CancellationToken ct = default)
    {
        var service = await GetServiceAsync(ct).ConfigureAwait(false);
        var folder = new DriveFile { Name = name, MimeType = FolderMimeType, Parents = new[] { parentId } };
        var request = service.Files.Create(folder);
        request.Fields = "id";
        var created = await request.ExecuteAsync(ct).ConfigureAwait(false);
        return created.Id;
    }

    public async Task RenameAsync(string fileId, string newName, CancellationToken ct = default)
    {
        var service = await GetServiceAsync(ct).ConfigureAwait(false);
        await service.Files.Update(new DriveFile { Name = newName }, fileId).ExecuteAsync(ct).ConfigureAwait(false);
    }

    /// <summary>Descripción de un archivo o carpeta (null si no tiene).</summary>
    public async Task<string?> GetDescriptionAsync(string fileId, CancellationToken ct = default)
    {
        var service = await GetServiceAsync(ct).ConfigureAwait(false);
        var request = service.Files.Get(fileId);
        request.Fields = "description";
        return (await request.ExecuteAsync(ct).ConfigureAwait(false)).Description;
    }

    public async Task SetDescriptionAsync(string fileId, string description, CancellationToken ct = default)
    {
        var service = await GetServiceAsync(ct).ConfigureAwait(false);
        await service.Files.Update(new DriveFile { Description = description }, fileId).ExecuteAsync(ct).ConfigureAwait(false);
    }

    public async Task DeleteAsync(string fileId, CancellationToken ct = default)
    {
        var service = await GetServiceAsync(ct).ConfigureAwait(false);
        await service.Files.Delete(fileId).ExecuteAsync(ct).ConfigureAwait(false);
    }

    /// <summary>¿Existe la carpeta (y no está en la papelera)?</summary>
    public async Task<bool> FolderExistsAsync(string folderId, CancellationToken ct = default)
    {
        var service = await GetServiceAsync(ct).ConfigureAwait(false);
        try
        {
            var request = service.Files.Get(folderId);
            request.Fields = "id, trashed";
            var file = await request.ExecuteAsync(ct).ConfigureAwait(false);
            return file.Trashed != true;
        }
        catch (Google.GoogleApiException e) when (e.HttpStatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return false;
        }
    }

    public Task<IReadOnlyList<DriveFile>> ListFoldersAsync(string parentId, CancellationToken ct = default) =>
        ListAsync($"mimeType='{FolderMimeType}' and '{Escape(parentId)}' in parents and trashed=false", ct);

    public Task<IReadOnlyList<DriveFile>> ListFilesAsync(string parentId, CancellationToken ct = default) =>
        ListAsync($"mimeType!='{FolderMimeType}' and '{Escape(parentId)}' in parents and trashed=false", ct);

    public async Task<string> UploadFileAsync(Stream content, string fileName, string mimeType,
        string parentId, IDictionary<string, string>? appProperties = null, CancellationToken ct = default)
    {
        var service = await GetServiceAsync(ct).ConfigureAwait(false);
        var file = new DriveFile { Name = fileName, Parents = new[] { parentId }, AppProperties = appProperties };
        var request = service.Files.Create(file, content, mimeType);
        request.Fields = "id";
        var progress = await request.UploadAsync(ct).ConfigureAwait(false);
        if (progress.Status != Google.Apis.Upload.UploadStatus.Completed)
            throw progress.Exception ?? new IOException(L.T($"No se pudo subir {fileName}"));
        return request.ResponseBody.Id;
    }

    public async Task DownloadAsync(string fileId, Stream destination, CancellationToken ct = default)
    {
        var service = await GetServiceAsync(ct).ConfigureAwait(false);
        var progress = await service.Files.Get(fileId).DownloadAsync(destination, ct).ConfigureAwait(false);
        if (progress.Status != Google.Apis.Download.DownloadStatus.Completed)
            throw progress.Exception ?? new IOException(L.T($"No se pudo descargar el archivo {fileId}"));
    }

    private async Task<IReadOnlyList<DriveFile>> ListAsync(string query, CancellationToken ct)
    {
        var service = await GetServiceAsync(ct).ConfigureAwait(false);
        var result = new List<DriveFile>();
        string? pageToken = null;
        do
        {
            var request = service.Files.List();
            request.Q = query;
            request.Fields = "nextPageToken, files(id, name, size, mimeType, modifiedTime, appProperties, description)";
            request.PageToken = pageToken;
            var page = await request.ExecuteAsync(ct).ConfigureAwait(false);
            result.AddRange(page.Files);
            pageToken = page.NextPageToken;
        } while (pageToken != null);
        return result;
    }

    /// <summary>Escapa comillas y barras para las consultas "q" de Drive.</summary>
    private static string Escape(string value) => value.Replace("\\", "\\\\").Replace("'", "\\'");
}

/// <summary>Como LocalServerCodeReceiver, pero además avisa de la dirección que abre.</summary>
internal sealed class UrlReportingReceiver(Action<string>? onUrl) : LocalServerCodeReceiver
{
    protected override bool OpenBrowser(string url)
    {
        try { base.OpenBrowser(url); }
        catch { /* sin navegador: el usuario puede abrir la dirección a mano */ }
        onUrl?.Invoke(url);
        // true: si se devuelve false la librería abandona el inicio de sesión, y aún se
        // puede completar copiando la dirección en el navegador.
        return true;
    }
}
