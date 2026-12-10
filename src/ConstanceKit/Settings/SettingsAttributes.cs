using System;

namespace ConstanceKit;

/// <summary>
/// Marks a static class as a mod settings container. Every <see cref="SettingAttribute"/> property of the
/// class becomes a game setting saved under <c>gameSettings.mods.&lt;modId&gt;.&lt;Property&gt;</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class ModSettingsAttribute : Attribute
{
    /// <summary>Declares the settings container for <paramref name="modId"/>.</summary>
    /// <param name="modId">The mod id (BepInPlugin GUID) the settings belong to.</param>
    /// <param name="table">
    /// The string table the label and category keys live in. Keep the default: ConstanceKit injects
    /// mod strings into the game's shared "UI" table under namespaced keys.
    /// </param>
    public ModSettingsAttribute(string modId, string table = SettingsKeys.DefaultTable)
    {
        ModId = modId;
        Table = table;
    }

    /// <summary>The mod id (BepInPlugin GUID) the settings belong to.</summary>
    public string ModId { get; }

    /// <summary>The string table the label and category keys live in.</summary>
    public string Table { get; }
}

/// <summary>
/// Marks a static property as a mod setting. The <c>categoryKey</c> argument groups the setting on the
/// journal "Mods" page; <c>labelKey</c> is the setting's label. Both are resolved through the
/// mod's registered localization table.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class SettingAttribute : Attribute
{
    /// <summary>Declares a mod setting with its category and label keys.</summary>
    /// <param name="categoryKey">Localization key of the category header the setting is grouped under.</param>
    /// <param name="labelKey">Localization key of the setting label.</param>
    public SettingAttribute(string categoryKey, string labelKey)
    {
        CategoryKey = categoryKey;
        LabelKey = labelKey;
    }

    /// <summary>Localization key of the category header the setting is grouped under.</summary>
    public string CategoryKey { get; }

    /// <summary>Localization key of the setting label.</summary>
    public string LabelKey { get; }
}

/// <summary>
/// Turns a float, int or float? setting into a stepped slider (discrete options from <c>min</c>
/// to <c>max</c> by <c>step</c>). Without this attribute only bool, bool? and enum
/// properties are supported.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class SliderAttribute : Attribute
{
    /// <summary>Declares a stepped slider setting.</summary>
    /// <param name="min">Lowest option value (inclusive).</param>
    /// <param name="max">Highest option value (inclusive).</param>
    /// <param name="step">Distance between two consecutive options; must be positive.</param>
    public SliderAttribute(double min, double max, double step)
    {
        Min = min;
        Max = max;
        Step = step;
    }

    /// <summary>Lowest option value (inclusive).</summary>
    public double Min { get; }

    /// <summary>Highest option value (inclusive).</summary>
    public double Max { get; }

    /// <summary>Distance between two consecutive options; must be positive.</summary>
    public double Step { get; }

    /// <summary>
    /// Whether a "default" option is prepended to the slider. Set it with the named argument
    /// <c>AllowDefault = true</c>; only meaningful on nullable property types (e.g. <c>float?</c>).
    /// </summary>
    public bool AllowDefault { get; set; }
}

/// <summary>
/// Gives an enum member a localized label key on the journal "Mods" page. Without it the member name is
/// shown as-is.
/// </summary>
[AttributeUsage(AttributeTargets.Field)]
public sealed class EnumValueAttribute : Attribute
{
    /// <summary>Declares the localized label key of an enum member.</summary>
    /// <param name="labelKey">Localization key of the member label.</param>
    public EnumValueAttribute(string labelKey)
    {
        LabelKey = labelKey;
    }

    /// <summary>Localization key of the member label.</summary>
    public string LabelKey { get; }
}