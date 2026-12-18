using CloudSave.Core.Configuration;
using CloudSave.Core.Data;
using CloudSave.Core.Models;
using CloudSave.Core.Sync;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace CloudSave.Core.Services;

/// <summary>Error con un mensaje pensado para mostrarse al usuario.</summary>
public sealed class CloudSaveException(string message, Exception? inner = null) : Exception(message, inner);

/// <param name="Account">Cuenta con la que se acaba de entrar.</param>
/// <param name="PreviousAccount">Si no es null, los juegos están enlazados a esta otra cuenta.</param>
/// <param name="GameCount">Juegos en la base de datos.</param>
public sealed record SignInCheck(DriveAccount Account, DriveAccount? PreviousAccount, int GameCount)
{
    public bool IsOtherAccount => PreviousAccount != null && GameCount > 0;
}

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
    private readonly string _accountFile;

    public GameService(GoogleDriveService drive, GoogleOptions options,
        Func<CloudSaveDbContext>? dbFactory = null, SyncStateStore? syncState = null, SyncStatusStore? syncStatus = null,
        string? accountFile = null)
    {
        _accountFile = accountFile ?? AppPaths.AccountFile;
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
    /// Devuelve la carpeta raíz de CloudSave en Drive. Si ya no existe (se borró, o la
    /// base de datos es de otra cuenta) vuelve a enlazar todo con <see cref="RelinkAsync"/>.
    /// </summary>
    public async Task<DriveFolder> ConnectAsync(CancellationToken ct = default)
    {
        await using (var db = _dbFactory())
        {
            var root = await FindRootAsync(db);
            if (root != null && await _drive.FolderExistsAsync(root.DriveId, ct))
                return root;
        }
        return await RelinkAsync(ct);
    }

    /// <summary>
    /// Enlaza la base de datos con las carpetas de la cuenta de Drive actual: reutiliza
    /// las que ya existan con el mismo nombre (CloudSave/&lt;juego&gt;) y crea las que falten.
    /// Se olvida el estado de sincronización, así la primera sincronización compara las
    /// partidas locales con lo que haya en esa cuenta (y pregunta si no coinciden).
    /// </summary>
    public async Task<DriveFolder> RelinkAsync(CancellationToken ct = default)
    {
        await using var db = _dbFactory();
        var root = await FindRootAsync(db);

        var rootId = await FindOrCreateFolderAsync(_options.RootFolderName, "root", ct);
        if (root == null)
        {
            root = new DriveFolder { Name = _options.RootFolderName, DriveId = rootId, ParentId = RootParentId };
            db.DriveFolders.Add(root);
        }
        else
        {
            root.DriveId = rootId;
        }

        var existing = await _drive.ListFoldersAsync(rootId, ct);
        var games = await db.Videogames.Include(g => g.Folder).ToListAsync(ct);
        foreach (var game in games)
        {
            if (game.Folder == null) continue;
            var match = existing.FirstOrDefault(f => string.Equals(f.Name, game.Name, StringComparison.OrdinalIgnoreCase));
            game.Folder.DriveId = match?.Id ?? await _drive.CreateFolderAsync(game.Name, rootId, ct);
            game.Folder.Name = game.Name;
            game.Folder.ParentId = root.Id;
        }
        await db.SaveChangesAsync(ct);

        if (games.Count > 0)
        {
            _syncState?.Clear();
            _syncStatus?.Clear();
        }
        return root;
    }

    private async Task<string> FindOrCreateFolderAsync(string name, string parentId, CancellationToken ct)
    {
        var folders = await _drive.ListFoldersAsync(parentId, ct);
        var match = folders.FirstOrDefault(f => f.Name == name);
        return match?.Id ?? await _drive.CreateFolderAsync(name, parentId, ct);
    }

    // ---------------------------------------------------------------- Cuenta de Google

    /// <summary>
    /// Cuenta de Google a la que pertenecen las carpetas de Drive guardadas en la base de
    /// datos (se conserva al cerrar sesión, para notar si después se entra con otra).
    /// </summary>
    public DriveAccount? KnownAccount
    {
        get
        {
            try
            {
                return File.Exists(_accountFile)
                    ? JsonSerializer.Deserialize<DriveAccount>(File.ReadAllText(_accountFile))
                    : null;
            }
            catch (JsonException) { return null; }
        }
    }

    private void SaveAccount(DriveAccount account) =>
        Private.WriteAllText(_accountFile, JsonSerializer.Serialize(account));

    /// <summary>
    /// Inicia sesión (abre el navegador si hace falta) y dice si es una cuenta distinta
    /// de aquella en la que están las carpetas de los juegos.
    /// </summary>
    public async Task<SignInCheck> SignInAsync(CancellationToken ct = default)
    {
        var account = await _drive.GetAccountAsync(ct);
        var known = KnownAccount;
        await using var db = _dbFactory();
        var gameCount = await db.Videogames.CountAsync(ct);
        var isOther = known != null && known.Email.Length > 0 &&
                      !string.Equals(known.Email, account.Email, StringComparison.OrdinalIgnoreCase);
        return new SignInCheck(account, isOther ? known : null, gameCount);
    }

    /// <summary>Termina el inicio de sesión: deja la carpeta raíz lista y recuerda la cuenta.</summary>
    public async Task<DriveFolder> CompleteSignInAsync(DriveAccount account, bool otherAccount, CancellationToken ct = default)
    {
        var root = otherAccount ? await RelinkAsync(ct) : await ConnectAsync(ct);
        SaveAccount(account);
        return root;
    }

    /// <summary>Guarda la cuenta conectada sin tocar las carpetas (bases de datos anteriores a esta versión).</summary>
    public async Task<DriveAccount> RememberCurrentAccountAsync(CancellationToken ct = default)
    {
        var account = await _drive.GetAccountAsync(ct);
        SaveAccount(account);
        return account;
    }

    public async Task DisconnectAsync() => await _drive.SignOutAsync();

    public async Task<Videogame> AddGameAsync(string name, string? path, string? pathSave, CancellationToken ct = default)
    {
        name = Validate(name, path, pathSave);

        await using var db = _dbFactory();
        if (await NameExistsAsync(db, name, exceptId: null))
            throw new CloudSaveException($"Ya existe un juego llamado \"{name}\".");

        var root = await ConnectAsync(ct);

        // Si el juego ya se añadió en otro equipo, su carpeta ya está en Drive: se usa esa,
        // así los dos equipos sincronizan con la misma. Si no, se crea primero la carpeta en
        // Drive y, si luego falla el guardado local, se borra para no dejarla huérfana.
        var existing = (await _drive.ListFoldersAsync(root.DriveId, ct))
            .FirstOrDefault(f => string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase));
        var created = existing == null;
        var driveId = existing?.Id ?? await _drive.CreateFolderAsync(name, root.DriveId, ct);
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
            if (created)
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
        File.Delete(_accountFile);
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
        // Una ruta de otro sistema se puede guardar (se avisa al sincronizar); una de este
        // equipo no puede ser una carpeta general que se vaciaría al descargar
        var expanded = SaveSyncService.ExpandPath(pathSave);
        if (!SaveSyncService.LooksLikeOtherOs(expanded) && SavePathGuard.Check(expanded) is { } problem)
            throw new CloudSaveException(problem);
        return name;
    }
}
