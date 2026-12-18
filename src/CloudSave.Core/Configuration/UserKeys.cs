using System.Text.Json;
using System.Text.Json.Nodes;
using CloudSave.Core.Localization;

namespace CloudSave.Core.Configuration;

/// <summary>Par de claves de una API.</summary>
public sealed record ApiKeys(string ClientId, string ClientSecret);

/// <summary>
/// Claves propias del usuario, guardadas en ~/.config/CloudSave/appsettings.json (permisos
/// 600). Tienen prioridad sobre las que vienen con CloudSave. El resto del archivo
/// (Sync, Worker…) se conserva al guardar.
/// </summary>
public static class UserKeys
{
    private static readonly JsonSerializerOptions WriteOptions = new() { WriteIndented = true };

    public static (ApiKeys? Google, ApiKeys? Igdb) Read(string? file = null)
    {
        var root = ReadRoot(file ?? AppPaths.SettingsFile);
        return (KeysIn(root, "Google"), KeysIn(root, "Igdb"));
    }

    /// <summary>Guarda (o, con null, quita) las claves propias de cada API.</summary>
    public static void Save(ApiKeys? google, ApiKeys? igdb, string? file = null)
    {
        file ??= AppPaths.SettingsFile;
        var root = ReadRoot(file) ?? new JsonObject();
        SetKeys(root, "Google", google);
        SetKeys(root, "Igdb", igdb);
        Private.WriteAllText(file, root.ToJsonString(WriteOptions));
    }

    /// <summary>Claves de un appsettings.json ya abierto (p. ej. el incluido en el programa).</summary>
    internal static (ApiKeys? Google, ApiKeys? Igdb) Parse(Stream json)
    {
        var root = JsonNode.Parse(json,
            documentOptions: new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true })
            as JsonObject;
        return (KeysIn(root, "Google"), KeysIn(root, "Igdb"));
    }

    private static JsonObject? ReadRoot(string file)
    {
        if (!File.Exists(file)) return null;
        Private.RestrictFile(file);
        try
        {
            return JsonNode.Parse(File.ReadAllText(file),
                documentOptions: new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true })
                as JsonObject;
        }
        catch (JsonException e)
        {
            throw new InvalidDataException(L.T($"{file} no es un JSON válido: {e.Message}"), e);
        }
    }

    private static ApiKeys? KeysIn(JsonObject? root, string section)
    {
        if (root?[section] is not JsonObject obj) return null;
        var id = (obj["ClientId"] as JsonValue)?.GetValue<string>() ?? "";
        var secret = (obj["ClientSecret"] as JsonValue)?.GetValue<string>() ?? "";
        return id.Length > 0 && secret.Length > 0 ? new ApiKeys(id, secret) : null;
    }

    private static void SetKeys(JsonObject root, string section, ApiKeys? keys)
    {
        if (keys == null)
        {
            // Se quitan del todo: una clave vacía taparía la que viene con CloudSave
            if (root[section] is JsonObject existing)
            {
                existing.Remove("ClientId");
                existing.Remove("ClientSecret");
                if (existing.Count == 0) root.Remove(section);
            }
            return;
        }

        if (root[section] is not JsonObject obj)
            root[section] = obj = new JsonObject();
        obj["ClientId"] = keys.ClientId.Trim();
        obj["ClientSecret"] = keys.ClientSecret.Trim();
    }
}
