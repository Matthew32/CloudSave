using Microsoft.Extensions.Configuration;

namespace CloudSave.Core.Configuration;

public sealed class GoogleOptions
{
    public string ClientId { get; set; } = "";
    public string ClientSecret { get; set; } = "";
    /// <summary>Nombre de la carpeta raíz que se crea en Google Drive.</summary>
    public string RootFolderName { get; set; } = "CloudSave";

    public bool IsConfigured => ClientId.Length > 0 && ClientSecret.Length > 0;

    /// <summary>De dónde salen las claves (no se lee del JSON: lo calcula Load).</summary>
    public KeySource Source { get; internal set; }
}

public sealed class IgdbOptions
{
    public string ClientId { get; set; } = "";
    public string ClientSecret { get; set; } = "";

    public bool IsConfigured => ClientId.Length > 0 && ClientSecret.Length > 0;

    /// <summary>De dónde salen las claves (no se lee del JSON: lo calcula Load).</summary>
    public KeySource Source { get; internal set; }
}

/// <summary>Origen de las claves de una API.</summary>
public enum KeySource
{
    /// <summary>No hay claves.</summary>
    None,
    /// <summary>Las que vienen con CloudSave (appsettings.json junto al ejecutable).</summary>
    Bundled,
    /// <summary>Las del usuario (Ajustes → «Usar mis propias claves»).</summary>
    User,
    /// <summary>Variables de entorno CLOUDSAVE_…</summary>
    Environment,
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
///  1. appsettings.json junto al ejecutable: las claves con las que se distribuye CloudSave
///  2. appsettings.json en la carpeta de configuración del usuario (AppPaths.SettingsFile):
///     sus propias claves, si las ha puesto en Ajustes (ver UserKeys)
///  3. Variables de entorno con prefijo CLOUDSAVE_ (p. ej. CLOUDSAVE_Google__ClientId)
/// Las claves nunca deben estar en el código fuente ni en git.
/// </summary>
public sealed class CloudSaveOptions
{
    public GoogleOptions Google { get; set; } = new();
    public IgdbOptions Igdb { get; set; } = new();
    public SyncOptions Sync { get; set; } = new();
    public WorkerOptions Worker { get; set; } = new();

    /// <summary>appsettings.json que se distribuye junto al ejecutable (no está en git).</summary>
    public static string BundledSettingsFile => Path.Combine(AppContext.BaseDirectory, "appsettings.json");

    public static CloudSaveOptions Load()
    {
        var config = new ConfigurationBuilder()
            .AddJsonFile(BundledSettingsFile, optional: true)
            .AddJsonFile(AppPaths.SettingsFile, optional: true)
            .AddEnvironmentVariables("CLOUDSAVE_")
            .Build();

        var options = new CloudSaveOptions();
        config.Bind(options);

        // Una clave vacía en el archivo del usuario (p. ej. copiado de la plantilla) no
        // debe tapar las que vienen con CloudSave
        if (!options.Google.IsConfigured || !options.Igdb.IsConfigured)
        {
            var bundled = new CloudSaveOptions();
            new ConfigurationBuilder().AddJsonFile(BundledSettingsFile, optional: true).Build().Bind(bundled);
            if (!options.Google.IsConfigured && bundled.Google.IsConfigured)
                (options.Google.ClientId, options.Google.ClientSecret) = (bundled.Google.ClientId, bundled.Google.ClientSecret);
            if (!options.Igdb.IsConfigured && bundled.Igdb.IsConfigured)
                (options.Igdb.ClientId, options.Igdb.ClientSecret) = (bundled.Igdb.ClientId, bundled.Igdb.ClientSecret);
        }

        var user = UserKeys.Read();
        options.Google.Source = SourceOf("Google", options.Google.IsConfigured, user.Google != null);
        options.Igdb.Source = SourceOf("Igdb", options.Igdb.IsConfigured, user.Igdb != null);
        return options;
    }

    private static KeySource SourceOf(string section, bool configured, bool userHasKeys)
    {
        if (!configured) return KeySource.None;
        if (Environment.GetEnvironmentVariable($"CLOUDSAVE_{section}__ClientId") != null) return KeySource.Environment;
        return userHasKeys ? KeySource.User : KeySource.Bundled;
    }

    /// <summary>
    /// Vuelve a leer la configuración sobre los objetos actuales, para que los servicios
    /// que ya los tienen (Drive, portadas…) vean las claves nuevas sin reiniciar.
    /// </summary>
    public void Reload()
    {
        var fresh = Load();
        Google.ClientId = fresh.Google.ClientId;
        Google.ClientSecret = fresh.Google.ClientSecret;
        Google.RootFolderName = fresh.Google.RootFolderName;
        Google.Source = fresh.Google.Source;
        Igdb.ClientId = fresh.Igdb.ClientId;
        Igdb.ClientSecret = fresh.Igdb.ClientSecret;
        Igdb.Source = fresh.Igdb.Source;
        Sync.KeepVersions = fresh.Sync.KeepVersions;
        Sync.KeepLocalBackups = fresh.Sync.KeepLocalBackups;
        Worker.IntervalMinutes = fresh.Worker.IntervalMinutes;
        Worker.QuietSeconds = fresh.Worker.QuietSeconds;
    }
}
