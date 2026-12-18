using System.IO.Compression;
using System.Runtime.Versioning;
using CloudSave.Core.Sync;
using Xunit;

namespace CloudSave.Core.Tests;

[UnsupportedOSPlatform("windows")]
public sealed class SymlinkTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("cloudsave-sec-").FullName;
    private string P(params string[] parts) => Path.Combine(new[] { _root }.Concat(parts).ToArray());

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [SkippableUnixFact] // crear enlaces simbólicos en Windows pide permisos especiales
    public void ListFiles_DoesNotFollowSymlinks()
    {
        Directory.CreateDirectory(P("secret"));
        File.WriteAllText(P("secret", "id_rsa"), "privado");
        Directory.CreateDirectory(P("saves", "pfx", "dosdevices"));
        File.WriteAllText(P("saves", "slot.sav"), "partida");
        Directory.CreateSymbolicLink(P("saves", "pfx", "dosdevices", "z:"), P("secret"));
        File.CreateSymbolicLink(P("saves", "link.txt"), P("secret", "id_rsa"));

        var files = SaveArchive.ListFiles(P("saves")).Select(f => f.Relative).ToList();

        Assert.Equal(new[] { "slot.sav" }, files);
    }

    [SkippableUnixFact] // crear enlaces simbólicos en Windows pide permisos especiales
    public void RestoreZip_NeverWritesThroughASymlink()
    {
        // En la carpeta hay un enlace «sub» que apunta fuera; la copia trae sub/x.txt
        Directory.CreateDirectory(P("outside"));
        Directory.CreateDirectory(P("saves"));
        File.WriteAllText(P("saves", "slot.sav"), "local");
        Directory.CreateSymbolicLink(P("saves", "sub"), P("outside"));
        var zip = P("evil.zip");
        using (var z = ZipFile.Open(zip, ZipArchiveMode.Create))
        {
            using (var w = new StreamWriter(z.CreateEntry("sub/x.txt").Open())) w.Write("mal");
            using (var w = new StreamWriter(z.CreateEntry("slot.sav").Open())) w.Write("nube");
        }
        Directory.CreateDirectory(P("tmp"));

        Assert.Throws<InvalidDataException>(() => SaveArchive.RestoreZip(zip, P("saves"), P("tmp")));

        Assert.Empty(Directory.GetFiles(P("outside")));
        Assert.Equal("local", File.ReadAllText(P("saves", "slot.sav"))); // no se tocó nada
    }

    [SkippableUnixFact] // crear enlaces simbólicos en Windows pide permisos especiales
    public void RestoreZip_KeepsSymlinksAndWhatTheyPointTo()
    {
        Directory.CreateDirectory(P("outside"));
        File.WriteAllText(P("outside", "keep.txt"), "no borrar");
        Directory.CreateDirectory(P("saves"));
        Directory.CreateSymbolicLink(P("saves", "link"), P("outside"));
        var zip = P("ok.zip");
        using (var z = ZipFile.Open(zip, ZipArchiveMode.Create))
        using (var w = new StreamWriter(z.CreateEntry("slot.sav").Open())) w.Write("nube");
        Directory.CreateDirectory(P("tmp"));

        SaveArchive.RestoreZip(zip, P("saves"), P("tmp"));

        Assert.Equal("nube", File.ReadAllText(P("saves", "slot.sav")));
        Assert.Equal("no borrar", File.ReadAllText(P("outside", "keep.txt")));
    }
}

public sealed class ZipLimitTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("cloudsave-zip-").FullName;
    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void RestoreZip_RejectsTooManyEntries_WithoutTouchingTheFolder()
    {
        var zip = Path.Combine(_root, "many.zip");
        using (var z = ZipFile.Open(zip, ZipArchiveMode.Create))
            for (var i = 0; i <= SaveArchive.MaxRestoreEntries; i++)
                z.CreateEntry($"f{i}", CompressionLevel.NoCompression);
        var saves = Directory.CreateDirectory(Path.Combine(_root, "saves")).FullName;
        File.WriteAllText(Path.Combine(saves, "slot.sav"), "local");

        Assert.Throws<InvalidDataException>(() => SaveArchive.RestoreZip(zip, saves, _root));
        Assert.Equal("local", File.ReadAllText(Path.Combine(saves, "slot.sav")));
    }
}

public sealed class SavePathGuardTests
{
    private static readonly string Home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    [Fact]
    public void RejectsBroadFolders()
    {
        Assert.NotNull(SavePathGuard.Check(Home));
        Assert.NotNull(SavePathGuard.Check(Home + Path.DirectorySeparatorChar));
        Assert.NotNull(SavePathGuard.Check(Path.GetPathRoot(Home)!));
        Assert.NotNull(SavePathGuard.Check(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)));
        Assert.NotNull(SavePathGuard.Check(Path.Combine(Home, ".local", "share")));
        Assert.NotNull(SavePathGuard.Check("relativa/partidas"));
        Assert.NotNull(SavePathGuard.Check(""));
    }

    [Fact]
    public void RejectsFoldersContainingCloudSaveData() =>
        Assert.NotNull(SavePathGuard.Check(Path.GetDirectoryName(Core.Configuration.AppPaths.DataDir)!));

    [Fact]
    public void AcceptsAGameFolder()
    {
        Assert.Null(SavePathGuard.Check(Path.Combine(Home, ".local", "share", "HollowKnight")));
        Assert.Null(SavePathGuard.Check(Path.Combine(Home, "Saved Games", "EldenRing")));
    }

    [Fact]
    public void RejectsAWholeWinePrefix()
    {
        var prefix = Directory.CreateTempSubdirectory("cloudsave-pfx-").FullName;
        try
        {
            Directory.CreateDirectory(Path.Combine(prefix, "drive_c"));
            Assert.NotNull(SavePathGuard.Check(prefix));
            Assert.Null(SavePathGuard.Check(Path.Combine(prefix, "drive_c", "users", "steamuser", "Saves")));
        }
        finally { Directory.Delete(prefix, recursive: true); }
    }
}
