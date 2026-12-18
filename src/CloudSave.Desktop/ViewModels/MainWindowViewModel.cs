using System.Collections.ObjectModel;
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls.Notifications;
using Avalonia.Styling;
using Avalonia.Threading;
using CloudSave.Core.Configuration;
using CloudSave.Core.SaveLocations;
using CloudSave.Core.Services;
using CloudSave.Core.Sync;
using CloudSave.Desktop.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CloudSave.Desktop.ViewModels;

/// <summary>Ventana principal.</summary>
public partial class MainWindowViewModel : ObservableObject
{
    private static readonly TimeSpan WorkerAliveWindow = TimeSpan.FromMinutes(1);

    private readonly GameService _games;
    private readonly CoverService _covers;
    // Propone la carpeta de partidas al añadir un juego (manifiesto de Ludusavi, con caché)
    private readonly SaveLocationService _locations = new();
    private readonly IDialogService _dialogs;
    private readonly CloudSaveOptions _options;
    private readonly SaveSyncService _sync;
    private readonly SyncStatusStore _status;
    private readonly UiSettings _ui;
    private readonly BackgroundSync _background;
    private readonly List<GameCardViewModel> _all = new();
    private DispatcherTimer? _statusTimer;

    public MainWindowViewModel(GameService games, CoverService covers, IDialogService dialogs,
        CloudSaveOptions options, SaveSyncService sync, SyncStatusStore status, UiSettings ui,
        BackgroundSync? background = null)
    {
        _background = background ?? BackgroundSync.Create();
        _isBackgroundEnabled = _background.IsEnabled;
        _games = games;
        _covers = covers;
        _dialogs = dialogs;
        _options = options;
        _sync = sync;
        _status = status;
        _ui = ui;
        _themeIndex = ui.Theme;
        _checkForUpdates = ui.CheckForUpdates;
        ApplyTheme(ui.Theme);
        _games.Drive.LoginUrlReady = url => Dispatcher.UIThread.Post(() => LoginUrl = url);
    }

    // ---------------------------------------------------------------- Páginas

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLibraryPage), nameof(IsListPage), nameof(IsSettingsPage),
        nameof(PageTitle), nameof(ShowSearch))]
    private int _selectedPage;

    public bool IsLibraryPage => SelectedPage == 0;
    public bool IsListPage => SelectedPage == 1;
    public bool IsSettingsPage => SelectedPage == 2;
    public bool ShowSearch => SelectedPage != 2;
    public string PageTitle => SelectedPage switch { 0 => "Biblioteca", 1 => "Lista", _ => "Ajustes" };

    [RelayCommand]
    private void GoToSettings() => SelectedPage = 2;

    // ---------------------------------------------------------------- Juegos y búsqueda

    /// <summary>Juegos visibles (filtrados por la búsqueda).</summary>
    public ObservableCollection<GameCardViewModel> Games { get; } = new();

    [ObservableProperty]
    private string _searchText = "";

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty), nameof(NoResults))]
    private bool _isLoaded;

    public bool IsEmpty => IsLoaded && _all.Count == 0;
    public bool NoResults => IsLoaded && _all.Count > 0 && Games.Count == 0;

    [ObservableProperty]
    private string _summary = "";

    [ObservableProperty]
    private GameCardViewModel? _selectedGame;

    private void ApplyFilter()
    {
        var term = SearchText.Trim();
        var visible = term.Length == 0
            ? _all
            : _all.Where(g => g.Name.Contains(term, StringComparison.CurrentCultureIgnoreCase)).ToList();
        Games.Clear();
        foreach (var g in visible) Games.Add(g);
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(NoResults));
    }

    private void UpdateSummary()
    {
        var parts = new List<string> { _all.Count == 1 ? "1 juego" : $"{_all.Count} juegos" };
        var conflicts = _all.Count(g => g.IsConflict);
        var errors = _all.Count(g => g.IsError);
        var pending = _all.Count(g => g.IsNotUploaded);
        if (conflicts > 0) parts.Add(conflicts == 1 ? "1 conflicto" : $"{conflicts} conflictos");
        if (errors > 0) parts.Add(errors == 1 ? "1 con error" : $"{errors} con error");
        if (pending > 0) parts.Add($"{pending} sin subir");
        Summary = string.Join(" · ", parts);
    }

    // ---------------------------------------------------------------- Estado general

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ConnectDriveCommand), nameof(DisconnectDriveCommand),
        nameof(AddCommand), nameof(ResetAllCommand), nameof(SyncAllCommand), nameof(SyncCommand),
        nameof(ForceUploadCommand), nameof(ForceDownloadCommand), nameof(SwitchAccountCommand))]
    private bool _isBusy;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ConnectDriveCommand), nameof(DisconnectDriveCommand), nameof(SwitchAccountCommand))]
    [NotifyPropertyChangedFor(nameof(DriveStatusText))]
    private bool _isDriveConnected;

    public string DriveStatusText => IsDriveConnected ? "Google Drive conectado" : "Google Drive desconectado";

    [ObservableProperty]
    private string _busyText = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(WorkerStatusText))]
    private bool _isWorkerAlive;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(WorkerStatusText))]
    private DateTime? _workerLastSeen;

    public string WorkerStatusText => IsWorkerAlive
        ? "Servicio en segundo plano activo"
        : WorkerLastSeen is { } t
            ? $"Servicio detenido (visto {GameCardViewModel.Relative(t.ToLocalTime())})"
            : IsBackgroundEnabled ? "Servicio en segundo plano arrancando…" : "Segundo plano desactivado";

    public string AppVersion => "CloudSave " + UpdateService.CurrentVersion;

    // ---------------------------------------------------------------- Versiones nuevas

    private readonly UpdateService _updates = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasUpdate), nameof(UpdateText))]
    private AvailableUpdate? _availableUpdate;

    public bool HasUpdate => AvailableUpdate != null;
    public string UpdateText => AvailableUpdate is { } u
        ? $"Hay una versión nueva de CloudSave: la {u.Version} (tienes la {UpdateService.CurrentVersion})."
        : "";

    [ObservableProperty]
    private bool _checkForUpdates;

    partial void OnCheckForUpdatesChanged(bool value)
    {
        _ui.CheckForUpdates = value;
        _ui.Save();
        if (value) _ = CheckUpdatesAsync();
        else AvailableUpdate = null;
    }

    private async Task CheckUpdatesAsync()
    {
        if (!CheckForUpdates) return;
        var update = await _updates.CheckAsync();
        if (CheckForUpdates) AvailableUpdate = update;
    }

    [RelayCommand]
    private void OpenUpdate()
    {
        if (AvailableUpdate?.Url is not { } url) return;
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            _dialogs.Notify("Versión nueva", $"No se ha podido abrir el navegador. Descárgala desde:\n{url}", NotificationType.Warning);
        }
    }

    [RelayCommand]
    private void DismissUpdate() => AvailableUpdate = null;

    public bool IsGoogleConfigured => _options.Google.IsConfigured;
    public bool ShowSetupBanner => !_options.Google.IsConfigured;

    // Ajustes
    public string SettingsFile => AppPaths.SettingsFile;
    public string DatabaseFile => AppPaths.DatabaseFile;
    public string BackupsFolder => Path.Combine(AppPaths.DataDir, "backups");
    public string SyncPolicy =>
        $"Se guardan las {_options.Sync.KeepVersions} últimas copias de cada juego en Drive y " +
        $"{_options.Sync.KeepLocalBackups} copias locales antes de cada restauración.";
    public string WorkerPolicy =>
        $"Sube las partidas {_options.Worker.QuietSeconds} s después del último cambio y revisa todos los juegos cada {_options.Worker.IntervalMinutes} min.";

    // ---------------------------------------------------------------- Tema

    public string[] ThemeOptions { get; } = { "Según el sistema", "Claro", "Oscuro" };

    [ObservableProperty]
    private int _themeIndex;

    partial void OnThemeIndexChanged(int value)
    {
        ApplyTheme(value);
        _ui.Theme = value;
        _ui.Save();
    }

    private static void ApplyTheme(int index)
    {
        if (Application.Current is { } app)
            app.RequestedThemeVariant = index switch { 1 => ThemeVariant.Light, 2 => ThemeVariant.Dark, _ => ThemeVariant.Default };
    }

    // ---------------------------------------------------------------- Carga

    public async Task InitializeAsync()
    {
        await RunAsync("Cargando…", async () =>
        {
            await _games.InitializeAsync();
            // Sin llamadas de red al arrancar: solo se mira si hay sesión y carpeta guardadas
            IsDriveConnected = _games.Drive.HasStoredToken && await _games.HasRootFolderAsync();
            await LoadGamesAsync();
        });
        _ = LoadAccountAsync();
        _ = CheckUpdatesAsync();
        _ = LoadDriveOnlyGamesAsync();
        try
        {
            await _background.RefreshAsync();
        }
        catch (Exception e)
        {
            _dialogs.Notify("Servicio en segundo plano", e.Message, NotificationType.Warning);
        }
        RefreshStatuses();

        // El servicio puede sincronizar en cualquier momento: se refleja cada pocos segundos
        _statusTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        _statusTimer.Tick += (_, _) => RefreshStatuses();
        _statusTimer.Start();
    }

    private async Task LoadGamesAsync()
    {
        var list = await _games.GetGamesAsync();
        var statuses = _status.GetAll();

        // Se conservan las portadas ya cargadas
        var oldCovers = _all.Where(c => c.Cover != null).ToDictionary(c => c.Name, c => c.Cover);
        _all.Clear();
        foreach (var game in list)
        {
            var card = new GameCardViewModel(game, this, statuses.GetValueOrDefault(game.Id));
            if (oldCovers.TryGetValue(game.Name, out var cover)) card.Cover = cover;
            _all.Add(card);
        }
        IsLoaded = true;
        ApplyFilter();
        UpdateSummary();

        _ = LoadCoversAsync(_all.Where(c => c.Cover == null).ToList());
    }

    private async Task LoadCoversAsync(IReadOnlyList<GameCardViewModel> cards)
    {
        using var throttle = new SemaphoreSlim(4); // como mucho 4 descargas a la vez
        await Task.WhenAll(cards.Select(async card =>
        {
            await throttle.WaitAsync();
            try { await card.LoadCoverAsync(_covers); } // nunca lanza
            finally { throttle.Release(); }
        }));
    }

    /// <summary>Relee el estado compartido con el servicio (sin tocar la base de datos ni la red).</summary>
    private void RefreshStatuses()
    {
        var statuses = _status.GetAll();
        foreach (var card in _all)
        {
            var s = statuses.GetValueOrDefault(card.Id);
            if (s?.AtUtc != card.Status?.AtUtc || s?.Kind != card.Status?.Kind)
                card.Status = s;
        }
        UpdateSummary();
        WorkerLastSeen = _status.LastHeartbeatUtc;
        IsWorkerAlive = _status.IsWorkerAlive(WorkerAliveWindow);
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        await RunAsync("Actualizando…", LoadGamesAsync);
        _ = LoadDriveOnlyGamesAsync();
    }

    // ---------------------------------------------------------------- Juegos de otros PCs

    /// <summary>Juegos que están en Google Drive (añadidos en otros PCs) pero no en este.</summary>
    public ObservableCollection<DriveGameViewModel> DriveOnlyGames { get; } = new();
    public bool HasDriveOnlyGames => DriveOnlyGames.Count > 0;
    public string DriveOnlyText => DriveOnlyGames.Count == 1
        ? "Tienes un juego en Google Drive que no está en este PC. Añádelo para descargar sus partidas:"
        : $"Tienes {DriveOnlyGames.Count} juegos en Google Drive que no están en este PC. Añádelos para descargar sus partidas:";

    private int _driveOnlyLoad;

    /// <summary>Consulta Drive en segundo plano; sin conexión simplemente no se muestran.</summary>
    private async Task LoadDriveOnlyGamesAsync()
    {
        var load = ++_driveOnlyLoad;
        IReadOnlyList<DriveGame> list = [];
        if (IsDriveConnected)
        {
            try { list = await _games.GetDriveOnlyGamesAsync(); }
            catch (Exception e) when (GoogleDriveService.IsSessionRejected(e)) { await HandleSessionRejectedAsync(); }
            catch (Exception) { /* sin conexión: no se muestran */ }
        }
        if (load != _driveOnlyLoad) return; // llegó una consulta más nueva
        DriveOnlyGames.Clear();
        foreach (var game in list)
            DriveOnlyGames.Add(new DriveGameViewModel(game, this));
        OnPropertyChanged(nameof(HasDriveOnlyGames));
        OnPropertyChanged(nameof(DriveOnlyText));
    }

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private async Task AddFromDriveAsync(DriveGameViewModel? item)
    {
        if (item == null) return;
        if (!await _dialogs.ShowEditorAsync(new GameEditorViewModel(_games, _dialogs, covers: _covers, fromDrive: item.Game, locations: _locations)))
            return;
        await RefreshAsync();
        // Se descargan ya sus partidas (si aquí también hay, se pregunta cuáles conservar)
        var card = Games.FirstOrDefault(g => string.Equals(g.Name, item.Game.Name, StringComparison.OrdinalIgnoreCase));
        if (card != null)
            await SyncAsync(card);
    }

    // ---------------------------------------------------------------- Juegos

    private bool CanEdit() => !IsBusy;

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private async Task AddAsync()
    {
        if (await _dialogs.ShowEditorAsync(new GameEditorViewModel(_games, _dialogs, covers: _covers, locations: _locations)))
        {
            IsDriveConnected = true; // añadir un juego conecta con Drive
            await RefreshAsync();
            _dialogs.Notify("Juego añadido", "Ya puedes sincronizar sus partidas.", NotificationType.Success);
        }
    }

    [RelayCommand]
    private async Task EditAsync(GameCardViewModel? card)
    {
        card ??= SelectedGame;
        if (card == null) return;
        if (await _dialogs.ShowEditorAsync(new GameEditorViewModel(_games, _dialogs, card, _covers)))
            await RefreshAsync();
    }

    // ---------------------------------------------------------------- Google Drive

    private bool CanConnect() => !IsBusy && !IsDriveConnected;

    [RelayCommand(CanExecute = nameof(CanConnect))]
    private Task ConnectDriveAsync() => RunAsync("Conectando con Google Drive (revisa el navegador)…", SignInAsync);

    /// <summary>
    /// Abre el navegador para elegir cuenta. Si es otra distinta de aquella en la que están
    /// las carpetas de los juegos, pregunta antes de enlazarlos con la nueva.
    /// </summary>
    private async Task SignInAsync()
    {
        try
        {
            await SignInCoreAsync();
        }
        finally
        {
            LoginUrl = null;
        }
    }

    /// <summary>Dirección de inicio de sesión de Google mientras se espera al navegador.</summary>
    [ObservableProperty]
    private string? _loginUrl;

    [RelayCommand]
    private void OpenLoginUrl()
    {
        if (LoginUrl == null) return;
        try
        {
            Process.Start(new ProcessStartInfo(LoginUrl) { UseShellExecute = true });
        }
        catch (Exception)
        {
            _dialogs.Notify("No se pudo abrir el navegador", "Usa «Copiar enlace» y pégalo en tu navegador.",
                NotificationType.Warning);
        }
    }

    [RelayCommand]
    private async Task CopyLoginUrlAsync()
    {
        if (LoginUrl == null) return;
        await _dialogs.CopyToClipboardAsync(LoginUrl);
        _dialogs.Notify("Enlace copiado", "Pégalo en tu navegador para iniciar sesión.", NotificationType.Success);
    }

    private async Task SignInCoreAsync()
    {
        SignInCheck check;
        // Si el usuario cierra el navegador sin aceptar, no se queda esperando para siempre
        using (var cts = new CancellationTokenSource(TimeSpan.FromMinutes(3)))
        {
            try
            {
                check = await _games.SignInAsync(cts.Token);
            }
            catch (OperationCanceledException)
            {
                throw new CloudSaveException("No se completó el inicio de sesión en el navegador. Vuelve a pulsar «Conectar».");
            }
            catch (Google.Apis.Auth.OAuth2.Responses.TokenResponseException e)
            {
                throw new CloudSaveException(e.Error?.Error == "access_denied"
                    ? "No se dio permiso a CloudSave en Google. Vuelve a pulsar «Conectar» y acepta el permiso."
                    : $"Google rechazó el inicio de sesión: {e.Error?.ErrorDescription ?? e.Message}");
            }
        }

        if (check.IsOtherAccount)
        {
            var games = check.GameCount == 1 ? "Tu juego tiene" : $"Tus {check.GameCount} juegos tienen";
            var choice = await _dialogs.ChooseAsync("Otra cuenta de Google",
                $"{games} las partidas en la cuenta {check.PreviousAccount!.Email}, pero has entrado con " +
                $"{check.Account.Email}.\n\n" +
                "Si sigues, las partidas se guardarán a partir de ahora en la nueva cuenta (las de la otra no se " +
                "borran). Si en la nueva ya había partidas de CloudSave con el mismo nombre de juego, se te " +
                "preguntará cuáles conservar al sincronizar.",
                "Cancelar", $"Usar {check.Account.Email}");
            if (choice != 1)
            {
                await _games.DisconnectAsync();
                return;
            }
        }

        await _games.CompleteSignInAsync(check.Account, check.IsOtherAccount);
        Account = check.Account;
        IsDriveConnected = true;
        IsSessionExpired = false;
        _dialogs.Notify("Google Drive", $"Conectado como {check.Account.Email}.", NotificationType.Success);
        if (check.IsOtherAccount)
            await LoadGamesAsync();
        _ = LoadDriveOnlyGamesAsync();
    }

    private bool CanDisconnect() => !IsBusy && IsDriveConnected;

    [RelayCommand(CanExecute = nameof(CanDisconnect))]
    private async Task DisconnectDriveAsync()
    {
        if (!await _dialogs.ConfirmAsync("Cerrar sesión de Google Drive",
                "El servicio en segundo plano también dejará de sincronizar hasta que vuelvas a conectar."))
            return;
        await RunAsync("Cerrando sesión…", async () =>
        {
            await _games.DisconnectAsync();
            IsDriveConnected = false;
            _dialogs.Notify("Google Drive", "Sesión cerrada.");
        });
    }

    [RelayCommand(CanExecute = nameof(CanDisconnect))]
    private async Task SwitchAccountAsync()
    {
        var current = Account?.Email is { Length: > 0 } email ? $" ({email})" : "";
        if (!await _dialogs.ConfirmAsync("Cambiar de cuenta",
                $"Se cerrará la sesión actual{current} y se abrirá el navegador para que elijas otra cuenta de Google."))
            return;
        await RunAsync("Cambiando de cuenta (revisa el navegador)…", async () =>
        {
            await _games.DisconnectAsync();
            IsDriveConnected = false;
            await SignInAsync();
        });
    }

    // ---------------------------------------------------------------- Cuenta y claves

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AccountText), nameof(HasAccount))]
    private DriveAccount? _account;

    public bool HasAccount => IsDriveConnected && Account is { Email.Length: > 0 };
    public string AccountText => Account is { } a
        ? (a.DisplayName.Length > 0 ? $"{a.DisplayName} · {a.Email}" : a.Email)
        : "";

    partial void OnIsDriveConnectedChanged(bool value)
    {
        OnPropertyChanged(nameof(HasAccount));
        if (!value) _ = LoadDriveOnlyGamesAsync(); // sin sesión: se vacía la lista
    }

    /// <summary>
    /// Bases de datos de versiones anteriores no saben con qué cuenta se crearon: se
    /// pregunta a Google en segundo plano, sin molestar si no hay conexión.
    /// </summary>
    /// <summary>Google rechazó la sesión guardada: hay que volver a conectar.</summary>
    [ObservableProperty]
    private bool _isSessionExpired;

    /// <summary>
    /// La sesión de Google ya no sirve (caducó o se retiró el permiso): se olvida, para que
    /// «Volver a conectar» abra el navegador, y se avisa con una banda en vez de un error.
    /// </summary>
    private async Task HandleSessionRejectedAsync()
    {
        try { await _games.Drive.ForgetRejectedSessionAsync(); }
        catch (IOException) { /* se reintentará al conectar */ }
        IsDriveConnected = false;
        IsSessionExpired = true;
    }

    private async Task LoadAccountAsync()
    {
        Account = _games.KnownAccount;
        if (!IsDriveConnected || Account != null) return;
        try
        {
            Account = await _games.RememberCurrentAccountAsync();
        }
        catch (Exception e) when (GoogleDriveService.IsSessionRejected(e))
        {
            await HandleSessionRejectedAsync();
        }
        catch
        {
            // Sin conexión: se verá al sincronizar
        }
    }

    public string GoogleKeysText => DescribeKeys(_options.Google.Source,
        "Sin claves: no se puede sincronizar");
    public string IgdbKeysText => DescribeKeys(_options.Igdb.Source,
        "Sin claves: no se descargarán portadas");

    private static string DescribeKeys(KeySource source, string none) => source switch
    {
        KeySource.Bundled => "Las que vienen con CloudSave",
        KeySource.User => "Las tuyas",
        KeySource.Environment => "Variables de entorno CLOUDSAVE_…",
        _ => none,
    };

    [RelayCommand]
    private async Task EditKeysAsync()
    {
        KeysEditorViewModel editor;
        try
        {
            editor = new KeysEditorViewModel(_options.Google, _options.Igdb);
        }
        catch (InvalidDataException e)
        {
            await _dialogs.ShowMessageAsync("No se puede leer la configuración", e.Message);
            return;
        }
        if (!await _dialogs.ShowKeysEditorAsync(editor))
            return;

        _options.Reload();
        OnPropertyChanged(nameof(GoogleKeysText));
        OnPropertyChanged(nameof(IgdbKeysText));
        OnPropertyChanged(nameof(IsGoogleConfigured));
        OnPropertyChanged(nameof(ShowSetupBanner));

        // La sesión de Google pertenece a las claves anteriores: hay que volver a entrar
        if (editor.GoogleChanged && IsDriveConnected)
        {
            await RunAsync("Cerrando la sesión anterior…", async () =>
            {
                await _games.DisconnectAsync();
                IsDriveConnected = false;
            });
            _dialogs.Notify("Claves de Google cambiadas", "Vuelve a pulsar «Conectar Drive» para entrar con las nuevas.",
                NotificationType.Warning);
        }
        else
        {
            _dialogs.Notify("Claves guardadas", "CloudSave ya usa las nuevas claves.", NotificationType.Success);
        }

        if (editor.IgdbChanged)
            foreach (var card in _all.Where(c => c.Cover == null))
                _ = card.LoadCoverAsync(_covers);

        RestartWorker();
    }

    /// <summary>El servicio lee las claves al arrancar: si está en marcha se reinicia.</summary>
    private async void RestartWorker()
    {
        if (!IsWorkerAlive) return;
        try
        {
            await _background.RestartAsync();
        }
        catch (Exception)
        {
            _dialogs.Notify("Servicio en segundo plano",
                "No se pudo reiniciar: desactívalo y actívalo en Ajustes para que use las nuevas claves.",
                NotificationType.Warning);
        }
    }

    // ---------------------------------------------------------------- Segundo plano

    public bool IsBackgroundSupported => _background.IsSupported;
    public string WorkerLogHint => _background.LogHint;

    private bool _isBackgroundEnabled;
    private bool _changingBackground;

    /// <summary>Interruptor «Sincronizar en segundo plano».</summary>
    public bool IsBackgroundEnabled
    {
        get => _isBackgroundEnabled;
        set
        {
            if (value == _isBackgroundEnabled || _changingBackground) return;
            _ = SetBackgroundAsync(value);
        }
    }

    private async Task SetBackgroundAsync(bool enable)
    {
        _changingBackground = true;
        SetProperty(ref _isBackgroundEnabled, enable, nameof(IsBackgroundEnabled));
        OnPropertyChanged(nameof(WorkerStatusText));
        try
        {
            if (enable) await _background.EnableAsync();
            else await _background.DisableAsync();
            _dialogs.Notify("Segundo plano", enable
                ? "CloudSave sincronizará tus partidas aunque cierres esta ventana, también al iniciar sesión."
                : "Desactivado: solo se sincroniza con CloudSave abierto.", NotificationType.Success);
        }
        catch (Exception e)
        {
            await _dialogs.ShowMessageAsync(enable ? "No se pudo activar" : "No se pudo desactivar", e.Message);
        }
        finally
        {
            _changingBackground = false;
            SetProperty(ref _isBackgroundEnabled, _background.IsEnabled, nameof(IsBackgroundEnabled));
            OnPropertyChanged(nameof(WorkerStatusText));
            // El servicio tarda unos segundos en dar señales de vida
            await Task.Delay(TimeSpan.FromSeconds(3));
            RefreshStatuses();
        }
    }

    // ---------------------------------------------------------------- Sincronización

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private async Task SyncAllAsync()
    {
        var uploaded = 0; var downloaded = 0; var skipped = 0;
        var errors = new List<string>();
        await RunAsync("Sincronizando…", async () =>
        {
            foreach (var card in _all.ToList())
            {
                BusyText = $"Sincronizando {card.Name}…";
                card.IsSyncing = true;
                try
                {
                    var report = await _sync.SyncAsync(card.Id, ResolveConflictAsync);
                    switch (report.Outcome)
                    {
                        case SyncOutcome.Uploaded: uploaded++; break;
                        case SyncOutcome.Downloaded: downloaded++; break;
                        case SyncOutcome.Skipped: skipped++; break;
                    }
                }
                catch (Exception e) when (!GoogleDriveService.IsSessionRejected(e))
                {
                    errors.Add($"• {card.Name}: {e.Message}"); // un juego con error no detiene los demás
                }
                finally
                {
                    card.IsSyncing = false;
                }
            }
            IsDriveConnected = true;
            await LoadGamesAsync();
        });

        var summary = uploaded + downloaded == 0 && skipped == 0 && errors.Count == 0
            ? "Todo estaba al día."
            : $"{uploaded} subido(s), {downloaded} descargado(s)" + (skipped > 0 ? $", {skipped} conflicto(s) pendiente(s)" : "");
        if (errors.Count == 0)
            _dialogs.Notify("Sincronización terminada", summary, skipped > 0 ? NotificationType.Warning : NotificationType.Success);
        else
            await _dialogs.ShowMessageAsync("Sincronización con errores", summary + "\n\n" + string.Join("\n", errors));
    }

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private Task SyncAsync(GameCardViewModel? card) =>
        RunSyncAsync(card, "Sincronizando…", id => _sync.SyncAsync(id, ResolveConflictAsync));

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private Task ForceUploadAsync(GameCardViewModel? card) =>
        RunSyncAsync(card, "Subiendo partidas…", id => _sync.ForceUploadAsync(id));

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private async Task ForceDownloadAsync(GameCardViewModel? card)
    {
        card ??= SelectedGame;
        if (card == null) return;
        if (!await _dialogs.ConfirmAsync("Restaurar desde la nube",
                $"¿Sustituir las partidas de «{card.Name}» en este equipo por la última copia de la nube?\n\n" +
                "Antes se guarda una copia de las actuales."))
            return;
        await RunSyncAsync(card, "Descargando partidas…", id => _sync.ForceDownloadAsync(id));
    }

    private async Task RunSyncAsync(GameCardViewModel? card, string message, Func<long, Task<SyncReport>> action)
    {
        card ??= SelectedGame;
        if (card == null) return;
        card.IsSyncing = true;
        try
        {
            await RunAsync($"{card.Name}: {message}", async () =>
            {
                var report = await action(card.Id);
                IsDriveConnected = true;
                await LoadGamesAsync();
                var type = report.Outcome == SyncOutcome.Skipped ? NotificationType.Warning : NotificationType.Success;
                _dialogs.Notify(report.GameName, report.Message, type);
            });
        }
        finally
        {
            card.IsSyncing = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private async Task ShowVersionsAsync(GameCardViewModel? card)
    {
        card ??= SelectedGame;
        if (card == null) return;
        IReadOnlyList<RemoteBackup>? versions = null;
        await RunAsync($"{card.Name}: buscando copias en la nube…", async () => versions = await _sync.ListVersionsAsync(card.Id));
        if (versions == null) return; // error (ya mostrado)
        if (versions.Count == 0)
        {
            await _dialogs.ShowMessageAsync("Versiones anteriores", $"Todavía no hay copias de «{card.Name}» en la nube.");
            return;
        }

        var chosen = await _dialogs.ShowVersionsAsync(new VersionsViewModel(card.Name, versions));
        if (chosen == null) return;
        if (!await _dialogs.ConfirmAsync("Restaurar versión",
                $"¿Sustituir las partidas de «{card.Name}» en este PC por la copia de {chosen.WhenText.ToLowerInvariant()}?\n\n" +
                "Antes se guarda una copia de las actuales." +
                (chosen.IsLatest ? "" : " La elegida se subirá como la más reciente, para que tus otros PCs también la usen.")))
            return;
        await RunSyncAsync(card, "Restaurando la versión…", id => _sync.RestoreVersionAsync(id, chosen.Backup.Id));
    }

    private async Task<ConflictChoice> ResolveConflictAsync(SyncConflict conflict)
    {
        var remote = conflict.Remote;
        var when = remote.CreatedUtc == DateTime.MinValue ? "" : $" {GameCardViewModel.Relative(remote.CreatedUtc.ToLocalTime())}";
        var from = string.IsNullOrEmpty(remote.Machine) ? "" : $" desde {remote.Machine}";
        var why = conflict.HasHistory
            ? "Las partidas han cambiado en este equipo y también en la nube."
            : "Es la primera sincronización en este equipo y las partidas no coinciden con las de la nube.";

        var choice = await _dialogs.ChooseAsync($"Conflicto en «{conflict.GameName}»",
            $"{why}\n\nEn la nube: subidas{from}{when}.\nEn este equipo: {conflict.LocalPath}\n\n" +
            "La versión que no elijas no se pierde: queda como copia anterior en la nube " +
            "o como copia de seguridad local.",
            "Ahora no", "Usar la de la nube", "Subir la de este equipo");

        return choice switch
        {
            1 => ConflictChoice.DownloadRemote,
            2 => ConflictChoice.UploadLocal,
            _ => ConflictChoice.Skip,
        };
    }

    // ---------------------------------------------------------------- Carpetas y datos

    [RelayCommand]
    private void OpenSaveFolder(GameCardViewModel? card)
    {
        card ??= SelectedGame;
        if (card?.PathSave is not { } path) return;
        path = SaveSyncService.ExpandPath(path);
        if (Directory.Exists(path))
            OpenFolder(path);
        else
            _dialogs.Notify(card.Name, $"La carpeta no existe en este equipo:\n{path}", NotificationType.Warning);
    }

    [RelayCommand]
    private void OpenConfigFolder() => OpenFolder(AppPaths.ConfigDir);

    [RelayCommand]
    private void OpenBackupsFolder()
    {
        Directory.CreateDirectory(BackupsFolder);
        OpenFolder(BackupsFolder);
    }

    // En Linux UseShellExecute usa xdg-open; en Windows, el Explorador
    private static void OpenFolder(string path) =>
        Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private async Task ResetAllAsync()
    {
        if (!await _dialogs.ConfirmAsync("¿Borrar todos los datos?",
                "Se borrará la lista de juegos de este equipo. Esta acción no se puede deshacer."))
            return;
        var alsoDrive = await _dialogs.ConfirmAsync("¿Borrar también Google Drive?",
            "¿Quieres borrar también la carpeta de CloudSave en Google Drive, con todas las partidas subidas?");

        await RunAsync("Borrando datos…", async () =>
        {
            await _games.ResetAllAsync(alsoDrive);
            _status.Clear();
            await LoadGamesAsync();
            _dialogs.Notify("Datos borrados", alsoDrive ? "También se ha borrado la carpeta de Drive." : "Drive no se ha tocado.");
        });
    }

    private async Task RunAsync(string message, Func<Task> action)
    {
        IsBusy = true;
        BusyText = message;
        try
        {
            await action();
        }
        catch (SyncBusyException)
        {
            _dialogs.Notify("Un momento", "El servicio en segundo plano está sincronizando. Inténtalo en unos segundos.",
                NotificationType.Warning);
        }
        catch (Exception e) when (GoogleDriveService.IsSessionRejected(e) && IsDriveConnected)
        {
            await HandleSessionRejectedAsync();
        }
        catch (CloudSaveException e)
        {
            await _dialogs.ShowMessageAsync("No se ha podido completar", e.Message);
        }
        catch (Exception e)
        {
            await _dialogs.ShowMessageAsync("Error", e.ToString());
        }
        finally
        {
            IsBusy = false;
            BusyText = "";
            RefreshStatuses();
        }
    }
}
