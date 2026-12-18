using System.Text;

namespace CloudSave.Worker;

public static class SystemdUnit
{
    /// <summary>Contenido del servicio de usuario de systemd que lanza «CloudSave, opción worker».</summary>
    public static string Build(string file, IEnumerable<string> args, string? dotnetRoot)
    {
        static string Quote(string s) => "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("%", "%%") + "\"";
        var sb = new StringBuilder();
        sb.AppendLine("# Creado por CloudSave (Ajustes → Sincronizar en segundo plano). No lo edites a mano.");
        sb.AppendLine("[Unit]");
        sb.AppendLine("Description=CloudSave: sincroniza las partidas guardadas con Google Drive");
        sb.AppendLine("After=network-online.target");
        sb.AppendLine();
        sb.AppendLine("[Service]");
        sb.AppendLine("Type=notify");
        sb.AppendLine("ExecStart=" + string.Join(' ', new[] { file }.Concat(args).Select(Quote)));
        if (dotnetRoot != null) sb.AppendLine("Environment=" + Quote("DOTNET_ROOT=" + dotnetRoot));
        sb.AppendLine("Restart=on-failure");
        sb.AppendLine("RestartSec=30");
        // Que no moleste mientras se juega
        sb.AppendLine("Nice=10");
        sb.AppendLine("IOSchedulingClass=idle");
        sb.AppendLine();
        sb.AppendLine("[Install]");
        sb.AppendLine("WantedBy=default.target");
        return sb.ToString();
    }
}
