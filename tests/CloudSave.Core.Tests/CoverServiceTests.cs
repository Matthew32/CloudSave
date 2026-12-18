using CloudSave.Core.Services;

namespace CloudSave.Core.Tests;

public sealed class CoverServiceTests
{
    [Fact]
    public void PickCover_PrefersExactName_OverEarlierResults() =>
        Assert.Equal("main", CoverService.PickCover("Elden Ring", new (string?, string?)[]
        {
            ("Elden Ring Nightreign", "nightreign"),
            ("Elden Ring: Shadow of the Erdtree", "dlc"),
            ("Elden Ring", "main"),
        }));

    [Theory]
    [InlineData("dark souls ii")]
    [InlineData("Dark Souls II")]
    [InlineData("DARK SOULS: II")]
    public void PickCover_IgnoresCaseAndPunctuation(string name) =>
        Assert.Equal("ds2", CoverService.PickCover(name, new (string?, string?)[]
        {
            ("Dark Souls II: Scholar of the First Sin", "sotfs"),
            ("Dark Souls II", "ds2"),
        }));

    [Fact]
    public void PickCover_IgnoresAccents() =>
        Assert.Equal("p", CoverService.PickCover("Pokemon Rojo", new (string?, string?)[] { ("Pokémon Rojo", "p") }));

    [Fact]
    public void PickCover_NoExactMatch_FallsBackToFirstWithCover() =>
        Assert.Equal("b", CoverService.PickCover("Hollow", new (string?, string?)[]
        {
            ("Hollow Knight", null),
            ("Hollow Knight: Silksong", "b"),
        }));

    [Fact]
    public void PickCover_ExactMatchWithoutCover_IsSkipped() =>
        Assert.Equal("other", CoverService.PickCover("Elden Ring", new (string?, string?)[]
        {
            ("Elden Ring Nightreign", "other"),
            ("Elden Ring", null),
        }));

    [Fact]
    public void PickCover_Nothing_ReturnsNull() =>
        Assert.Null(CoverService.PickCover("x", Array.Empty<(string?, string?)>()));
}
