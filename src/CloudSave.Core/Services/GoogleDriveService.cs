using CloudSave.Core.Configuration;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Drive.v3;
using Google.Apis.Services;
using Google.Apis.Util.Store;
using DriveFile = Google.Apis.Drive.v3.Data.File;

namespace CloudSave.Core.Services;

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

    /// <param name="allowInteractiveLogin">
    /// false en el servicio: sin sesión guardada no se abre el navegador (no hay nadie
    /// para aceptar el permiso), sino que se pide iniciar sesión desde la interfaz.
    /// </param>
    public GoogleDriveService(GoogleOptions options, bool allowInteractiveLogin = true)
    {
        _options = options;
        _allowInteractiveLogin = allowInteractiveLogin;
        // Ruta absoluta (fullPath: true): el token queda en ~/.config/CloudSave/google-token
        _tokenStore = new FileDataStore(AppPaths.GoogleTokenDir, fullPath: true);
    }

    public bool IsConfigured => _options.IsConfigured;

    /// <summary>¿Hay un token guardado de una sesión anterior?</summary>
    public bool HasStoredToken =>
        Directory.Exists(AppPaths.GoogleTokenDir) &&
        Directory.EnumerateFiles(AppPaths.GoogleTokenDir).Any();

    /// <summary>
    /// Devuelve el servicio autenticado. La primera vez abre el navegador para que el
    /// usuario dé permiso; después reutiliza el token guardado.
    /// </summary>
    public async Task<DriveService> GetServiceAsync(CancellationToken ct = default)
    {
        if (_service != null) return _service;
        if (!IsConfigured)
            throw new InvalidOperationException(
                $"Faltan Google:ClientId y Google:ClientSecret en {AppPaths.SettingsFile}");

        if (!_allowInteractiveLogin && !HasStoredToken)
            throw new CloudSaveException("No hay sesión de Google Drive. Abre CloudSave y pulsa «Conectar».");

        await _lock.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            if (_service != null) return _service;

            var credential = await GoogleWebAuthorizationBroker.AuthorizeAsync(
                new ClientSecrets { ClientId = _options.ClientId, ClientSecret = _options.ClientSecret },
                new[] { DriveService.Scope.DriveFile },
                UserKey, ct, _tokenStore).ConfigureAwait(false);

            _service = new DriveService(new BaseClientService.Initializer
            {
                HttpClientInitializer = credential,
                ApplicationName = "CloudSave",
            });
            return _service;
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>Cierra la sesión: borra el token guardado.</summary>
    public async Task SignOutAsync()
    {
        _service?.Dispose();
        _service = null;
        await _tokenStore.ClearAsync().ConfigureAwait(false);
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
            throw progress.Exception ?? new IOException($"No se pudo subir {fileName}");
        return request.ResponseBody.Id;
    }

    public async Task DownloadAsync(string fileId, Stream destination, CancellationToken ct = default)
    {
        var service = await GetServiceAsync(ct).ConfigureAwait(false);
        var progress = await service.Files.Get(fileId).DownloadAsync(destination, ct).ConfigureAwait(false);
        if (progress.Status != Google.Apis.Download.DownloadStatus.Completed)
            throw progress.Exception ?? new IOException($"No se pudo descargar el archivo {fileId}");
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
            request.Fields = "nextPageToken, files(id, name, size, mimeType, modifiedTime, appProperties)";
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
