using CloudSave.Core.Localization;
namespace CloudSave.Core.Sync;

/// <summary>Otro proceso (la interfaz o el servicio) está sincronizando ahora mismo.</summary>
public sealed class SyncBusyException() : Exception(L.T("Otro proceso de CloudSave está sincronizando; se reintentará."));

/// <summary>
/// Bloqueo entre procesos basado en un archivo abierto en exclusiva. Evita que la
/// interfaz y el servicio sincronicen a la vez. Si un proceso muere, el sistema
/// cierra el archivo y el bloqueo se libera solo.
/// </summary>
public static class SyncLock
{
    public static async Task<IDisposable> AcquireAsync(string lockFile, TimeSpan timeout, CancellationToken ct = default)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(lockFile)!);
        var deadline = DateTime.UtcNow + timeout;
        while (true)
        {
            try
            {
                var stream = new FileStream(lockFile, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None,
                    bufferSize: 1, FileOptions.None);
                // En Linux FileShare.None se traduce en un flock() advisory, que sí respetan
                // otros procesos .NET que abran el mismo archivo.
                return stream;
            }
            catch (IOException)
            {
                if (DateTime.UtcNow >= deadline) throw new SyncBusyException();
                await Task.Delay(250, ct).ConfigureAwait(false);
            }
        }
    }
}
