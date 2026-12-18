using System.Text.Json;
using CloudSave.Core.Configuration;

namespace CloudSave.Core.Sync;

/// <summary>Lo que había en la última sincronización correcta de un juego en este equipo.</summary>
public sealed class GameSyncState
{
    /// <summary>Huella del contenido sincronizado (igual en local y en Drive en ese momento).</summary>
    public string Hash { get; set; } = "";
    public string? RemoteFileId { get; set; }
    public DateTime SyncedAtUtc { get; set; }
}

/// <summary>
/// Estado de sincronización por juego, guardado en sync-state.json (DataDir).
/// Va en un archivo aparte, no en la base de datos, para no cambiar el esquema
/// de la base de datos antigua. Es propio de cada equipo.
/// </summary>
public sealed class SyncStateStore
{
    private readonly string _file;
    private readonly object _lock = new();
    private Dictionary<long, GameSyncState>? _cache;

    public SyncStateStore(string? file = null)
    {
        _file = file ?? Path.Combine(AppPaths.DataDir, "sync-state.json");
    }

    public GameSyncState? Get(long gameId)
    {
        lock (_lock)
            return Load().TryGetValue(gameId, out var state) ? state : null;
    }

    public void Set(long gameId, GameSyncState state)
    {
        lock (_lock)
        {
            Load()[gameId] = state;
            Save();
        }
    }

    public void Remove(long gameId)
    {
        lock (_lock)
        {
            if (Load().Remove(gameId)) Save();
        }
    }

    public void Clear()
    {
        lock (_lock)
        {
            _cache = new();
            Save();
        }
    }

    private Dictionary<long, GameSyncState> Load()
    {
        if (_cache != null) return _cache;
        try
        {
            _cache = File.Exists(_file)
                ? JsonSerializer.Deserialize<Dictionary<long, GameSyncState>>(File.ReadAllText(_file)) ?? new()
                : new();
        }
        catch (JsonException)
        {
            _cache = new(); // archivo dañado: se trata como "nunca sincronizado"
        }
        return _cache;
    }

    private void Save()
    {
        var tmp = _file + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(_cache, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(tmp, _file, overwrite: true);
    }
}
