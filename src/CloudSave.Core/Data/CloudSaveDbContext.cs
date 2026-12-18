using CloudSave.Core.Configuration;
using CloudSave.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace CloudSave.Core.Data;

/// <summary>
/// Contexto EF Core sobre SQLite. El mapeo respeta el esquema de la base de datos
/// original (tablas "GDrive" y "Videogames"), así que un CloudSave.db antiguo se
/// puede copiar a AppPaths.DatabaseFile y seguirá funcionando.
/// </summary>
public class CloudSaveDbContext : DbContext
{
    private readonly string _databaseFile;

    public CloudSaveDbContext() : this(AppPaths.DatabaseFile) { }

    public CloudSaveDbContext(string databaseFile)
    {
        _databaseFile = databaseFile;
    }

    public DbSet<Videogame> Videogames => Set<Videogame>();
    public DbSet<DriveFolder> DriveFolders => Set<DriveFolder>();

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        if (!options.IsConfigured)
            options.UseSqlite($"Data Source={_databaseFile}");
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<DriveFolder>(e =>
        {
            e.ToTable("GDrive");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
            e.Property(x => x.Name).HasColumnName("Name").IsRequired();
            e.Property(x => x.DriveId).HasColumnName("folder").IsRequired();
            e.Property(x => x.ParentId).HasColumnName("ParentId");
        });

        model.Entity<Videogame>(e =>
        {
            e.ToTable("Videogames");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
            e.Property(x => x.Name).HasColumnName("name").IsRequired();
            e.Property(x => x.Path).HasColumnName("path");
            e.Property(x => x.PathSave).HasColumnName("pathSave");
            e.Property(x => x.Created).HasColumnName("created");
            e.Property(x => x.Updated).HasColumnName("updated");
            e.Property(x => x.UploadDate).HasColumnName("uploadDate");
            e.Property(x => x.Upload).HasColumnName("upload");
            e.Property(x => x.FolderId).HasColumnName("folder");
            e.HasIndex(x => x.Name).IsUnique();
            e.HasOne(x => x.Folder)
             .WithMany(f => f.Videogames)
             .HasForeignKey(x => x.FolderId)
             .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
