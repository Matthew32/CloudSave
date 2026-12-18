using System.Text.Json.Nodes;
using CloudSave.Core.Configuration;

namespace CloudSave.Core.Tests;

public sealed class UserKeysTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "cloudsave-keys-" + Guid.NewGuid().ToString("N"));
    private string File_ => Path.Combine(_dir, "appsettings.json");

    public UserKeysTests() => Directory.CreateDirectory(_dir);
    public void Dispose() => Directory.Delete(_dir, recursive: true);

    [Fact]
    public void SaveAndRead_RoundTrip_TrimsValues()
    {
        UserKeys.Save(new ApiKeys(" id.apps.googleusercontent.com ", " secret "), null, File_);

        var (google, igdb) = UserKeys.Read(File_);
        Assert.Equal(new ApiKeys("id.apps.googleusercontent.com", "secret"), google);
        Assert.Null(igdb);
    }

    [Fact]
    public void Save_KeepsOtherSettings_AndRemovingKeysLeavesNoEmptyValues()
    {
        File.WriteAllText(File_, """
            {
              // comentario
              "Google": { "RootFolderName": "Partidas" },
              "Sync": { "KeepVersions": 9 },
            }
            """);

        UserKeys.Save(new ApiKeys("g", "gs"), new ApiKeys("i", "is"), File_);
        UserKeys.Save(null, null, File_);

        var root = JsonNode.Parse(File.ReadAllText(File_))!.AsObject();
        Assert.Equal(9, root["Sync"]!["KeepVersions"]!.GetValue<int>());
        Assert.Equal("Partidas", root["Google"]!["RootFolderName"]!.GetValue<string>());
        // Una clave vacía taparía las que vienen con CloudSave: tienen que desaparecer
        Assert.Null(root["Google"]!["ClientId"]);
        Assert.Null(root["Igdb"]);
        Assert.Equal((null, null), UserKeys.Read(File_));
    }

    [Fact]
    public void Read_HalfFilledKeys_CountAsMissing()
    {
        File.WriteAllText(File_, """{ "Google": { "ClientId": "x", "ClientSecret": "" } }""");
        Assert.Null(UserKeys.Read(File_).Google);
    }

    [Fact]
    public void Read_InvalidJson_ThrowsInvalidData()
    {
        File.WriteAllText(File_, "{ esto no es json");
        Assert.Throws<InvalidDataException>(() => UserKeys.Read(File_));
    }

    [Fact]
    public void Read_MissingFile_ReturnsNothing() =>
        Assert.Equal((null, null), UserKeys.Read(Path.Combine(_dir, "no-existe.json")));

    [SkippableUnixFact]
    [System.Runtime.Versioning.UnsupportedOSPlatform("windows")]
    public void Save_WritesFileReadableOnlyByOwner()
    {
        File.WriteAllText(File_, "{}");
        File.SetUnixFileMode(File_, (UnixFileMode)0b110_100_100); // 644, como un archivo copiado a mano

        UserKeys.Save(new ApiKeys("g", "gs"), null, File_);

        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(File_));
        Assert.Empty(Directory.GetFiles(_dir, "*.tmp"));
    }

    [SkippableUnixFact]
    [System.Runtime.Versioning.UnsupportedOSPlatform("windows")]
    public void EnsureDirectory_FixesPermissionsOfExistingFolderAndFiles()
    {
        var tokens = Path.Combine(_dir, "google-token");
        Directory.CreateDirectory(tokens);
        File.SetUnixFileMode(tokens, (UnixFileMode)0b111_101_101); // 755
        var token = Path.Combine(tokens, "token.json");
        File.WriteAllText(token, "{}");
        File.SetUnixFileMode(token, (UnixFileMode)0b110_100_100); // 644

        Private.EnsureDirectory(tokens);

        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute,
            File.GetUnixFileMode(tokens));
        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(token));
    }
}

/// <summary>Prueba que solo tiene sentido con permisos de Unix (Linux, macOS).</summary>
public sealed class SkippableUnixFactAttribute : FactAttribute
{
    public SkippableUnixFactAttribute()
    {
        if (OperatingSystem.IsWindows()) Skip = "Solo en Linux/macOS";
    }
}

public sealed class BundledKeysTests
{
    private static string? RepoSettings()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "appsettings.example.json")))
                return Path.Combine(dir.FullName, "appsettings.json");
        return null;
    }

    [Fact]
    public void BundledKeys_MatchTheRepoSettingsFile()
    {
        var file = RepoSettings();
        var expected = file != null && File.Exists(file)
            ? Configuration.UserKeys.Read(file)
            : (null, null);

        Assert.Equal(expected.Item1 != null || expected.Item2 != null, Configuration.BundledKeys.Present);
        Assert.Equal(expected.Item1, Configuration.BundledKeys.Google);
        Assert.Equal(expected.Item2, Configuration.BundledKeys.Igdb);
    }

    [Fact]
    public void BundledSettings_AreNotCopiedNextToTheProgram() =>
        Assert.False(File.Exists(Path.Combine(AppContext.BaseDirectory, "appsettings.json")));
}
