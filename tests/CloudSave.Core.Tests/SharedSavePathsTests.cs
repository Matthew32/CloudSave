using CloudSave.Core.Sync;
using Xunit;

namespace CloudSave.Core.Tests;

public sealed class SharedSavePathsTests
{
    [Theory]
    [InlineData("/home/ana/.config/Juego", "/home/ana", false, "~/.config/Juego")]
    [InlineData("/home/ana", "/home/ana", false, "~")]
    [InlineData("/home/ana2/.config/Juego", "/home/ana", false, "/home/ana2/.config/Juego")]
    [InlineData("~/.config/Juego", "/home/ana", false, "~/.config/Juego")]
    [InlineData("/mnt/juegos/saves", "/home/ana", false, "/mnt/juegos/saves")]
    [InlineData(@"C:\Users\Ana\AppData\Roaming\Juego", @"C:\Users\Ana", true, @"%USERPROFILE%\AppData\Roaming\Juego")]
    [InlineData(@"c:\users\ana\Saved Games\Juego", @"C:\Users\Ana", true, @"%USERPROFILE%\Saved Games\Juego")]
    [InlineData(@"D:\Juegos\Saves", @"C:\Users\Ana", true, @"D:\Juegos\Saves")]
    public void ToPortable(string path, string home, bool windows, string expected) =>
        Assert.Equal(expected, SharedSavePaths.ToPortable(path, home, windows));

    [Fact]
    public void WriteAndRead_KeepsEachSystemsPath()
    {
        var d = SharedSavePaths.Write(null, "~/.config/Juego", "linux");
        d = SharedSavePaths.Write(d, @"%APPDATA%\Juego", "windows");
        d = SharedSavePaths.Write(d, "~/.local/share/Juego", "linux");

        Assert.Equal("~/.local/share/Juego", SharedSavePaths.Read(d, "linux"));
        Assert.Equal(@"%APPDATA%\Juego", SharedSavePaths.Read(d, "windows"));
        Assert.Null(SharedSavePaths.Read(d, "macos"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Partidas de mi hermano")]
    [InlineData("{ esto no es json")]
    [InlineData("[1,2]")]
    public void Read_IgnoresDescriptionsThatAreNotOurs(string? description)
    {
        Assert.Null(SharedSavePaths.Read(description, "linux"));
        Assert.Equal("~/x", SharedSavePaths.Read(SharedSavePaths.Write(description, "~/x", "linux"), "linux"));
    }
}
