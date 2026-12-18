using CloudSave.Core.Configuration;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CloudSave.Core.Localization;

namespace CloudSave.Desktop.ViewModels;

/// <summary>
/// «Usar mis propias claves»: el usuario puede usar su propio proyecto de Google Cloud y
/// su propia aplicación de Twitch (IGDB) en lugar de las que vienen con CloudSave.
/// Se guardan en ~/.config/CloudSave/appsettings.json con permisos 600.
/// </summary>
public partial class KeysEditorViewModel : ObservableObject
{
    private const string GoogleIdSuffix = ".apps.googleusercontent.com";

    private readonly ApiKeys? _originalGoogle;
    private readonly ApiKeys? _originalIgdb;
    private readonly string _file;

    /// <summary>Se dispara para cerrar la ventana; true si se guardó algo.</summary>
    public event Action<bool>? CloseRequested;

    public KeysEditorViewModel(GoogleOptions google, IgdbOptions igdb, string? file = null)
    {
        _file = file ?? AppPaths.SettingsFile;
        (_originalGoogle, _originalIgdb) = UserKeys.Read(_file);
        _googleClientId = _originalGoogle?.ClientId ?? "";
        _googleClientSecret = _originalGoogle?.ClientSecret ?? "";
        _igdbClientId = _originalIgdb?.ClientId ?? "";
        _igdbClientSecret = _originalIgdb?.ClientSecret ?? "";
        HasBundledGoogle = google.Source == KeySource.Bundled || (google.Source == KeySource.User && BundledHas("Google"));
        HasBundledIgdb = igdb.Source == KeySource.Bundled || (igdb.Source == KeySource.User && BundledHas("Igdb"));
    }

    private static bool BundledHas(string section) =>
        (section == "Google" ? BundledKeys.Google : BundledKeys.Igdb) != null;

    public bool HasBundledGoogle { get; }
    public bool HasBundledIgdb { get; }

    public string GoogleHint => HasBundledGoogle
        ? L.T("Opcional: CloudSave ya trae claves de Google. Déjalo vacío para usar esas.")
        : L.T("CloudSave no trae claves de Google: sin ellas no se puede sincronizar.");
    public string IgdbHint => HasBundledIgdb
        ? L.T("Opcional: CloudSave ya trae claves de IGDB. Déjalo vacío para usar esas.")
        : L.T("Opcional: solo sirven para descargar las portadas de los juegos.");

    public string FileLocation => L.T($"Se guardan solo en este equipo, en {_file} (solo tu usuario puede leerlo).");

    [ObservableProperty] private string _googleClientId;
    [ObservableProperty] private string _googleClientSecret;
    [ObservableProperty] private string _igdbClientId;
    [ObservableProperty] private string _igdbClientSecret;
    [ObservableProperty] private string? _error;

    /// <summary>¿Cambiaron las claves de Google? (La sesión actual deja de valer.)</summary>
    public bool GoogleChanged { get; private set; }
    public bool IgdbChanged { get; private set; }

    public bool HasOwnKeys => _originalGoogle != null || _originalIgdb != null;

    [RelayCommand]
    private void Save()
    {
        Error = null;
        if (!TryRead("Google", GoogleClientId, GoogleClientSecret, out var google) ||
            !TryRead("IGDB", IgdbClientId, IgdbClientSecret, out var igdb))
            return;

        if (google != null && !google.ClientId.EndsWith(GoogleIdSuffix, StringComparison.Ordinal))
        {
            Error = L.T($"El ID de cliente de Google termina en «{GoogleIdSuffix}». Revisa que lo has copiado entero.");
            return;
        }

        Store(google, igdb);
    }

    /// <summary>Vuelve a las claves que vienen con CloudSave.</summary>
    [RelayCommand]
    private void RemoveOwnKeys() => Store(null, null);

    [RelayCommand]
    private void Cancel() => CloseRequested?.Invoke(false);

    private void Store(ApiKeys? google, ApiKeys? igdb)
    {
        try
        {
            UserKeys.Save(google, igdb, _file);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            Error = L.T($"No se pudieron guardar: {e.Message}");
            return;
        }
        GoogleChanged = google != _originalGoogle;
        IgdbChanged = igdb != _originalIgdb;
        CloseRequested?.Invoke(GoogleChanged || IgdbChanged);
    }

    private bool TryRead(string api, string id, string secret, out ApiKeys? keys)
    {
        id = id.Trim();
        secret = secret.Trim();
        keys = null;
        if (id.Length == 0 && secret.Length == 0) return true;   // sin claves propias
        if (id.Length == 0 || secret.Length == 0)
        {
            Error = L.T($"Faltan el ID o el secreto de {api}: rellena los dos, o deja los dos vacíos.");
            return false;
        }
        keys = new ApiKeys(id, secret);
        return true;
    }
}
