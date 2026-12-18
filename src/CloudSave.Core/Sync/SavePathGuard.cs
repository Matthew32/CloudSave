using CloudSave.Core.Configuration;
using CloudSave.Core.Localization;

namespace CloudSave.Core.Sync;

/// <summary>
/// Evita elegir como «carpeta de partidas» una carpeta demasiado amplia. Al descargar,
/// CloudSave sustituye todo su contenido por la copia de la nube: con la carpeta personal,
/// Documentos o la raíz del disco, se perderían archivos que no son partidas.
/// </summary>
public static class SavePathGuard
{
    /// <summary>Motivo por el que la carpeta (ya expandida) no vale, o null si vale.</summary>
    public static string? Check(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return L.T("Falta la carpeta de partidas.");
        if (!Path.IsPathFullyQualified(path))
            return L.T("La carpeta de partidas tiene que ser una ruta completa (por ejemplo ~/… o C:\\…).");

        var full = Path.GetFullPath(path);
        if (string.Equals(full.TrimEnd('/', '\\'), (Path.GetPathRoot(full) ?? "").TrimEnd('/', '\\'), Comparison))
            return L.T("No se puede usar la raíz del disco como carpeta de partidas.");
        full = Normalize(full);

        foreach (var forbidden in ForbiddenFolders())
            if (Same(full, forbidden))
                return L.T($"«{path}» es una carpeta general, no la de un juego: al descargar se borraría todo lo que contiene. Elige la subcarpeta donde el juego guarda sus partidas.");

        // Tampoco una carpeta que contenga los datos de CloudSave (se borrarían al restaurar)
        foreach (var own in OwnFolders())
            if (IsInside(own, full))
                return L.T("Esa carpeta contiene los datos de CloudSave. Elige la subcarpeta del juego.");

        // Un prefijo de Wine/Proton entero (con drive_c y dosdevices) es todo un «Windows»
        if (Directory.Exists(Path.Combine(full, "drive_c")) || Directory.Exists(Path.Combine(full, "dosdevices")))
            return L.T("Es un prefijo de Wine/Proton entero. Elige la carpeta de partidas que hay dentro (normalmente en drive_c/users/steamuser/…).");

        return null;
    }

    private static IEnumerable<string> ForbiddenFolders()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var special = new[]
        {
            Environment.SpecialFolder.UserProfile, Environment.SpecialFolder.Desktop,
            Environment.SpecialFolder.MyDocuments, Environment.SpecialFolder.MyMusic,
            Environment.SpecialFolder.MyPictures, Environment.SpecialFolder.MyVideos,
            Environment.SpecialFolder.ApplicationData, Environment.SpecialFolder.LocalApplicationData,
            Environment.SpecialFolder.CommonApplicationData, Environment.SpecialFolder.ProgramFiles,
            Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.Windows,
            Environment.SpecialFolder.System, Environment.SpecialFolder.Templates,
        };
        foreach (var f in special)
        {
            var p = Environment.GetFolderPath(f);
            if (!string.IsNullOrEmpty(p)) yield return p;
        }
        if (string.IsNullOrEmpty(home)) yield break;
        foreach (var sub in new[] { "Downloads", "Descargas", "Saved Games", "AppData", ".local", ".local/share",
                     ".config", ".cache", ".steam", ".steam/steam", ".local/share/Steam",
                     ".local/share/Steam/steamapps", ".local/share/Steam/steamapps/common",
                     ".local/share/Steam/steamapps/compatdata", "Games" })
            yield return Path.Combine(home, sub);
        if (!OperatingSystem.IsWindows())
            foreach (var dir in new[] { "/home", "/root", "/usr", "/etc", "/var", "/opt", "/tmp", "/mnt", "/media",
                         "/run", "/srv", "/boot", "/bin", "/lib" })
                yield return dir;
    }

    private static IEnumerable<string> OwnFolders()
    {
        yield return AppPaths.ConfigDir;
        yield return AppPaths.DataDir;
    }

    private static string Normalize(string path) =>
        Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

    private static StringComparison Comparison =>
        OperatingSystem.IsWindows() || OperatingSystem.IsMacOS() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    private static bool Same(string a, string b) => string.Equals(Normalize(a), Normalize(b), Comparison);

    /// <summary>¿Está <paramref name="inner"/> dentro de <paramref name="outer"/> (o es la misma)?</summary>
    private static bool IsInside(string inner, string outer)
    {
        var i = Normalize(inner) + Path.DirectorySeparatorChar;
        var o = Normalize(outer) + Path.DirectorySeparatorChar;
        return i.StartsWith(o, Comparison);
    }
}
