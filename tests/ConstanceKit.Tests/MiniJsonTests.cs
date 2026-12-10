using ConstanceKit.Manifests;
using Xunit;

namespace ConstanceKit.Tests;

public class MiniJsonTests
{
    [Fact]
    public void Parse_ObjectScalars()
    {
        MiniJsonValue root = MiniJsonValue.Parse("""{"s": "text", "n": 42, "b": true, "nul": null}""");
        Assert.Equal(MiniJsonKind.Object, root.Kind);
        Assert.Equal("text", root.GetString("s"));
        Assert.Equal(42d, root.GetNumber("n"));
        Assert.True(root.GetBool("b"));
        Assert.True(root["nul"]!.IsNull);
        Assert.Equal(4, root.Count);
        Assert.Equal(new[] { "s", "n", "b", "nul" }, root.FieldNames);
    }

    [Fact]
    public void Parse_NestedAndArrays()
    {
        MiniJsonValue root = MiniJsonValue.Parse("""{"list": [1, "two", {"three": 3}], "obj": {"a": "b"}}""");
        MiniJsonValue list = root["list"]!;
        Assert.Equal(MiniJsonKind.Array, list.Kind);
        Assert.Equal(3, list.Count);
        Assert.Equal(1d, list[0]!.AsNumber());
        Assert.Equal("two", list[1]!.AsString());
        Assert.Equal("b", root["obj"]!["a"]!.AsString());
    }

    [Fact]
    public void Parse_EscapesAndUnicode()
    {
        MiniJsonValue root = MiniJsonValue.Parse("""{"s": "a\"b\\c\ndé"}""");
        Assert.Equal("a\"b\\c\ndé", root.GetString("s"));
    }

    [Fact]
    public void TryGetString_MissingOrWrongKind()
    {
        MiniJsonValue root = MiniJsonValue.Parse("""{"n": 1}""");
        Assert.False(root.TryGetString("n", out _));
        Assert.False(root.TryGetString("missing", out _));
        Assert.Null(root.GetString("missing"));
    }

    [Fact]
    public void Parse_InvalidJson_Throws()
    {
        Assert.Throws<MiniJsonException>(() => MiniJsonValue.Parse("{oops}"));
        Assert.Throws<MiniJsonException>(() => MiniJsonValue.Parse("[1,"));
    }
}
