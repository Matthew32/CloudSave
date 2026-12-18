namespace CloudSave.Worker;

/// <summary>Archivos .desktop (autoarranque del escritorio en Linux sin systemd).</summary>
public static class DesktopEntry
{
    /// <summary>
    /// Valor de «Exec=» según la especificación de freedesktop: cada argumento entre comillas,
    /// escapando " ` $ \ dentro de ellas; después, cada \ se duplica (regla general de los
    /// valores de texto) y % se escribe %%.
    /// </summary>
    public static string ExecValue(string file, IEnumerable<string> args)
    {
        static string Quote(string arg)
        {
            var quoted = "\"" + arg.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("`", "\\`").Replace("$", "\\$") + "\"";
            return quoted.Replace("\\", "\\\\").Replace("%", "%%");
        }
        return string.Join(' ', new[] { file }.Concat(args).Select(Quote));
    }
}
