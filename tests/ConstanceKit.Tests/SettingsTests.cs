using System;
using System.Collections.Generic;
using Xunit;

namespace ConstanceKit.Tests;

public class SettingsTests
{
    [Fact]
    public void BuildSaveKey_NamespacesByModId()
    {
        Assert.Equal("gameSettings.mods.test.mod.Power", SettingsKeys.BuildSaveKey("test.mod", "Power"));
    }

    [Fact]
    public void BuildLocalizationKey_NamespacesByKey()
    {
        Assert.Equal("test.mod.category.general", SettingsKeys.BuildLocalizationKey("test.mod", "category.general"));
    }

    [Fact]
    public void ParseEntries_SupportedTypes_ProduceEntries()
    {
        List<ModSettingEntry> entries = SettingParser.ParseEntries(typeof(SampleSettings), Container);
        Assert.Equal(4, entries.Count);

        ModSettingEntry flag = entries[0];
        Assert.Equal("test.mod", flag.ModId);
        Assert.Equal("UI", flag.Table);
        Assert.Equal("GreetOnHit", flag.PropertyName);
        Assert.Equal("category.general", flag.CategoryKey);
        Assert.Equal("setting.greeting", flag.LabelKey);
        Assert.Equal(ModSettingKind.Bool, flag.Kind);

        Assert.Equal(ModSettingKind.NullableBool, entries[1].Kind);
        Assert.Equal(ModSettingKind.Slider, entries[2].Kind);
        Assert.Equal(ModSettingKind.Enum, entries[3].Kind);
    }

    [Fact]
    public void ParseEntries_UnsupportedTypes_AreReportedAndSkipped()
    {
        var issues = new List<string>();
        List<ModSettingEntry> entries = SettingParser.ParseEntries(typeof(BadSettings), Container, issues);

        Assert.Empty(entries);
        Assert.Equal(2, issues.Count);
    }

    [Fact]
    public void ParseEntries_InvalidSlider_AreReported()
    {
        var issues = new List<string>();
        List<ModSettingEntry> entries = SettingParser.ParseEntries(typeof(BadSliderSettings), Container, issues);

        Assert.Empty(entries);
        Assert.Contains(issues, issue => issue.Contains("step must be positive", StringComparison.Ordinal));
    }

    [Fact]
    public void ParseEntries_SliderOnBool_IsReported()
    {
        var issues = new List<string>();
        List<ModSettingEntry> entries = SettingParser.ParseEntries(typeof(SliderOnBoolSettings), Container, issues);

        Assert.Empty(entries);
        Assert.Single(issues);
    }

    [Fact]
    public void BuildOptions_Bool_UsesGameOnOffKeys()
    {
        ModSettingEntry entry = Entry(ModSettingKind.Bool);
        IReadOnlyList<SettingOptionSpec> options = SettingValues.BuildOptions(entry, "default-key");

        Assert.Equal(2, options.Count);
        Assert.Equal("GameSetting/Options/On", options[0].Value);
        Assert.True(options[0].IsLocalizationKey);
        Assert.Equal("GameSetting/Options/Off", options[1].Value);
    }

    [Fact]
    public void BuildOptions_NullableBool_InsertsDefault()
    {
        ModSettingEntry entry = Entry(ModSettingKind.NullableBool);
        IReadOnlyList<SettingOptionSpec> options = SettingValues.BuildOptions(entry, "default-key");

        Assert.Equal(3, options.Count);
        Assert.Equal("default-key", options[1].Value);
        Assert.Equal(3, SettingValues.OptionCount(entry));
    }

    [Fact]
    public void BuildOptions_Slider_GeneratesSteppedRawValues()
    {
        ModSettingEntry entry = Entry(ModSettingKind.Slider);
        entry.Min = 0;
        entry.Max = 1;
        entry.Step = 0.25;
        entry.IsInteger = false;

        IReadOnlyList<SettingOptionSpec> options = SettingValues.BuildOptions(entry, "default-key");

        Assert.Equal(5, options.Count);
        Assert.Equal("0.00", options[0].Value);
        Assert.False(options[0].IsLocalizationKey);
        Assert.Equal("0.25", options[1].Value);
        Assert.Equal("0.50", options[2].Value);
        Assert.Equal("1.00", options[4].Value);
    }

    [Fact]
    public void BuildOptions_SliderWithDefault_PrependsDefaultOption()
    {
        ModSettingEntry entry = Entry(ModSettingKind.Slider);
        entry.Min = 0;
        entry.Max = 0.5;
        entry.Step = 0.5;
        entry.AllowDefault = true;

        IReadOnlyList<SettingOptionSpec> options = SettingValues.BuildOptions(entry, "default-key");

        Assert.Equal(3, options.Count);
        Assert.Equal("default-key", options[0].Value);
        Assert.True(options[0].IsLocalizationKey);
        Assert.Equal("0.0", options[1].Value);
        Assert.Equal("0.5", options[2].Value);
    }

    [Fact]
    public void BuildOptions_Enum_UsesMemberNamesAndLabelKeys()
    {
        ModSettingEntry entry = Entry(ModSettingKind.Enum);
        entry.EnumType = typeof(SampleDifficulty);
        entry.EnumNames = new[] { "Easy", "Normal" };
        entry.EnumLabelKeys = new string?[] { null, "setting.hard" };

        IReadOnlyList<SettingOptionSpec> options = SettingValues.BuildOptions(entry, "default-key");

        Assert.Equal(2, options.Count);
        Assert.Equal("Easy", options[0].Value);
        Assert.False(options[0].IsLocalizationKey);
        Assert.Equal("test.mod.setting.hard", options[1].Value);
        Assert.True(options[1].IsLocalizationKey);
    }

    [Fact]
    public void ValueForIndex_MapsBoolAndNullableBool()
    {
        ModSettingEntry boolEntry = Entry(ModSettingKind.Bool);
        Assert.Equal(true, SettingValues.ValueForIndex(boolEntry, 0));
        Assert.Equal(false, SettingValues.ValueForIndex(boolEntry, 1));

        ModSettingEntry nullableEntry = Entry(ModSettingKind.NullableBool);
        Assert.Equal(true, SettingValues.ValueForIndex(nullableEntry, 0));
        Assert.Null(SettingValues.ValueForIndex(nullableEntry, 1));
        Assert.Equal(false, SettingValues.ValueForIndex(nullableEntry, 2));
    }

    [Fact]
    public void ValueForIndex_MapsSliderAndEnum()
    {
        ModSettingEntry slider = Entry(ModSettingKind.Slider);
        slider.Min = 10;
        slider.Max = 20;
        slider.Step = 5;
        slider.IsInteger = true;
        Assert.Equal(10, SettingValues.ValueForIndex(slider, 0));
        Assert.Equal(15, SettingValues.ValueForIndex(slider, 1));
        Assert.Equal(20, SettingValues.ValueForIndex(slider, 2));

        ModSettingEntry sliderWithDefault = Entry(ModSettingKind.Slider);
        sliderWithDefault.Min = 0;
        sliderWithDefault.Max = 1;
        sliderWithDefault.Step = 1;
        sliderWithDefault.AllowDefault = true;
        Assert.Null(SettingValues.ValueForIndex(sliderWithDefault, 0));
        Assert.Equal(0f, SettingValues.ValueForIndex(sliderWithDefault, 1));

        ModSettingEntry enumEntry = Entry(ModSettingKind.Enum);
        enumEntry.EnumType = typeof(SampleDifficulty);
        Assert.Equal(SampleDifficulty.Easy, SettingValues.ValueForIndex(enumEntry, 0));
        Assert.Equal(SampleDifficulty.Normal, SettingValues.ValueForIndex(enumEntry, 1));
    }

    [Fact]
    public void FormatSliderValue_FollowsStepPrecision()
    {
        Assert.Equal("3", SettingValues.FormatSliderValue(3.0, isInteger: true, step: 1.0));
        Assert.Equal("0.50", SettingValues.FormatSliderValue(0.5, isInteger: false, step: 0.25));
        Assert.Equal("1.25", SettingValues.FormatSliderValue(1.25, isInteger: false, step: 0.25));
        Assert.Equal("0.10", SettingValues.FormatSliderValue(0.1, isInteger: false, step: 0.01));
    }

    [Fact]
    public void IndexForValue_MapsBoolAndNullableBool()
    {
        ModSettingEntry boolEntry = Entry(ModSettingKind.Bool);
        Assert.Equal(0, SettingValues.IndexForValue(boolEntry, true));
        Assert.Equal(1, SettingValues.IndexForValue(boolEntry, false));

        ModSettingEntry nullableEntry = Entry(ModSettingKind.NullableBool);
        Assert.Equal(0, SettingValues.IndexForValue(nullableEntry, true));
        Assert.Equal(1, SettingValues.IndexForValue(nullableEntry, null));
        Assert.Equal(2, SettingValues.IndexForValue(nullableEntry, false));
    }

    [Fact]
    public void IndexForValue_MapsSlider()
    {
        ModSettingEntry slider = Entry(ModSettingKind.Slider);
        slider.Min = 0f;
        slider.Max = 10f;
        slider.Step = 0.1f;
        slider.IsInteger = false;
        Assert.Equal(0, SettingValues.IndexForValue(slider, 0f));
        Assert.Equal(5, SettingValues.IndexForValue(slider, 0.5f));
        Assert.Equal(100, SettingValues.IndexForValue(slider, 10f));
        Assert.Equal(0, SettingValues.IndexForValue(slider, -5f));
        Assert.Equal(100, SettingValues.IndexForValue(slider, 999f));

        ModSettingEntry withDefault = Entry(ModSettingKind.Slider);
        withDefault.Min = 0;
        withDefault.Max = 1;
        withDefault.Step = 1;
        withDefault.AllowDefault = true;
        Assert.Equal(0, SettingValues.IndexForValue(withDefault, null));
        Assert.Equal(1, SettingValues.IndexForValue(withDefault, 0f));
    }

    [Fact]
    public void IndexForValue_MapsEnum()
    {
        ModSettingEntry enumEntry = Entry(ModSettingKind.Enum);
        enumEntry.EnumType = typeof(SampleDifficulty);
        Assert.Equal(0, SettingValues.IndexForValue(enumEntry, SampleDifficulty.Easy));
        Assert.Equal(1, SettingValues.IndexForValue(enumEntry, SampleDifficulty.Normal));
        Assert.Equal(0, SettingValues.IndexForValue(enumEntry, (SampleDifficulty)99));
    }

    [Fact]
    public void IndexForValue_RoundTripsWithValueForIndex()
    {
        ModSettingEntry slider = Entry(ModSettingKind.Slider);
        slider.Min = 0.5;
        slider.Max = 2.0;
        slider.Step = 0.25;
        slider.IsInteger = false;
        int count = SettingValues.OptionCount(slider);
        for (int i = 0; i < count; i++)
        {
            object? value = SettingValues.ValueForIndex(slider, i);
            Assert.Equal(i, SettingValues.IndexForValue(slider, value));
        }
    }

    [Fact]
    public void BuildOptions_Slider_TenthStepKeepsLastOption()
    {
        ModSettingEntry entry = Entry(ModSettingKind.Slider);
        entry.Min = 0f;
        entry.Max = 10f;
        entry.Step = 0.1f;
        entry.IsInteger = false;

        IReadOnlyList<SettingOptionSpec> options = SettingValues.BuildOptions(entry, "default-key");

        Assert.Equal(101, options.Count);
        Assert.Equal(101, SettingValues.OptionCount(entry));
        Assert.Equal("10.0", options[100].Value);
    }

    [Fact]
    public void BuildOptions_Slider_TenthStepFromTenth()
    {
        ModSettingEntry entry = Entry(ModSettingKind.Slider);
        entry.Min = 0.1;
        entry.Max = 1.0;
        entry.Step = 0.1;
        entry.IsInteger = false;

        IReadOnlyList<SettingOptionSpec> options = SettingValues.BuildOptions(entry, "default-key");

        Assert.Equal(10, options.Count);
    }

    [Fact]
    public void ParseEntries_ToggleGrid_CollectsSingleBitMembers()
    {
        List<ModSettingEntry> entries = SettingParser.ParseEntries(typeof(GridSettings), Container);

        ModSettingEntry entry = Assert.Single(entries);
        Assert.Equal(ModSettingKind.ToggleGrid, entry.Kind);
        Assert.Equal(3, entry.Columns);
        Assert.Equal(new[] { "Fire", "Ice", "Wind" }, entry.EnumNames);
        Assert.Equal(new[] { 1, 2, 8 }, entry.EnumBits);
        Assert.Equal(new string?[] { "label.fire", null, null }, entry.EnumLabelKeys);
        Assert.Equal(new string?[] { "icon.fire", "icon.ice", null }, entry.EnumIconKeys);
        Assert.Empty(SettingValues.BuildOptions(entry, "default-key"));
    }

    [Fact]
    public void ParseEntries_ToggleGridWithoutFlags_IsReported()
    {
        var issues = new List<string>();
        List<ModSettingEntry> entries = SettingParser.ParseEntries(typeof(NoFlagsGridSettings), Container, issues);

        Assert.Empty(entries);
        Assert.Contains(issues, issue => issue.Contains("[Flags]", StringComparison.Ordinal));
    }

    [Fact]
    public void ParseEntries_ToggleGridOnNonEnum_IsReported()
    {
        var issues = new List<string>();
        List<ModSettingEntry> entries = SettingParser.ParseEntries(typeof(GridOnBoolSettings), Container, issues);

        Assert.Empty(entries);
        Assert.Single(issues);
    }

    [Fact]
    public void ToggleGrid_BitmaskRoundTrips()
    {
        ModSettingEntry entry = SettingParser.ParseEntries(typeof(GridSettings), Container)[0];

        object? value = SettingValues.ValueForIndex(entry, 0b1001);
        Assert.Equal(SampleElements.Fire | SampleElements.Wind, value);
        Assert.Equal(0b1001, SettingValues.IndexForValue(entry, value));
        Assert.Equal(SampleElements.All, SettingValues.ValueForIndex(entry, 0b1011));

        Assert.True(SettingValues.IsCellOn(entry, 0b1001, 0));
        Assert.False(SettingValues.IsCellOn(entry, 0b1001, 1));
        Assert.Equal(0b1011, SettingValues.ToggleCell(entry, 0b1001, 1));
        Assert.Equal(0b1000, SettingValues.ToggleCell(entry, 0b1001, 0));
    }

    private static ModSettingsAttribute Container => new("test.mod");

    private static ModSettingEntry Entry(ModSettingKind kind) =>
        new("test.mod", "UI", "Prop", "category.general", "setting.label", kind);

    [Flags]
    private enum SampleElements
    {
        None = 0,
        [EnumValue("label.fire")]
        [EnumIcon("icon.fire")]
        Fire = 1,
        [EnumIcon("icon.ice")]
        Ice = 2,
        Wind = 8,
        All = Fire | Ice | Wind,
    }

    private enum PlainElements
    {
        A = 1,
        B = 2,
    }

    [ModSettings("test.mod")]
    private static class GridSettings
    {
        [Setting("category.general", "setting.elements")]
        [ToggleGrid(Columns = 3)]
        public static SampleElements Elements { get; set; } = SampleElements.All;
    }

    [ModSettings("test.mod")]
    private static class NoFlagsGridSettings
    {
        [Setting("category.general", "setting.elements")]
        [ToggleGrid]
        public static PlainElements Elements { get; set; }
    }

    [ModSettings("test.mod")]
    private static class GridOnBoolSettings
    {
        [Setting("category.general", "setting.elements")]
        [ToggleGrid]
        public static bool Elements { get; set; }
    }

    private enum SampleDifficulty
    {
        Easy,
        Normal,
    }

    [ModSettings("test.mod")]
    private static class SampleSettings
    {
        [Setting("category.general", "setting.greeting")]
        public static bool GreetOnHit { get; set; }

        [Setting("category.general", "setting.greeting")]
        public static bool? MaybeGreet { get; set; }

        [Setting("category.power", "setting.power")]
        [Slider(0, 1, 0.25)]
        public static float Power { get; set; }

        [Setting("category.power", "setting.difficulty")]
        public static SampleDifficulty Difficulty { get; set; }
    }

    [ModSettings("test.mod")]
    private static class BadSettings
    {
        [Setting("category.general", "setting.name")]
        public static string Name { get; set; } = string.Empty;

        [Setting("category.general", "setting.count")]
        public static int Count { get; set; }
    }

    [ModSettings("test.mod")]
    private static class BadSliderSettings
    {
        [Setting("category.general", "setting.broken")]
        [Slider(0, 10, 0)]
        public static float Broken { get; set; }
    }

    [ModSettings("test.mod")]
    private static class SliderOnBoolSettings
    {
        [Setting("category.general", "setting.wrong")]
        [Slider(0, 1, 0.5)]
        public static bool Wrong { get; set; }
    }
}