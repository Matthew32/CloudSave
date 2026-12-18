using System.Text.Json;
using System.Text.Json.Serialization;
using CloudSave.Core.Configuration;

namespace CloudSave.Core.Sync;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum SyncStatusKind { Ok, Conflict, Error }

/// <summary>Resultado de la última sincronización de un juego (la haga la interfaz o el servicio).</summary>
public sealed class GameSyncStatus
{
    public SyncStatusKind Kind { get; set; }
    public string Message { get; set; } = "";
    public DateTime AtUtc { get; set; }
    /// <summary>"gui" o "worker".</summary>
    public string Source { get; set; } = "";
}

/// <summary>
/// Estado compartido entre la interfaz y el servicio (sync-status.json en DataDir).
/// Así la interfaz puede mostrar un conflicto que encontró el servicio, y al
/// resolverlo desaparece también para el servicio. Se lee siempre de disco:
/// el archivo es pequeño y lo escriben dos procesos.
/// </summary>
public sealed class SyncStatusStore
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    private readonly string _file;
    private readonly string _heartbeatFile;
    private readonly object _lock = new();

    public SyncStatusStore(string? file = null, string? heartbeatFile = null)
    {
        _file = file ?? Path.Combine(AppPaths.DataDir, "sync-status.json");
        _heartbeatFile = heartbeatFile ?? Path.Combine(AppPaths.DataDir, "worker.heartbeat");
    }

    public IReadOnlyDictionary<long, GameSyncStatus> GetAll()
    {
        lock (_lock) return Load();
    }

    public GameSyncStatus? Get(long gameId)
    {
        lock (_lock) return Load().TryGetValue(gameId, out var s) ? s : null;
    }

    public void Set(long gameId, SyncStatusKind kind, string message, string source)
    {
        lock (_lock)
        {
            var all = Load();
            all[gameId] = new GameSyncStatus { Kind = kind, Message = message, AtUtc = DateTime.UtcNow, Source = source };
            Save(all);
        }
    }

    public void Remove(long gameId)
    {
        lock (_lock)
        {
            var all = Load();
            if (all.Remove(gameId)) Save(all);
        }
    }

    public void Clear()
    {
        lock (_lock) Save(new());
    }

    // ---- Latido del servicio: así la interfaz sabe si está en marcha ----

    public void TouchHeartbeat()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_heartbeatFile)!);
        File.WriteAllText(_heartbeatFile, DateTime.UtcNow.ToString("O"));
    }

    /// <summary>Último latido del servicio, o null si nunca ha funcionado.</summary>
    public DateTime? LastHeartbeatUtc =>
        File.Exists(_heartbeatFile) ? File.GetLastWriteTimeUtc(_heartbeatFile) : null;

    public bool IsWorkerAlive(TimeSpan maxAge) =>
        LastHeartbeatUtc is { } t && DateTime.UtcNow - t < maxAge;

    private Dictionary<long, GameSyncStatus> Load()
    {
        try
        {
            if (!File.Exists(_file)) return new();
            return JsonSerializer.Deserialize<Dictionary<long, GameSyncStatus>>(File.ReadAllText(_file), Json) ?? new();
        }
        catch (Exception e) when (e is JsonException or IOException)
        {
            return new(); // dañado o a medio escribir por el otro proceso: se trata como vacío
        }
    }

    private void Save(Dictionary<long, GameSyncStatus> all)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
        var tmp = $"{_file}.{Environment.ProcessId}.tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(all, Json));
        File.Move(tmp, _file, overwrite: true);
    }
}
