using System.Text.Json;
using CloudSave.Core.Configuration;

namespace CloudSave.Desktop.Services;

/// <summary>Preferencias de la interfaz (ui.json en la carpeta de datos). Separadas de appsettings.json,
/// que edita el usuario, para no sobrescribírselo.</summary>
public sealed class UiSettings
{
    /// <summary>0 = el del sistema, 1 = claro, 2 = oscuro.</summary>
    public int Theme { get; set; }

    /// <summary>Idioma: "" = el del sistema, "es" o "en". Se aplica al arrancar.</summary>
    public string Language { get; set; } = "";

    /// <summary>Avisar al abrir CloudSave si hay una versión nueva en GitHub.</summary>
    public bool CheckForUpdates { get; set; } = true;

    private static string FilePath => Path.Combine(AppPaths.DataDir, "ui.json");

    public static UiSettings Load()
    {
        try
        {
            return File.Exists(FilePath)
                ? JsonSerializer.Deserialize<UiSettings>(File.ReadAllText(FilePath)) ?? new()
                : new();
        }
        catch (Exception e) when (e is JsonException or IOException)
        {
            return new();
        }
    }

    public void Save()
    {
        try { File.WriteAllText(FilePath, JsonSerializer.Serialize(this)); }
        catch (IOException) { /* no es crítico */ }
    }
}
