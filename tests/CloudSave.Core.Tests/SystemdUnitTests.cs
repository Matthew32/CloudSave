using CloudSave.Worker;

namespace CloudSave.Core.Tests;

public sealed class SystemdUnitTests
{
    [Fact]
    public void Build_QuotesPathsWithSpacesQuotesAndPercent()
    {
        var unit = SystemdUnit.Build("/home/ana/Mis Apps/CloudSave 100%.AppImage", new[] { "--worker" }, null);

        Assert.Contains("ExecStart=\"/home/ana/Mis Apps/CloudSave 100%%.AppImage\" \"--worker\"", unit);
        Assert.Contains("Type=notify", unit);
        Assert.Contains("WantedBy=default.target", unit);
        Assert.DoesNotContain("DOTNET_ROOT", unit);
    }

    [Fact]
    public void Build_FrameworkDependent_SetsDotnetRoot() =>
        Assert.Contains("Environment=\"DOTNET_ROOT=/home/ana/.dotnet\"",
            SystemdUnit.Build("/opt/CloudSave", new[] { "--worker" }, "/home/ana/.dotnet"));

    [Fact]
    public void Build_EscapesBackslashesAndQuotes() =>
        Assert.Contains("ExecStart=\"/tmp/a\\\"b\\\\c\"",
            SystemdUnit.Build("/tmp/a\"b\\c", Array.Empty<string>(), null));
}

public sealed class DesktopEntryTests
{
    [Fact]
    public void ExecValue_EscapesShellAndDesktopSpecialCharacters() =>
        Assert.Equal(
            "\"/home/a/$(rm -rf ~)`x`/C:\\\\\\\\d 100%%.AppImage\" \"--worker\"".Replace("$", "\\\\$").Replace("`", "\\\\`"),
            DesktopEntry.ExecValue("/home/a/$(rm -rf ~)`x`/C:\\d 100%.AppImage", new[] { "--worker" }));
}
