namespace CloudSave.Core.Sync;

/// <summary>
/// Agrupa los cambios de archivos de cada juego: un juego solo está "listo" para
/// sincronizar cuando sus partidas llevan <c>quiet</c> sin cambiar. Así no se sube
/// nada a mitad de una escritura ni se hace una subida por cada archivo.
/// </summary>
public sealed class ChangeTracker
{
    private readonly Dictionary<long, DateTime> _lastChange = new();
    private readonly object _lock = new();

    public void MarkChanged(long gameId, DateTime nowUtc)
    {
        lock (_lock) _lastChange[gameId] = nowUtc;
    }

    public bool IsPending(long gameId)
    {
        lock (_lock) return _lastChange.ContainsKey(gameId);
    }

    /// <summary>Devuelve y retira los juegos que llevan al menos <paramref name="quiet"/> sin cambios.</summary>
    public IReadOnlyList<long> TakeDue(DateTime nowUtc, TimeSpan quiet)
    {
        lock (_lock)
        {
            var due = _lastChange.Where(kv => nowUtc - kv.Value >= quiet).Select(kv => kv.Key).ToList();
            foreach (var id in due) _lastChange.Remove(id);
            return due;
        }
    }

    public void Forget(long gameId)
    {
        lock (_lock) _lastChange.Remove(gameId);
    }
}
