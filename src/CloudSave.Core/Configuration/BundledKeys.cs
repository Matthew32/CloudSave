using System.Security.Cryptography;

namespace CloudSave.Core.Configuration;

/// <summary>
/// Claves con las que se distribuye CloudSave. Van cifradas dentro del programa (ver
/// CloudSave.Core.csproj) y solo se descifran en memoria, al usarlas. Esto las oculta de
/// la vista y de los buscadores automáticos de claves, pero no de quien se ponga a
/// investigar el programa: por eso la de IGDB se puede cambiar si alguien abusa de ella.
/// </summary>
public static class BundledKeys
{
    private static readonly Lazy<byte[]?> Json = new(Decrypt);

    /// <summary>¿Lleva este programa claves incluidas?</summary>
    public static bool Present => BundledSecret.Data != null;

    /// <summary>El appsettings.json incluido, descifrado, o null si no hay.</summary>
    internal static Stream? OpenJson() => Json.Value is { } bytes ? new MemoryStream(bytes, writable: false) : null;

    public static ApiKeys? Google => Read().Google;
    public static ApiKeys? Igdb => Read().Igdb;

    private static (ApiKeys? Google, ApiKeys? Igdb) Read()
    {
        using var stream = OpenJson();
        return stream == null ? (null, null) : UserKeys.Parse(stream);
    }

    private static byte[]? Decrypt()
    {
        if (BundledSecret.Data is not { } data || BundledSecret.Key is not { } key || BundledSecret.Iv is not { } iv)
            return null;
        using var aes = Aes.Create();
        aes.Key = key;
        return aes.DecryptCbc(data, iv);
    }
}
