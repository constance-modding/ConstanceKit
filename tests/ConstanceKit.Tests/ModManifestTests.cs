using System;
using ConstanceKit.Manifests;
using Xunit;

namespace ConstanceKit.Tests;

public class ModManifestTests
{
    private const string ValidManifest = """
    {
      "id": "constance-modding.example",
      "name": "Example",
      "author": "someone",
      "version": "1.2.3",
      "description": "An example mod.",
      "gameVersion": ">=1.0.0 <2.0.0",
      "dependencies": {
        "constance-modding.constancekit": "^0.1.0"
      },
      "conflicts": ["other.mod"],
      "repo": "https://github.com/example/mod"
    }
    """;

    [Fact]
    public void Read_ParsesAllFields()
    {
        ModManifest manifest = ModManifest.Read(ValidManifest);
        Assert.Equal("constance-modding.example", manifest.Id);
        Assert.Equal("Example", manifest.Name);
        Assert.Equal("someone", manifest.Author);
        Assert.Equal(SemVersion.Parse("1.2.3"), manifest.Version);
        Assert.Equal("An example mod.", manifest.Description);
        Assert.NotNull(manifest.GameVersion);
        Assert.True(manifest.HasGameVersionConstraint);
        Assert.True(manifest.Dependencies.ContainsKey("constance-modding.constancekit"));
        Assert.Equal(new[] { "other.mod" }, manifest.Conflicts);
        Assert.Equal("https://github.com/example/mod", manifest.Repo);
    }

    [Fact]
    public void Read_MinimalManifest()
    {
        ModManifest manifest = ModManifest.Read("""{"id": "a.b", "name": "A", "author": "me", "version": "0.1.0"}""");
        Assert.Equal("a.b", manifest.Id);
        Assert.Null(manifest.Description);
        Assert.Null(manifest.GameVersion);
        Assert.False(manifest.HasGameVersionConstraint);
        Assert.Empty(manifest.Dependencies);
        Assert.Empty(manifest.Conflicts);
        Assert.Null(manifest.Repo);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("""{"name": "n", "author": "a", "version": "1.0.0"}""")]
    [InlineData("""{"id": "", "name": "n", "author": "a", "version": "1.0.0"}""")]
    [InlineData("""{"id": "bad id!", "name": "n", "author": "a", "version": "1.0.0"}""")]
    [InlineData("""{"id": "a", "name": "n", "author": "a", "version": "not-a-version"}""")]
    [InlineData("""{"id": "a", "name": "n", "author": "a", "version": "1.0"}""")]
    [InlineData("""{"id": "a", "name": "n", "author": "a", "version": "1.0.0", "gameVersion": "~~bad"}""")]
    [InlineData("""{"id": "a", "name": "n", "author": "a", "version": "1.0.0", "dependencies": {"x": 5}}""")]
    public void TryRead_RejectsInvalidManifests(string json)
    {
        Assert.False(ModManifest.TryRead(json, out _, out string? error));
        Assert.False(string.IsNullOrEmpty(error));
    }

    [Fact]
    public void Read_ThrowsOnInvalidManifest()
    {
        Assert.Throws<FormatException>(() => ModManifest.Read("{}"));
    }

    [Theory]
    [InlineData(">=1.0.0", "1.0.0", true)]
    [InlineData(">=1.0.0", "1.5.0", true)]
    [InlineData(">=1.0.0", "0.9.0", false)]
    [InlineData("^1.0.0", "1.2.0", true)]
    [InlineData("^1.0.0", "2.0.0", false)]
    public void IsGameVersionCompatible_RangeChecks(string gameVersion, string gameVersionText, bool expected)
    {
        string json = $$"""{"id": "a", "name": "n", "author": "a", "version": "1.0.0", "gameVersion": "{{gameVersion}}"}""";
        ModManifest manifest = ModManifest.Read(json);
        Assert.Equal(expected, manifest.IsGameVersionCompatible(gameVersionText));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-semver")]
    public void IsGameVersionCompatible_UnparseableGameVersion_IsCompatible(string? gameVersionText)
    {
        ModManifest manifest = ModManifest.Read("""{"id": "a", "name": "n", "author": "a", "version": "1.0.0", "gameVersion": ">=1.0.0"}""");
        Assert.True(manifest.IsGameVersionCompatible(gameVersionText));
    }

    [Fact]
    public void IsGameVersionCompatible_NoConstraint_IsCompatible()
    {
        ModManifest manifest = ModManifest.Read("""{"id": "a", "name": "n", "author": "a", "version": "1.0.0"}""");
        Assert.True(manifest.IsGameVersionCompatible("99.0.0"));
    }
}
