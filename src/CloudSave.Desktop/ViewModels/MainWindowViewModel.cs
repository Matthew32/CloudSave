using System.Collections.ObjectModel;
using System.Diagnostics;
using CloudSave.Core.Configuration;
using CloudSave.Core.Services;
using CloudSave.Core.Sync;
using CloudSave.Desktop.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CloudSave.Desktop.ViewModels;

/// <summary>Ventana principal (antes Form1).</summary>
public partial class MainWindowViewModel : ObservableObject
{
    private readonly GameService _games;
    private readonly CoverService _covers;
    private readonly IDialogService _dialogs;
    private readonly CloudSaveOptions _options;
    private readonly SaveSyncService _sync;

    public MainWindowViewModel(GameService games, CoverService covers, IDialogService dialogs,
        CloudSaveOptions options, SaveSyncService sync)
    {
        _games = games;
        _sync = sync;
        _covers = covers;
        _dialogs = dialogs;
        _options = options;
    }

    public ObservableCollection<GameCardViewModel> Games { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private bool _isLoaded;

    public bool IsEmpty => IsLoaded && Games.Count == 0;

    [ObservableProperty]
    private GameCardViewModel? _selectedGame;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ConnectDriveCommand), nameof(DisconnectDriveCommand),
        nameof(AddCommand), nameof(ResetAllCommand), nameof(SyncAllCommand), nameof(SyncCommand),
        nameof(ForceUploadCommand), nameof(ForceDownloadCommand))]
    private bool _isBusy;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ConnectDriveCommand), nameof(DisconnectDriveCommand))]
    private bool _isDriveConnected;

    [ObservableProperty]
    private string _status = "";

    // Información para la pestaña de ajustes
    public string SettingsFile => AppPaths.SettingsFile;
    public string DatabaseFile => AppPaths.DatabaseFile;
    public string GoogleStatus => _options.Google.IsConfigured ? "Configurado" : "Sin configurar (faltan ClientId/ClientSecret)";
    public string IgdbStatus => _options.Igdb.IsConfigured ? "Configurado" : "Sin configurar: no se descargarán portadas";

    public async Task InitializeAsync()
    {
        await RunAsync("Cargando…", async () =>
        {
            await _games.InitializeAsync();
            // Sin llamadas de red al arrancar: solo miramos si hay token y carpeta guardados.
            IsDriveConnected = _games.Drive.HasStoredToken && await _games.HasRootFolderAsync();
            await LoadGamesAsync();
        });

        if (!_options.Google.IsConfigured)
            await _dialogs.ShowMessageAsync("Bienvenido a CloudSave",
                $"Falta configurar Google Drive.\n\nCopia appsettings.example.json a:\n{AppPaths.SettingsFile}\ny rellena las claves de Google e IGDB.");
        else if (Games.Count == 0)
            await _dialogs.ShowMessageAsync("CloudSave", "Bienvenido a CloudSave");
    }

    private async Task LoadGamesAsync()
    {
        var list = await _games.GetGamesAsync();
        Games.Clear();
        foreach (var game in list)
            Games.Add(new GameCardViewModel(game, this));
        IsLoaded = true;
        OnPropertyChanged(nameof(IsEmpty));
        Status = $"{Games.Count} juego(s)";

        // Las portadas se cargan en segundo plano sin bloquear la ventana
        _ = LoadCoversAsync(Games.ToList());
    }

    private async Task LoadCoversAsync(IReadOnlyList<GameCardViewModel> cards)
    {
        using var throttle = new SemaphoreSlim(4); // como mucho 4 descargas a la vez
        await Task.WhenAll(cards.Select(async card =>
        {
            await throttle.WaitAsync();
            try { await card.LoadCoverAsync(_covers); } // LoadCoverAsync nunca lanza
            finally { throttle.Release(); }
        }));
    }

    [RelayCommand]
    private Task RefreshAsync() => RunAsync("Actualizando…", LoadGamesAsync);

    private bool CanEdit() => !IsBusy;

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private async Task AddAsync()
    {
        if (await _dialogs.ShowEditorAsync(new GameEditorViewModel(_games, _dialogs)))
        {
            IsDriveConnected = true; // añadir un juego conecta con Drive
            await RefreshAsync();
        }
    }

    [RelayCommand]
    private async Task EditAsync(GameCardViewModel? card)
    {
        card ??= SelectedGame;
        if (card == null) return;
        if (await _dialogs.ShowEditorAsync(new GameEditorViewModel(_games, _dialogs, card)))
            await RefreshAsync();
    }

    private bool CanConnect() => !IsBusy && !IsDriveConnected;

    [RelayCommand(CanExecute = nameof(CanConnect))]
    private Task ConnectDriveAsync() => RunAsync("Conectando con Google Drive (revisa el navegador)…", async () =>
    {
        await _games.ConnectAsync();
        IsDriveConnected = true;
        Status = "Conectado a Google Drive";
    });

    private bool CanDisconnect() => !IsBusy && IsDriveConnected;

    [RelayCommand(CanExecute = nameof(CanDisconnect))]
    private async Task DisconnectDriveAsync()
    {
        if (!await _dialogs.ConfirmAsync("Google Drive", "¿Cerrar la sesión de Google Drive en este equipo?"))
            return;
        await RunAsync("Cerrando sesión…", async () =>
        {
            await _games.DisconnectAsync();
            IsDriveConnected = false;
            Status = "Sesión de Google Drive cerrada";
        });
    }

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private async Task ResetAllAsync()
    {
        if (!await _dialogs.ConfirmAsync("Última oportunidad", "¿Estás seguro de borrar todos los datos?"))
            return;
        var alsoDrive = await _dialogs.ConfirmAsync("¿Seguro?",
            "¿Quieres borrar también la carpeta de CloudSave en Google Drive (con todas las partidas)?");

        await RunAsync("Borrando datos…", async () =>
        {
            await _games.ResetAllAsync(alsoDrive);
            await LoadGamesAsync();
            Status = "Datos borrados";
        });
    }

    // ---- Sincronización de partidas ----

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private async Task SyncAllAsync()
    {
        var reports = new List<string>();
        await RunAsync("Sincronizando…", async () =>
        {
            foreach (var card in Games.ToList())
            {
                Status = $"Sincronizando {card.Name}…";
                try
                {
                    var report = await _sync.SyncAsync(card.Id, ResolveConflictAsync);
                    reports.Add($"• {report.GameName}: {report.Message}");
                }
                catch (Exception e)
                {
                    // Un juego con error no detiene los demás
                    reports.Add($"• {card.Name}: ERROR, {e.Message}");
                }
            }
            IsDriveConnected = true;
            await LoadGamesAsync();
            Status = "Sincronización terminada";
        });
        if (reports.Count > 0)
            await _dialogs.ShowMessageAsync("Sincronización", string.Join("\n", reports));
    }

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private Task SyncAsync(GameCardViewModel? card) =>
        RunSyncAsync(card, $"Sincronizando…", id => _sync.SyncAsync(id, ResolveConflictAsync));

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private Task ForceUploadAsync(GameCardViewModel? card) =>
        RunSyncAsync(card, "Subiendo partidas…", id => _sync.ForceUploadAsync(id));

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private async Task ForceDownloadAsync(GameCardViewModel? card)
    {
        card ??= SelectedGame;
        if (card == null) return;
        if (!await _dialogs.ConfirmAsync("Restaurar desde la nube",
                $"¿Sustituir las partidas de \"{card.Name}\" en este equipo por la última copia de la nube?\n\n" +
                "Antes se guarda una copia de las actuales."))
            return;
        await RunSyncAsync(card, "Descargando partidas…", id => _sync.ForceDownloadAsync(id));
    }

    [RelayCommand]
    private void OpenSaveFolder(GameCardViewModel? card)
    {
        card ??= SelectedGame;
        if (card?.PathSave is not { } path) return;
        path = SaveSyncService.ExpandPath(path);
        if (Directory.Exists(path))
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        else
            Status = $"La carpeta no existe: {path}";
    }

    private async Task RunSyncAsync(GameCardViewModel? card, string message, Func<long, Task<SyncReport>> action)
    {
        card ??= SelectedGame;
        if (card == null) return;
        await RunAsync($"{card.Name}: {message}", async () =>
        {
            var report = await action(card.Id);
            IsDriveConnected = true;
            await LoadGamesAsync();
            Status = $"{report.GameName}: {report.Message}";
        });
    }

    private async Task<ConflictChoice> ResolveConflictAsync(SyncConflict conflict)
    {
        var remote = conflict.Remote;
        var when = remote.CreatedUtc == DateTime.MinValue ? "" : $" el {remote.CreatedUtc.ToLocalTime():g}";
        var from = string.IsNullOrEmpty(remote.Machine) ? "" : $" desde {remote.Machine}";
        var why = conflict.HasHistory
            ? "Las partidas han cambiado en este equipo y también en la nube."
            : "Es la primera sincronización en este equipo y las partidas no coinciden con las de la nube.";

        var choice = await _dialogs.ChooseAsync($"Conflicto: {conflict.GameName}",
            $"{why}\n\nNube: subidas{from}{when}.\nEste equipo: {conflict.LocalPath}\n\n" +
            "¿Qué versión quieres conservar? La otra no se pierde: queda como versión anterior en la nube " +
            "o como copia local en la carpeta de copias de seguridad.",
            "Omitir", "Usar la de la nube", "Subir la de este equipo");

        return choice switch
        {
            1 => ConflictChoice.DownloadRemote,
            2 => ConflictChoice.UploadLocal,
            _ => ConflictChoice.Skip,
        };
    }

    [RelayCommand]
    private void OpenConfigFolder()
    {
        // En Linux UseShellExecute usa xdg-open; en Windows, el Explorador
        Process.Start(new ProcessStartInfo(AppPaths.ConfigDir) { UseShellExecute = true });
    }

    private async Task RunAsync(string message, Func<Task> action)
    {
        IsBusy = true;
        Status = message;
        try
        {
            await action();
        }
        catch (Exception e)
        {
            Status = "Error";
            await _dialogs.ShowMessageAsync("Error", e is CloudSaveException ? e.Message : e.ToString());
        }
        finally
        {
            IsBusy = false;
        }
    }
}
