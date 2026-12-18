using CloudSave.Core.Configuration;
using CloudSave.Core.Models;
using CloudSave.Core.Services;
using CloudSave.Core.Sync;

namespace CloudSave.Worker;

public sealed record SyncWorkerSettings(bool RunOnce);

/// <summary>
/// Vigila las carpetas de partidas y las sincroniza:
///  - cuando cambian y llevan <see cref="WorkerOptions.QuietSeconds"/> sin cambiar (al cerrar el juego, normalmente);
///  - y cada <see cref="WorkerOptions.IntervalMinutes"/>, todas, para traer lo subido desde otros equipos.
/// Nunca pregunta: los conflictos quedan marcados y se resuelven desde la interfaz.
/// </summary>
public sealed class SyncWorker(
    GameService games,
    SaveSyncService sync,
    SyncStatusStore status,
    GoogleDriveService drive,
    WorkerOptions options,
    SyncWorkerSettings settings,
    IHostApplicationLifetime lifetime,
    ILogger<SyncWorker> log) : BackgroundService
{
    private static readonly TimeSpan Tick = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan ReloadGamesEvery = TimeSpan.FromMinutes(1);

    private readonly ChangeTracker _changes = new();
    private readonly Dictionary<long, FileSystemWatcher> _watchers = new();
    private readonly Dictionary<long, string> _watchedPaths = new();
    private Dictionary<long, Videogame> _games = new();
    private bool _warnedNoSession;

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        if (settings.RunOnce)
        {
            await ReloadGamesAsync();
            await SyncAllAsync("ejecución única", ct);
            lifetime.StopApplication();
            return;
        }

        var interval = TimeSpan.FromMinutes(Math.Max(1, options.IntervalMinutes));
        var quiet = TimeSpan.FromSeconds(Math.Max(5, options.QuietSeconds));
        log.LogInformation("CloudSave en marcha: revisión completa cada {Interval} min, espera de {Quiet} s tras cambios",
            interval.TotalMinutes, quiet.TotalSeconds);

        var nextReload = DateTime.MinValue;
        // La primera revisión completa, poco después de arrancar (la red puede tardar al iniciar sesión)
        var nextFullSync = DateTime.UtcNow.AddSeconds(15);

        using var timer = new PeriodicTimer(Tick);
        do
        {
            try
            {
                status.TouchHeartbeat();
                var now = DateTime.UtcNow;

                if (now >= nextReload)
                {
                    await ReloadGamesAsync();
                    nextReload = now + ReloadGamesEvery;
                }

                if (now >= nextFullSync)
                {
                    await SyncAllAsync("revisión periódica", ct);
                    nextFullSync = DateTime.UtcNow + interval;
                }
                else
                {
                    foreach (var id in _changes.TakeDue(now, quiet))
                        if (_games.TryGetValue(id, out var game))
                            await SyncOneAsync(game, "cambios en las partidas", ct);
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                break;
            }
            catch (Exception e)
            {
                // El servicio no debe caerse nunca por un error puntual
                log.LogError(e, "Error inesperado en el bucle del servicio");
            }
        } while (await WaitNextTickAsync(timer, ct));

        foreach (var w in _watchers.Values) w.Dispose();
        log.LogInformation("CloudSave detenido");
    }

    private static async Task<bool> WaitNextTickAsync(PeriodicTimer timer, CancellationToken ct)
    {
        try { return await timer.WaitForNextTickAsync(ct); }
        catch (OperationCanceledException) { return false; }
    }

    private async Task SyncAllAsync(string reason, CancellationToken ct)
    {
        if (_games.Count == 0) return;
        log.LogInformation("Sincronizando {Count} juego(s) ({Reason})", _games.Count, reason);
        foreach (var game in _games.Values.ToList())
        {
            ct.ThrowIfCancellationRequested();
            _changes.Forget(game.Id);
            await SyncOneAsync(game, reason, ct);
        }
    }

    private async Task SyncOneAsync(Videogame game, string reason, CancellationToken ct)
    {
        if (!drive.HasStoredToken)
        {
            if (!_warnedNoSession)
                log.LogWarning("No hay sesión de Google Drive: abre CloudSave y pulsa «Conectar». No se sincroniza nada hasta entonces.");
            _warnedNoSession = true;
            return;
        }
        _warnedNoSession = false;

        try
        {
            var report = await sync.SyncAsync(game.Id, _ => Task.FromResult(ConflictChoice.Skip), ct);
            switch (report.Outcome)
            {
                case SyncOutcome.Uploaded:
                case SyncOutcome.Downloaded:
                    log.LogInformation("{Game}: {Message} ({Reason})", game.Name, report.Message, reason);
                    break;
                case SyncOutcome.Skipped:
                    log.LogWarning("{Game}: conflicto (cambios aquí y en la nube). Resuélvelo desde CloudSave.", game.Name);
                    break;
                default:
                    log.LogDebug("{Game}: {Message}", game.Name, report.Message);
                    break;
            }
        }
        catch (SyncBusyException)
        {
            // La interfaz está sincronizando: se reintenta cuando las partidas vuelvan a estar "tranquilas"
            log.LogDebug("{Game}: la interfaz está sincronizando, se reintentará", game.Name);
            _changes.MarkChanged(game.Id, DateTime.UtcNow);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception e)
        {
            log.LogError("{Game}: {Error}", game.Name, e.Message);
        }
    }

    /// <summary>Relee los juegos (los añade o edita la interfaz) y ajusta las carpetas vigiladas.</summary>
    private async Task ReloadGamesAsync()
    {
        var list = await games.GetGamesAsync();
        _games = list.ToDictionary(g => g.Id);

        foreach (var id in _watchers.Keys.Where(id => !_games.ContainsKey(id)).ToList())
            StopWatching(id);

        foreach (var game in list)
        {
            if (string.IsNullOrWhiteSpace(game.PathSave)) continue;
            var path = SaveSyncService.ExpandPath(game.PathSave);
            if (_watchedPaths.TryGetValue(game.Id, out var current) && current == path) continue;

            StopWatching(game.Id);
            if (Directory.Exists(path))
                StartWatching(game, path);
            // Si la carpeta no existe todavía, la revisión periódica la descargará cuando haya copia en la nube
        }
    }

    private void StartWatching(Videogame game, string path)
    {
        try
        {
            var watcher = new FileSystemWatcher(path)
            {
                IncludeSubdirectories = true,
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite | NotifyFilters.Size,
            };
            var id = game.Id;
            FileSystemEventHandler onChange = (_, _) => _changes.MarkChanged(id, DateTime.UtcNow);
            watcher.Changed += onChange;
            watcher.Created += onChange;
            watcher.Deleted += onChange;
            watcher.Renamed += (_, _) => _changes.MarkChanged(id, DateTime.UtcNow);
            watcher.Error += (_, e) =>
            {
                // Desbordamiento de eventos (muchos cambios a la vez): sincronizar por si acaso
                log.LogWarning("{Game}: error vigilando la carpeta ({Error})", game.Name, e.GetException().Message);
                _changes.MarkChanged(id, DateTime.UtcNow);
            };
            watcher.EnableRaisingEvents = true;

            _watchers[game.Id] = watcher;
            _watchedPaths[game.Id] = path;
            log.LogInformation("Vigilando {Game}: {Path}", game.Name, path);
        }
        catch (Exception e)
        {
            // En Linux puede fallar si se agota fs.inotify.max_user_watches
            log.LogError("{Game}: no se puede vigilar {Path}: {Error}. Se sincronizará solo en las revisiones periódicas.",
                game.Name, path, e.Message);
        }
    }

    private void StopWatching(long gameId)
    {
        if (_watchers.Remove(gameId, out var watcher)) watcher.Dispose();
        _watchedPaths.Remove(gameId);
    }
}
