using Microsoft.Extensions.Configuration;

namespace CloudSave.Core.Configuration;

public sealed class GoogleOptions
{
    public string ClientId { get; set; } = "";
    public string ClientSecret { get; set; } = "";
    /// <summary>Nombre de la carpeta raíz que se crea en Google Drive.</summary>
    public string RootFolderName { get; set; } = "CloudSave";

    public bool IsConfigured => ClientId.Length > 0 && ClientSecret.Length > 0;
}

public sealed class IgdbOptions
{
    public string ClientId { get; set; } = "";
    public string ClientSecret { get; set; } = "";

    public bool IsConfigured => ClientId.Length > 0 && ClientSecret.Length > 0;
}

public sealed class SyncOptions
{
    /// <summary>Copias que se guardan en la nube por juego (las más antiguas se borran).</summary>
    public int KeepVersions { get; set; } = 5;
    /// <summary>Copias locales que se hacen antes de sobrescribir partidas al descargar.</summary>
    public int KeepLocalBackups { get; set; } = 5;
}

public sealed class WorkerOptions
{
    /// <summary>Cada cuántos minutos se revisan todos los juegos (cambios hechos desde otros equipos).</summary>
    public int IntervalMinutes { get; set; } = 15;
    /// <summary>Segundos sin cambios en las partidas antes de subirlas (evita subir a mitad de un guardado).</summary>
    public int QuietSeconds { get; set; } = 60;
}

/// <summary>
/// Configuración de la aplicación. Se lee, por orden de prioridad (el último gana):
///  1. appsettings.json junto al ejecutable
///  2. appsettings.json en la carpeta de configuración del usuario (AppPaths.SettingsFile)
///  3. Variables de entorno con prefijo CLOUDSAVE_ (p. ej. CLOUDSAVE_Google__ClientId)
/// Las claves nunca deben estar en el código fuente ni en git.
/// </summary>
public sealed class CloudSaveOptions
{
    public GoogleOptions Google { get; set; } = new();
    public IgdbOptions Igdb { get; set; } = new();
    public SyncOptions Sync { get; set; } = new();
    public WorkerOptions Worker { get; set; } = new();

    public static CloudSaveOptions Load()
    {
        var config = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "appsettings.json"), optional: true)
            .AddJsonFile(AppPaths.SettingsFile, optional: true)
            .AddEnvironmentVariables("CLOUDSAVE_")
            .Build();

        var options = new CloudSaveOptions();
        config.Bind(options);
        return options;
    }
}
