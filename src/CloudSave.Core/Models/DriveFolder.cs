namespace CloudSave.Core.Models;

/// <summary>Tabla "GDrive": carpetas creadas en Google Drive.</summary>
public class DriveFolder
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    /// <summary>Id de la carpeta en Google Drive.</summary>
    public string DriveId { get; set; } = "";
    public long? ParentId { get; set; }

    public ICollection<Videogame> Videogames { get; set; } = new List<Videogame>();
}
