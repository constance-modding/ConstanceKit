using System;
using ConstanceKit.Manifests;
using Xunit;

namespace ConstanceKit.Tests;

public class SemVersionRangeTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("*")]
    public void EmptyAndWildcard_MatchEverything(string? text)
    {
        SemVersionRange range = SemVersionRange.Parse(text ?? "*");
        Assert.True(range.Matches(SemVersion.Parse("0.0.1")));
        Assert.True(range.Matches(SemVersion.Parse("99.0.0")));
    }

    [Fact]
    public void Null_IsAny()
    {
        Assert.True(SemVersionRange.TryParse(null, out SemVersionRange range));
        Assert.True(range.IsAny);
    }

    [Theory]
    [InlineData("^1.2.3", "1.2.3", true)]
    [InlineData("^1.2.3", "1.9.9", true)]
    [InlineData("^1.2.3", "2.0.0", false)]
    [InlineData("^1.2.3", "1.2.2", false)]
    [InlineData("^0.2.3", "0.2.9", true)]
    [InlineData("^0.2.3", "0.3.0", false)]
    [InlineData("^0.0.3", "0.0.3", true)]
    [InlineData("^0.0.3", "0.0.4", false)]
    public void Caret_Ranges(string rangeText, string versionText, bool expected)
    {
        Assert.Equal(expected, SemVersionRange.Parse(rangeText).Matches(SemVersion.Parse(versionText)));
    }

    [Theory]
    [InlineData("~1.2.3", "1.2.9", true)]
    [InlineData("~1.2.3", "1.3.0", false)]
    [InlineData("~1.2", "1.2.9", true)]
    [InlineData("~1.2", "1.3.0", false)]
    public void Tilde_Ranges(string rangeText, string versionText, bool expected)
    {
        Assert.Equal(expected, SemVersionRange.Parse(rangeText).Matches(SemVersion.Parse(versionText)));
    }

    [Theory]
    [InlineData("1.2.3", "1.2.3", true)]
    [InlineData("1.2.3", "1.2.4", false)]
    [InlineData("=1.2.3", "1.2.3", true)]
    public void Exact_Matches(string rangeText, string versionText, bool expected)
    {
        Assert.Equal(expected, SemVersionRange.Parse(rangeText).Matches(SemVersion.Parse(versionText)));
    }

    [Theory]
    [InlineData("1", "1.0.0", true)]
    [InlineData("1", "1.9.9", true)]
    [InlineData("1", "2.0.0", false)]
    [InlineData("1.2", "1.2.0", true)]
    [InlineData("1.2", "1.2.9", true)]
    [InlineData("1.2", "1.3.0", false)]
    [InlineData("1.x", "1.9.9", true)]
    [InlineData("1.x", "2.0.0", false)]
    public void XRanges_Match(string rangeText, string versionText, bool expected)
    {
        Assert.Equal(expected, SemVersionRange.Parse(rangeText).Matches(SemVersion.Parse(versionText)));
    }

    [Theory]
    [InlineData(">=1.0.0 <2.0.0", "1.5.0", true)]
    [InlineData(">=1.0.0 <2.0.0", "2.0.0", false)]
    [InlineData(">=1.0.0 <2.0.0", "0.9.0", false)]
    [InlineData(">1.0.0 <=1.5.0", "1.5.0", true)]
    [InlineData(">1.0.0 <=1.5.0", "1.5.1", false)]
    public void AndComparators_Match(string rangeText, string versionText, bool expected)
    {
        Assert.Equal(expected, SemVersionRange.Parse(rangeText).Matches(SemVersion.Parse(versionText)));
    }

    [Theory]
    [InlineData("^1.0.0 || ^2.0.0", "1.2.0", true)]
    [InlineData("^1.0.0 || ^2.0.0", "2.2.0", true)]
    [InlineData("^1.0.0 || ^2.0.0", "3.0.0", false)]
    public void OrClauses_Match(string rangeText, string versionText, bool expected)
    {
        Assert.Equal(expected, SemVersionRange.Parse(rangeText).Matches(SemVersion.Parse(versionText)));
    }

    [Theory]
    [InlineData("abc")]
    [InlineData(">=x.y.z")]
    [InlineData("^")]
    [InlineData(">= 1.0.0")]
    [InlineData("1.2.3.4")]
    public void Invalid_Ranges_Fail(string text)
    {
        Assert.False(SemVersionRange.TryParse(text, out _));
        Assert.Throws<FormatException>(() => SemVersionRange.Parse(text));
    }

    [Fact]
    public void PreRelease_Versions_FollowNpmRules()
    {
        // npm excludes pre-releases unless the comparator itself carries one.
        SemVersionRange range = SemVersionRange.Parse("^1.0.0");
        Assert.True(range.Matches(SemVersion.Parse("1.0.0")));
        Assert.False(range.Matches(SemVersion.Parse("1.0.0-rc.1")));
    }
}
