namespace CloudSave.Core.Models;

/// <summary>Tabla "Videogames" (mismo esquema que la base de datos original).</summary>
public class Videogame
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    /// <summary>Carpeta de instalación del juego.</summary>
    public string? Path { get; set; }
    /// <summary>Carpeta donde el juego guarda las partidas.</summary>
    public string? PathSave { get; set; }
    public DateTime Created { get; set; }
    public DateTime? Updated { get; set; }
    public DateTime? UploadDate { get; set; }
    public bool Upload { get; set; }

    /// <summary>Id (en la tabla GDrive) de la carpeta de Drive del juego.</summary>
    public long? FolderId { get; set; }
    public DriveFolder? Folder { get; set; }
}
