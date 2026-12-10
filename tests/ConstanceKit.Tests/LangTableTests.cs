using System;
using System.IO;
using System.Linq;
using Xunit;

namespace ConstanceKit.Tests;

public class LangTableTests : IDisposable
{
    private readonly string _tempFolder = Path.Combine(Path.GetTempPath(), "constancekit-tests-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_tempFolder))
        {
            Directory.Delete(_tempFolder, recursive: true);
        }
    }

    [Fact]
    public void Add_ThenGet_ResolvesPerLanguage()
    {
        var table = new LangTable("test.mod");
        table.Add("hello", "Bonjour", "Hello");

        Assert.Equal("Bonjour", table.Get("hello", "fr"));
        Assert.Equal("Hello", table.Get("hello", "en"));
    }

    [Fact]
    public void Get_FallsBackToEnglish()
    {
        var table = new LangTable("test.mod");
        table.Set("only-en", "English value", "en");

        Assert.Equal("English value", table.Get("only-en", "fr"));
        Assert.Equal("English value", table.Get("only-en", "de"));
    }

    [Fact]
    public void Get_FallsBackToKey()
    {
        var table = new LangTable("test.mod");
        Assert.Equal("missing.key", table.Get("missing.key", "fr"));
    }

    [Theory]
    [InlineData("fr-FR", "fr")]
    [InlineData("FR", "fr")]
    [InlineData("French", "fr")]
    [InlineData("fra", "fr")]
    [InlineData("en-US", "en")]
    [InlineData("English", "en")]
    [InlineData("de", "de")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void NormalizeLanguageCode(string? code, string expected)
    {
        Assert.Equal(expected, LangTable.NormalizeLanguageCode(code));
    }

    [Fact]
    public void TryLoadFolder_LoadsJsonFiles()
    {
        Directory.CreateDirectory(Path.Combine(_tempFolder, "lang"));
        File.WriteAllText(Path.Combine(_tempFolder, "lang", "fr.json"), """{"greeting": "Salut"}""");
        File.WriteAllText(Path.Combine(_tempFolder, "lang", "en.json"), """{"greeting": "Hi"}""");

        var table = new LangTable("test.mod");
        int loaded = table.TryLoadFolder(_tempFolder);

        Assert.Equal(2, loaded);
        Assert.Equal("Salut", table.Get("greeting", "fr"));
        Assert.Equal("Hi", table.Get("greeting", "en"));
    }

    [Fact]
    public void TryLoadFolder_IgnoresMalformedFiles()
    {
        Directory.CreateDirectory(Path.Combine(_tempFolder, "lang"));
        File.WriteAllText(Path.Combine(_tempFolder, "lang", "fr.json"), "{ not json");
        File.WriteAllText(Path.Combine(_tempFolder, "lang", "en.json"), """{"ok": "yes"}""");

        var table = new LangTable("test.mod");
        int loaded = table.TryLoadFolder(_tempFolder);

        Assert.Equal(1, loaded);
        Assert.Equal("yes", table.Get("ok", "en"));
    }

    [Fact]
    public void TryLoadFolder_MissingFolder_ReturnsZero()
    {
        var table = new LangTable("test.mod");
        Assert.Equal(0, table.TryLoadFolder(Path.Combine(_tempFolder, "does-not-exist")));
    }

    [Fact]
    public void Keys_And_HasLanguage()
    {
        var table = new LangTable("test.mod");
        table.Add("a", "A-fr", "A-en");
        table.Set("b", "B-fr", "fr");

        Assert.Equal(new[] { "a", "b" }, table.Keys.OrderBy(k => k, StringComparer.Ordinal));
        Assert.True(table.HasLanguage("fr"));
        Assert.True(table.HasLanguage("en"));
        Assert.False(table.HasLanguage("de"));
    }
}
