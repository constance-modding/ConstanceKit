using System;

namespace ConstanceKit;

/// <summary>The value shape of a mod setting, inferred from its property type and attributes.</summary>
internal enum ModSettingKind
{
    /// <summary>A bool property: On / Off options.</summary>
    Bool,

    /// <summary>A nullable bool property: On / default / Off options.</summary>
    NullableBool,

    /// <summary>A float, int or float? property with <see cref="SliderAttribute"/>: stepped options.</summary>
    Slider,

    /// <summary>An enum property: one option per enum member.</summary>
    Enum,

    /// <summary>A [Flags] enum property with <see cref="ToggleGridAttribute"/>: one toggle per flag.</summary>
    ToggleGrid,
}

/// <summary>
/// Pure metadata of one mod setting, parsed from attributes. Unity-free so it can be unit-tested;
/// the Unity-bound layer turns entries into game settings.
/// </summary>
internal sealed class ModSettingEntry
{
    internal ModSettingEntry(
        string modId,
        string table,
        string propertyName,
        string categoryKey,
        string labelKey,
        ModSettingKind kind)
    {
        ModId = modId;
        Table = table;
        PropertyName = propertyName;
        CategoryKey = categoryKey;
        LabelKey = labelKey;
        Kind = kind;
    }

    /// <summary>The mod id the setting belongs to.</summary>
    public string ModId { get; }

    /// <summary>The string table the label and category keys live in.</summary>
    public string Table { get; }

    /// <summary>The static property name; also the suffix of the save key.</summary>
    public string PropertyName { get; }

    /// <summary>Localization key of the category header the setting is grouped under.</summary>
    public string CategoryKey { get; }

    /// <summary>Localization key of the setting label.</summary>
    public string LabelKey { get; }

    /// <summary>The value shape of the setting.</summary>
    public ModSettingKind Kind { get; }

    /// <summary>Slider: lowest option value (inclusive).</summary>
    public double Min { get; internal set; }

    /// <summary>Slider: highest option value (inclusive).</summary>
    public double Max { get; internal set; }

    /// <summary>Slider: distance between two consecutive options.</summary>
    public double Step { get; internal set; }

    /// <summary>Slider: whether a "default" option is prepended.</summary>
    public bool AllowDefault { get; internal set; }

    /// <summary>Slider: true when the property is an int (integer options and values).</summary>
    public bool IsInteger { get; internal set; }

    /// <summary>Enum: the enum type.</summary>
    public Type? EnumType { get; internal set; }

    /// <summary>Enum: member names, in declaration order.</summary>
    public string[] EnumNames { get; internal set; } = Array.Empty<string>();

    /// <summary>
    /// Enum: per-member optional label key (from <see cref="EnumValueAttribute"/>), aligned with
    /// <see cref="EnumNames"/>; null when the member has no label attribute.
    /// </summary>
    public string?[] EnumLabelKeys { get; internal set; } = Array.Empty<string?>();

    /// <summary>ToggleGrid: number of cells per row.</summary>
    public int Columns { get; internal set; } = 2;

    /// <summary>ToggleGrid: per-cell icon key (from <see cref="EnumIconAttribute"/>), aligned with <see cref="EnumNames"/>.</summary>
    public string?[] EnumIconKeys { get; internal set; } = Array.Empty<string?>();

    /// <summary>ToggleGrid: per-cell single-bit mask, aligned with <see cref="EnumNames"/>.</summary>
    public int[] EnumBits { get; internal set; } = Array.Empty<int>();
}