using ConstanceKit.Manifests;
using Xunit;

namespace ConstanceKit.Tests;

public class SemVersionTests
{
    [Theory]
    [InlineData("0.1.0", 0, 1, 0)]
    [InlineData("1.2.3", 1, 2, 3)]
    [InlineData("10.20.30", 10, 20, 30)]
    [InlineData("v1.2.3", 1, 2, 3)]
    public void Parse_AcceptsValidVersions(string text, int major, int minor, int patch)
    {
        Assert.True(SemVersion.TryParse(text, out SemVersion version));
        Assert.Equal(major, version.Major);
        Assert.Equal(minor, version.Minor);
        Assert.Equal(patch, version.Patch);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("1")]
    [InlineData("1.x")]
    [InlineData("1.2.3.4")]
    [InlineData("-1.0.0")]
    [InlineData("1.0.0-")]
    [InlineData("1.0.0+")]
    public void Parse_RejectsInvalidVersions(string text)
    {
        Assert.False(SemVersion.TryParse(text, out _));
    }

    [Fact]
    public void Parse_KeepsPreReleaseAndBuildMetadata()
    {
        Assert.True(SemVersion.TryParse("1.0.0-beta.2+exp.sha.5114f85", out SemVersion version));
        Assert.Equal("beta.2", version.PreRelease);
        Assert.Equal("exp.sha.5114f85", version.BuildMetadata);
        Assert.Equal("1.0.0-beta.2+exp.sha.5114f85", version.ToString());
    }

    [Fact]
    public void Compare_FollowsSemVerRules()
    {
        Assert.True(SemVersion.Parse("1.0.0-alpha") < SemVersion.Parse("1.0.0"));
        Assert.True(SemVersion.Parse("1.0.0-alpha") < SemVersion.Parse("1.0.0-alpha.1"));
        Assert.True(SemVersion.Parse("1.0.0-alpha.1") < SemVersion.Parse("1.0.0-beta"));
        Assert.True(SemVersion.Parse("2.0.0") > SemVersion.Parse("1.9.9"));
        Assert.Equal(SemVersion.Parse("1.0.0+b1"), SemVersion.Parse("1.0.0+b2"));
    }

    [Theory]
    [InlineData("1.1.3.11845", 1, 1, 3, "11845")]
    [InlineData("v1.2.3", 1, 2, 3, null)]
    [InlineData("1.2", 1, 2, 0, null)]
    [InlineData("2.0.0.5", 2, 0, 0, "5")]
    public void TryParseGameVersion_Normalizes(string text, int major, int minor, int patch, string? build)
    {
        Assert.True(SemVersion.TryParseGameVersion(text, out SemVersion version));
        Assert.Equal(major, version.Major);
        Assert.Equal(minor, version.Minor);
        Assert.Equal(patch, version.Patch);
        Assert.Equal(build, version.BuildMetadata);
    }

    [Fact]
    public void TryParseGameVersion_GameVersionSatisfiesRanges()
    {
        Assert.True(SemVersion.TryParseGameVersion("1.1.3.11845", out SemVersion game));
        Assert.True(SemVersionRange.Parse(">=1.0.0").Matches(game));
        Assert.True(SemVersionRange.Parse("^1.1.0").Matches(game));
        Assert.False(SemVersionRange.Parse(">=1.2.0").Matches(game));
        Assert.False(SemVersionRange.Parse("<1.1.3").Matches(game));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("1.2.3.4.5")]
    public void TryParseGameVersion_RejectsInvalid(string text)
    {
        Assert.False(SemVersion.TryParseGameVersion(text, out _));
    }
}
