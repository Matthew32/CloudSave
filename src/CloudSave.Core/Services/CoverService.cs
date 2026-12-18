using System.Security.Cryptography;
using System.Text;
using CloudSave.Core.Configuration;
using IGDB;
using IGDB.Models;

namespace CloudSave.Core.Services;

/// <summary>
/// Busca la portada de un juego en IGDB y la guarda en caché en disco
/// (~/.cache/CloudSave/covers) para no repetir la búsqueda en cada arranque.
/// </summary>
public sealed class CoverService
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };
    private readonly IgdbOptions _options;
    private IGDBClient? _client;
    private string? _clientKey; // claves con las que se creó _client

    public CoverService(IgdbOptions options)
    {
        _options = options;
    }

    public bool IsConfigured => _options.IsConfigured;

    /// <summary>
    /// Devuelve la ruta local de la portada, o null si no se encuentra el juego,
    /// no tiene portada o IGDB no está configurado. Nunca lanza por "no encontrado".
    /// </summary>
    public async Task<string?> GetCoverPathAsync(string gameName, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(gameName)) return null;

        var cacheFile = Path.Combine(AppPaths.CoverCacheDir, CacheKey(gameName) + ".jpg");
        if (File.Exists(cacheFile)) return cacheFile;
        if (!IsConfigured) return null;

        // Si el usuario cambia las claves en Ajustes, se crea un cliente nuevo
        var key = _options.ClientId + "\n" + _options.ClientSecret;
        if (_client == null || _clientKey != key)
        {
            _client = new IGDBClient(_options.ClientId, _options.ClientSecret);
            _clientKey = key;
        }

        // Escapamos comillas para que un nombre como 'Assassin"s' no rompa la consulta
        var safeName = gameName.Replace("\\", "\\\\").Replace("\"", "\\\"");
        var games = await _client.QueryAsync<Game>(IGDBClient.Endpoints.Games,
            query: $"search \"{safeName}\"; fields id,name,cover.image_id; limit 10;").ConfigureAwait(false);

        var imageId = PickCover(gameName, games?.Select(g => ((string?)g.Name, g.Cover?.Value?.ImageId)) ?? []);
        if (imageId == null) return null;

        var url = $"https://images.igdb.com/igdb/image/upload/t_cover_big/{imageId}.jpg";
        var bytes = await Http.GetByteArrayAsync(url, ct).ConfigureAwait(false);

        // Escritura atómica: primero a un temporal y luego se mueve
        var tmp = cacheFile + ".tmp";
        await File.WriteAllBytesAsync(tmp, bytes, ct).ConfigureAwait(false);
        File.Move(tmp, cacheFile, overwrite: true);
        return cacheFile;
    }

    /// <summary>
    /// Elige la portada: la del juego que se llama igual (sin contar mayúsculas, acentos ni
    /// signos), y si no hay ninguno, la del primer resultado de IGDB. Así «Elden Ring» no
    /// se queda con la portada de «Elden Ring Nightreign» aunque IGDB la ponga antes.
    /// </summary>
    public static string? PickCover(string gameName, IEnumerable<(string? Name, string? ImageId)> results)
    {
        var withCover = results.Where(r => !string.IsNullOrEmpty(r.ImageId)).ToList();
        var wanted = Normalize(gameName);
        return withCover.FirstOrDefault(r => Normalize(r.Name) == wanted).ImageId
               ?? withCover.FirstOrDefault().ImageId;
    }

    private static string Normalize(string? name)
    {
        if (string.IsNullOrEmpty(name)) return "";
        var sb = new StringBuilder();
        foreach (var c in name.Normalize(NormalizationForm.FormD))
        {
            if (char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
        }
        return sb.ToString();
    }

    public static void ClearCache()
    {
        foreach (var file in Directory.EnumerateFiles(AppPaths.CoverCacheDir))
            File.Delete(file);
    }

    private static string CacheKey(string gameName)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(gameName.Trim().ToLowerInvariant()));
        return Convert.ToHexString(hash, 0, 12).ToLowerInvariant();
    }
}
