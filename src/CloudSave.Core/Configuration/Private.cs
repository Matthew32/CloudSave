namespace CloudSave.Core.Configuration;

/// <summary>
/// Permisos para archivos con secretos (token de Google, claves propias): en Linux y
/// macOS solo los puede leer su dueño (carpetas 700, archivos 600). En Windows la
/// carpeta del perfil ya es privada y esto no hace nada.
/// </summary>
public static class Private
{
    private const UnixFileMode PrivateDirMode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
    private const UnixFileMode PrivateFileMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;

    /// <summary>Crea la carpeta si hace falta y la deja (a ella y a sus archivos) solo para el usuario.</summary>
    public static string EnsureDirectory(string dir)
    {
        if (OperatingSystem.IsWindows())
        {
            Directory.CreateDirectory(dir);
            return dir;
        }

        Directory.CreateDirectory(dir, PrivateDirMode);
        try
        {
            // Una carpeta creada por una versión anterior puede tener permisos 755/644
            if (File.GetUnixFileMode(dir) != PrivateDirMode)
                File.SetUnixFileMode(dir, PrivateDirMode);
            foreach (var file in Directory.EnumerateFiles(dir))
                RestrictFile(file);
        }
        catch (IOException) { /* lo mejor posible */ }
        catch (UnauthorizedAccessException) { }
        return dir;
    }

    /// <summary>Crea la carpeta si hace falta y la deja solo para el usuario (700), sin tocar su contenido.</summary>
    public static string EnsureDirectoryOnly(string dir)
    {
        if (OperatingSystem.IsWindows())
        {
            Directory.CreateDirectory(dir);
            return dir;
        }
        Directory.CreateDirectory(dir, PrivateDirMode);
        try
        {
            if (File.GetUnixFileMode(dir) != PrivateDirMode)
                File.SetUnixFileMode(dir, PrivateDirMode);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        return dir;
    }

    /// <summary>Deja el archivo solo para el usuario (600).</summary>
    public static void RestrictFile(string file)
    {
        if (OperatingSystem.IsWindows() || !File.Exists(file)) return;
        if (File.GetUnixFileMode(file) != PrivateFileMode)
            File.SetUnixFileMode(file, PrivateFileMode);
    }

    /// <summary>
    /// Escribe el archivo de forma atómica y con permisos 600 desde el principio
    /// (no hay ni un instante en que otro usuario pueda leerlo).
    /// </summary>
    public static void WriteAllText(string file, string contents)
    {
        var tmp = $"{file}.{Environment.ProcessId}.tmp";
        var options = new FileStreamOptions { Mode = FileMode.Create, Access = FileAccess.Write };
        if (!OperatingSystem.IsWindows())
            options.UnixCreateMode = PrivateFileMode;
        using (var stream = new FileStream(tmp, options))
        using (var writer = new StreamWriter(stream))
            writer.Write(contents);
        File.Move(tmp, file, overwrite: true);
        RestrictFile(file);
    }
}
