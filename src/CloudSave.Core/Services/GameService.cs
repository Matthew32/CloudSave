using CloudSave.Core.Configuration;
using CloudSave.Core.Data;
using CloudSave.Core.Models;
using CloudSave.Core.Sync;
using Microsoft.EntityFrameworkCore;

namespace CloudSave.Core.Services;

/// <summary>Error con un mensaje pensado para mostrarse al usuario.</summary>
public sealed class CloudSaveException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>
/// Lógica de la aplicación: juegos en la base de datos y sus carpetas en Google Drive.
/// Cada operación usa su propio DbContext (corto), así los datos nunca quedan obsoletos
/// entre ventanas como pasaba con los contextos compartidos de WinForms.
/// </summary>
public sealed class GameService
{
    /// <summary>ParentId que marca la carpeta raíz de CloudSave (hija de "Mi unidad").</summary>
    private const long RootParentId = 0;

    private readonly GoogleDriveService _drive;
    private readonly GoogleOptions _options;
    private readonly Func<CloudSaveDbContext> _dbFactory;
    private readonly SyncStateStore? _syncState;
    private readonly SyncStatusStore? _syncStatus;

    public GameService(GoogleDriveService drive, GoogleOptions options,
        Func<CloudSaveDbContext>? dbFactory = null, SyncStateStore? syncState = null, SyncStatusStore? syncStatus = null)
    {
        _syncStatus = syncStatus;
        _drive = drive;
        _options = options;
        _dbFactory = dbFactory ?? (() => new CloudSaveDbContext());
        _syncState = syncState;
    }

    public GoogleDriveService Drive => _drive;

    /// <summary>Crea la base de datos si no existe.</summary>
    public async Task InitializeAsync()
    {
        await using var db = _dbFactory();
        await db.Database.EnsureCreatedAsync();
    }

    public async Task<List<Videogame>> GetGamesAsync()
    {
        await using var db = _dbFactory();
        return await db.Videogames.AsNoTracking().Include(g => g.Folder).OrderBy(g => g.Name).ToListAsync();
    }

    private Task<DriveFolder?> FindRootAsync(CloudSaveDbContext db) =>
        db.DriveFolders.FirstOrDefaultAsync(f => f.ParentId == RootParentId && f.Name == _options.RootFolderName);

    /// <summary>¿Está creada la carpeta raíz en la base de datos local? (No consulta a Google.)</summary>
    public async Task<bool> HasRootFolderAsync()
    {
        await using var db = _dbFactory();
        return await FindRootAsync(db) != null;
    }

    /// <summary>
    /// Conecta con Google Drive (abre el navegador la primera vez) y se asegura de que
    /// la carpeta raíz existe en Drive. Si se borró en Drive, la vuelve a crear.
    /// </summary>
    public async Task<DriveFolder> ConnectAsync(CancellationToken ct = default)
    {
        await using var db = _dbFactory();
        var root = await FindRootAsync(db);

        if (root != null && await _drive.FolderExistsAsync(root.DriveId, ct))
            return root;

        var driveId = await _drive.CreateFolderAsync(_options.RootFolderName, "root", ct);
        if (root == null)
        {
            root = new DriveFolder { Name = _options.RootFolderName, DriveId = driveId, ParentId = RootParentId };
            db.DriveFolders.Add(root);
        }
        else
        {
            root.DriveId = driveId;
        }
        await db.SaveChangesAsync(ct);
        return root;
    }

    public async Task DisconnectAsync() => await _drive.SignOutAsync();

    public async Task<Videogame> AddGameAsync(string name, string? path, string? pathSave, CancellationToken ct = default)
    {
        name = Validate(name, path, pathSave);

        await using var db = _dbFactory();
        if (await NameExistsAsync(db, name, exceptId: null))
            throw new CloudSaveException($"Ya existe un juego llamado \"{name}\".");

        var root = await ConnectAsync(ct);

        // Se crea primero la carpeta en Drive; si falla el guardado local se borra,
        // para no dejar carpetas huérfanas como hacía la versión anterior.
        var driveId = await _drive.CreateFolderAsync(name, root.DriveId, ct);
        try
        {
            var folder = new DriveFolder { Name = name, DriveId = driveId, ParentId = root.Id };
            var game = new Videogame
            {
                Name = name,
                Path = path,
                PathSave = pathSave,
                Created = DateTime.Now,
                Folder = folder,
            };
            db.Videogames.Add(game);
            await db.SaveChangesAsync(ct);
            return game;
        }
        catch
        {
            try { await _drive.DeleteAsync(driveId, CancellationToken.None); } catch { /* lo mejor posible */ }
            throw;
        }
    }

    public async Task UpdateGameAsync(long id, string name, string? path, string? pathSave, CancellationToken ct = default)
    {
        name = Validate(name, path, pathSave);

        await using var db = _dbFactory();
        var game = await db.Videogames.Include(g => g.Folder).FirstOrDefaultAsync(g => g.Id == id, ct)
                   ?? throw new CloudSaveException("El juego ya no existe.");

        if (await NameExistsAsync(db, name, exceptId: id))
            throw new CloudSaveException($"Ya existe otro juego llamado \"{name}\".");

        if (game.Folder != null && game.Name != name)
        {
            await _drive.RenameAsync(game.Folder.DriveId, name, ct);
            game.Folder.Name = name;
        }

        game.Name = name;
        game.Path = path;
        game.PathSave = pathSave;
        game.Updated = DateTime.Now;
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteGameAsync(long id, bool deleteFromDrive, CancellationToken ct = default)
    {
        await using var db = _dbFactory();
        var game = await db.Videogames.Include(g => g.Folder).FirstOrDefaultAsync(g => g.Id == id, ct);
        if (game == null) return;

        if (deleteFromDrive && game.Folder != null)
            await _drive.DeleteAsync(game.Folder.DriveId, ct);

        db.Videogames.Remove(game);
        if (game.Folder != null) db.DriveFolders.Remove(game.Folder);
        await db.SaveChangesAsync(ct);
        _syncState?.Remove(id);
        _syncStatus?.Remove(id);
    }

    /// <summary>Borra todos los datos locales y, si se pide, la carpeta raíz en Drive.</summary>
    public async Task ResetAllAsync(bool deleteFromDrive, CancellationToken ct = default)
    {
        await using var db = _dbFactory();
        if (deleteFromDrive)
        {
            var root = await FindRootAsync(db);
            if (root != null)
                await _drive.DeleteAsync(root.DriveId, ct);
        }

        await db.Videogames.ExecuteDeleteAsync(ct);
        await db.DriveFolders.ExecuteDeleteAsync(ct);
        _syncState?.Clear();
        _syncStatus?.Clear();
        CoverService.ClearCache();
    }

    private static Task<bool> NameExistsAsync(CloudSaveDbContext db, string name, long? exceptId)
    {
        var lower = name.ToLower();
        return db.Videogames.AnyAsync(g => g.Name.ToLower() == lower && g.Id != exceptId);
    }

    private static string Validate(string name, string? path, string? pathSave)
    {
        name = name?.Trim() ?? "";
        // La carpeta del juego es opcional; la de partidas es la que se sincroniza
        if (name.Length == 0 || string.IsNullOrWhiteSpace(pathSave))
            throw new CloudSaveException("Faltan el nombre o la carpeta de partidas.");
        return name;
    }
}
