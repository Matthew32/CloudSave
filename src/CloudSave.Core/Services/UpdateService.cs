using System.Net.Http.Headers;
using System.Reflection;
using System.Text.Json;

namespace CloudSave.Core.Services;

/// <summary>Versión publicada más reciente que la instalada.</summary>
public sealed record AvailableUpdate(string Version, string Url);

/// <summary>
/// Mira en GitHub si hay una versión de CloudSave más nueva que la instalada. Solo consulta
/// la última Release pública (no envía nada del usuario) y no descarga ni instala nada:
/// la interfaz avisa y el usuario decide.
/// </summary>
public sealed class UpdateService
{
    public const string Repository = "MusbelDeveloper/CloudSave";
    private static readonly Uri LatestRelease = new($"https://api.github.com/repos/{Repository}/releases/latest");

    /// <summary>Versión de este programa (la de la etiqueta con la que se publicó).</summary>
    public static string CurrentVersion { get; } =
        typeof(UpdateService).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
        ?? typeof(UpdateService).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";

    // Después de CurrentVersion: los campos estáticos se inicializan en orden y el cliente la usa
    private static readonly HttpClient Http = CreateClient();

    /// <summary>
    /// La versión nueva, si la hay. Sin conexión, si GitHub no responde o si no se puede
    /// leer la respuesta, devuelve null: no avisar nunca es un error para el usuario.
    /// </summary>
    public async Task<AvailableUpdate?> CheckAsync(CancellationToken ct = default)
    {
        try
        {
            using var response = await Http.GetAsync(LatestRelease, ct).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode) return null;
            await using var stream = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
            using var json = await JsonDocument.ParseAsync(stream, cancellationToken: ct).ConfigureAwait(false);
            var root = json.RootElement;

            if (root.TryGetProperty("draft", out var draft) && draft.GetBoolean()) return null;
            if (root.TryGetProperty("prerelease", out var pre) && pre.GetBoolean()) return null;
            var tag = root.GetProperty("tag_name").GetString() ?? "";
            var url = root.GetProperty("html_url").GetString() ?? "";

            // Solo se abre una página de este repositorio, nunca otra dirección
            if (!url.StartsWith($"https://github.com/{Repository}/releases/", StringComparison.Ordinal)) return null;

            var latest = tag.TrimStart('v', 'V');
            return IsNewer(latest, CurrentVersion) ? new AvailableUpdate(latest, url) : null;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException
                                      or KeyNotFoundException or InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>
    /// ¿Es <paramref name="latest"/> más nueva que <paramref name="current"/>? Versiones del tipo
    /// 1.2.3 o 1.2.3-algo. Una versión de desarrollo (1.2.3-dev.4) es anterior a la 1.2.3.
    /// </summary>
    public static bool IsNewer(string latest, string current)
    {
        if (!TryParse(latest, out var l, out var lPre) || !TryParse(current, out var c, out var cPre)) return false;
        var cmp = l.CompareTo(c);
        if (cmp != 0) return cmp > 0;
        return cPre && !lPre; // misma versión: la definitiva es más nueva que la de desarrollo
    }

    private static bool TryParse(string text, out Version version, out bool prerelease)
    {
        text = text.Split('+')[0]; // sin metadatos de compilación
        var dash = text.IndexOf('-');
        prerelease = dash >= 0;
        var core = prerelease ? text[..dash] : text;
        if (Version.TryParse(core, out var v) && core.Count(ch => ch == '.') == 2)
        {
            version = v;
            return true;
        }
        version = new Version(0, 0, 0);
        return false;
    }

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15), MaxResponseContentBufferSize = 1024 * 1024 };
        // GitHub exige un User-Agent: solo el nombre y la versión del programa
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("CloudSave", CurrentVersion.Split('+')[0]));
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        return client;
    }
}
