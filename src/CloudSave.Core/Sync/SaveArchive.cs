using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace CloudSave.Core.Sync;

/// <summary>
/// Operaciones sobre una carpeta de partidas: huella del contenido, comprimir y
/// restaurar. Las rutas dentro del zip usan siempre '/', así un zip creado en
/// Windows se restaura bien en Linux y al revés.
/// </summary>
public static class SaveArchive
{
    /// <summary>Huella de una carpeta sin archivos (o que no existe).</summary>
    public static readonly string EmptyHash = Hash(Array.Empty<(string Relative, string Full)>());

    /// <summary>Archivos de la carpeta, ordenados, con su ruta relativa normalizada a '/'.</summary>
    public static List<(string Relative, string Full)> ListFiles(string directory)
    {
        if (!Directory.Exists(directory)) return new();
        return Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories)
            .Select(full => (Relative: Path.GetRelativePath(directory, full).Replace('\\', '/'), Full: full))
            .OrderBy(f => f.Relative, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>
    /// SHA-256 de rutas relativas + contenido. No depende de fechas de modificación,
    /// así que copiar los archivos o cambiar de sistema no cuenta como "cambio".
    /// </summary>
    public static string ComputeHash(string directory) => Hash(ListFiles(directory));

    /// <summary>
    /// Huella del contenido de un zip. Da el mismo resultado que <see cref="ComputeHash"/>
    /// sobre la carpeta de la que salió (o en la que se restaure).
    /// </summary>
    public static string ComputeZipHash(string zipFile)
    {
        using var zip = ZipFile.OpenRead(zipFile);
        var entries = zip.Entries
            .Where(e => !e.FullName.EndsWith('/'))
            .Select(e => (Relative: e.FullName.Replace('\\', '/'), Entry: e))
            .OrderBy(e => e.Relative, StringComparer.Ordinal)
            .Select(e => (e.Relative, e.Entry.Length, (Func<Stream>)e.Entry.Open));
        return Hash(entries);
    }

    private static string Hash(IEnumerable<(string Relative, string Full)> files) =>
        Hash(files.Select(f => (f.Relative, new FileInfo(f.Full).Length,
            (Func<Stream>)(() => new FileStream(f.Full, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)))));

    private static string Hash(IEnumerable<(string Relative, long Length, Func<Stream> Open)> files)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[81920];
        foreach (var (relative, length, open) in files)
        {
            hash.AppendData(Encoding.UTF8.GetBytes(relative));
            hash.AppendData(new byte[] { 0 });
            hash.AppendData(BitConverter.GetBytes(length));
            using var stream = open();
            int read;
            while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
                hash.AppendData(buffer, 0, read);
        }
        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

    /// <summary>Comprime la carpeta en <paramref name="zipFile"/>.</summary>
    public static void CreateZip(string directory, string zipFile)
    {
        using var zip = ZipFile.Open(zipFile, ZipArchiveMode.Create);
        foreach (var (relative, full) in ListFiles(directory))
        {
            var entry = zip.CreateEntry(relative, CompressionLevel.Optimal);
            entry.LastWriteTime = File.GetLastWriteTime(full);
            using var source = new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var target = entry.Open();
            source.CopyTo(target);
        }
    }

    /// <summary>
    /// Sustituye el contenido de <paramref name="directory"/> por el del zip.
    /// Primero extrae a una carpeta temporal (si el zip está dañado no se toca nada)
    /// y rechaza entradas que intenten salir de la carpeta ("zip slip").
    /// </summary>
    public static void RestoreZip(string zipFile, string directory, string tempRoot)
    {
        var staging = Path.Combine(tempRoot, "restore-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(staging);
        try
        {
            var stagingRoot = Path.GetFullPath(staging) + Path.DirectorySeparatorChar;
            using (var zip = ZipFile.OpenRead(zipFile))
            {
                foreach (var entry in zip.Entries)
                {
                    var relative = entry.FullName.Replace('\\', '/');
                    if (relative.EndsWith('/')) continue; // carpeta
                    var target = Path.GetFullPath(Path.Combine(staging, relative));
                    if (!target.StartsWith(stagingRoot, StringComparison.Ordinal))
                        throw new InvalidDataException($"Entrada no válida en el zip: {entry.FullName}");
                    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                    entry.ExtractToFile(target, overwrite: true);
                }
            }

            Directory.CreateDirectory(directory);
            ClearDirectory(directory);
            CopyDirectory(staging, directory);
        }
        finally
        {
            try { Directory.Delete(staging, recursive: true); } catch { /* temporal */ }
        }
    }

    private static void ClearDirectory(string directory)
    {
        foreach (var file in Directory.EnumerateFiles(directory))
            File.Delete(file);
        foreach (var sub in Directory.EnumerateDirectories(directory))
            Directory.Delete(sub, recursive: true);
    }

    private static void CopyDirectory(string source, string target)
    {
        foreach (var dir in Directory.EnumerateDirectories(source, "*", SearchOption.AllDirectories))
            Directory.CreateDirectory(Path.Combine(target, Path.GetRelativePath(source, dir)));
        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            var dest = Path.Combine(target, Path.GetRelativePath(source, file));
            File.Copy(file, dest, overwrite: true);
            File.SetLastWriteTime(dest, File.GetLastWriteTime(file));
        }
    }
}
