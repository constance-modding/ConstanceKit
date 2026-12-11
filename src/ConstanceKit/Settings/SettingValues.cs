using System;
using System.Collections.Generic;
using System.Globalization;

namespace ConstanceKit;

/// <summary>
/// One discrete option of a mod setting, before it is turned into a game <c>ConSettingsOption</c>.
/// Pure logic, Unity-free.
/// </summary>
internal readonly struct SettingOptionSpec
{
    internal SettingOptionSpec(string value, bool isLocalizationKey)
    {
        Value = value;
        IsLocalizationKey = isLocalizationKey;
    }

    /// <summary>The option text, or the "UI" table entry key when <see cref="IsLocalizationKey"/> is true.</summary>
    public string Value { get; }

    /// <summary>True when <see cref="Value"/> is a localization key resolved in the game's "UI" table.</summary>
    public bool IsLocalizationKey { get; }
}

/// <summary>
/// Generates the discrete options and the index-to-value mapping of mod settings. Pure logic
/// (no Unity, no game types), Unity-free and unit-tested.
/// </summary>
internal static class SettingValues
{
    private const string OnKey = "GameSetting/Options/On";
    private const string OffKey = "GameSetting/Options/Off";

    private static readonly string[] SliderFormats = { "0", "0.0", "0.00", "0.000" };

    /// <summary>Builds the option list of <paramref name="entry"/>.</summary>
    /// <param name="entry">The setting entry.</param>
    /// <param name="defaultOptionKey">
    /// The "UI" table entry key of the "default" option (namespaced library string), used for
    /// nullable bools and sliders with <see cref="ModSettingEntry.AllowDefault"/>.
    /// </param>
    public static IReadOnlyList<SettingOptionSpec> BuildOptions(ModSettingEntry entry, string defaultOptionKey)
    {
        if (entry is null)
        {
            throw new ArgumentNullException(nameof(entry));
        }

        var options = new List<SettingOptionSpec>();
        switch (entry.Kind)
        {
            case ModSettingKind.Bool:
                options.Add(new SettingOptionSpec(OnKey, isLocalizationKey: true));
                options.Add(new SettingOptionSpec(OffKey, isLocalizationKey: true));
                break;
            case ModSettingKind.NullableBool:
                options.Add(new SettingOptionSpec(OnKey, isLocalizationKey: true));
                options.Add(new SettingOptionSpec(defaultOptionKey, isLocalizationKey: true));
                options.Add(new SettingOptionSpec(OffKey, isLocalizationKey: true));
                break;
            case ModSettingKind.Slider:
                if (entry.AllowDefault)
                {
                    options.Add(new SettingOptionSpec(defaultOptionKey, isLocalizationKey: true));
                }
                int count = SliderStepCount(entry);
                int decimals = SliderDecimals(entry.Step);
                for (int i = 0; i < count; i++)
                {
                    double value = Math.Round(entry.Min + i * entry.Step, decimals);
                    options.Add(new SettingOptionSpec(FormatSliderValue(value, entry.IsInteger, entry.Step), isLocalizationKey: false));
                }
                break;
            case ModSettingKind.ToggleGrid:
                break;
            case ModSettingKind.Enum:
                for (int i = 0; i < entry.EnumNames.Length; i++)
                {
                    string? labelKey = entry.EnumLabelKeys.Length > i ? entry.EnumLabelKeys[i] : null;
                    options.Add(labelKey is null
                        ? new SettingOptionSpec(entry.EnumNames[i], isLocalizationKey: false)
                        : new SettingOptionSpec(SettingsKeys.BuildLocalizationKey(entry.ModId, labelKey), isLocalizationKey: true));
                }
                break;
        }
        return options;
    }

    /// <summary>The number of discrete options of <paramref name="entry"/>.</summary>
    public static int OptionCount(ModSettingEntry entry) => entry.Kind switch
    {
        ModSettingKind.Bool => 2,
        ModSettingKind.NullableBool => 3,
        ModSettingKind.Slider => (entry.AllowDefault ? 1 : 0) + SliderStepCount(entry),
        ModSettingKind.Enum => entry.EnumNames.Length,
        _ => 0,
    };

    /// <summary>Whether the bit of grid cell <paramref name="cell"/> is set in <paramref name="bits"/>.</summary>
    public static bool IsCellOn(ModSettingEntry entry, int bits, int cell) => (bits & entry.EnumBits[cell]) != 0;

    /// <summary>Returns <paramref name="bits"/> with the bit of grid cell <paramref name="cell"/> flipped.</summary>
    public static int ToggleCell(ModSettingEntry entry, int bits, int cell) => bits ^ entry.EnumBits[cell];

    /// <summary>
    /// Maps a selected option index to the value to write into the setting property. Returns null for the
    /// "default" option of nullable types. Out-of-range indexes are clamped.
    /// </summary>
    public static object? ValueForIndex(ModSettingEntry entry, int index)
    {
        if (entry is null)
        {
            throw new ArgumentNullException(nameof(entry));
        }

        switch (entry.Kind)
        {
            case ModSettingKind.Bool:
                return index <= 0;
            case ModSettingKind.NullableBool:
                return index switch
                {
                    0 => true,
                    1 => null,
                    _ => false,
                };
            case ModSettingKind.Slider:
                return SliderValueForIndex(entry, index);
            case ModSettingKind.ToggleGrid:
                return Enum.ToObject(entry.EnumType!, index);
            case ModSettingKind.Enum:
                Array values = Enum.GetValues(entry.EnumType!);
                int enumIndex = Math.Clamp(index, 0, values.Length - 1);
                return values.GetValue(enumIndex);
            default:
                throw new ArgumentOutOfRangeException(nameof(entry), entry.Kind, "Unsupported setting kind.");
        }
    }

    /// <summary>
    /// Maps a property's built-in value back to the option index that represents it, so a fresh install
    /// (no persisted pref) keeps that value instead of snapping to option 0. Out-of-grid values clamp to
    /// the nearest option; unknown enum values fall back to index 0.
    /// </summary>
    internal static int IndexForValue(ModSettingEntry entry, object? value)
    {
        if (entry is null)
        {
            throw new ArgumentNullException(nameof(entry));
        }

        switch (entry.Kind)
        {
            case ModSettingKind.Bool:
                return value is true ? 0 : 1;
            case ModSettingKind.NullableBool:
                if (value is null)
                {
                    return 1;
                }
                return value is true ? 0 : 2;
            case ModSettingKind.Slider:
                return SliderIndexForValue(entry, value);
            case ModSettingKind.ToggleGrid:
                return value is null ? 0 : unchecked((int)Convert.ToInt64(value, CultureInfo.InvariantCulture));
            case ModSettingKind.Enum:
                Array enumValues = Enum.GetValues(entry.EnumType!);
                int enumIndex = Array.IndexOf(enumValues, value);
                return enumIndex >= 0 ? enumIndex : 0;
            default:
                throw new ArgumentOutOfRangeException(nameof(entry), entry.Kind, "Unsupported setting kind.");
        }
    }

    /// <summary>Formats a slider value for display, with the decimal count implied by the step.</summary>
    public static string FormatSliderValue(double value, bool isInteger, double step)
    {
        if (isInteger)
        {
            return ((long)Math.Round(value, MidpointRounding.AwayFromZero)).ToString("0", CultureInfo.InvariantCulture);
        }
        return value.ToString(SliderFormats[SliderDecimals(step)], CultureInfo.InvariantCulture);
    }

    private static int SliderIndexForValue(ModSettingEntry entry, object? value)
    {
        int offset = entry.AllowDefault ? 1 : 0;
        if (value is null)
        {
            return 0;
        }
        double number = Convert.ToDouble(value, CultureInfo.InvariantCulture);
        int steps = SliderStepCount(entry);
        double rounded = Math.Round((number - entry.Min) / entry.Step);
        int stepIndex = (int)Math.Clamp(rounded, 0, steps - 1);
        return stepIndex + offset;
    }

    private static object? SliderValueForIndex(ModSettingEntry entry, int index)
    {
        int offset = entry.AllowDefault ? 1 : 0;
        if (entry.AllowDefault && index == 0)
        {
            return null;
        }

        int stepIndex = Math.Clamp(index - offset, 0, SliderStepCount(entry) - 1);
        double value = entry.Min + stepIndex * entry.Step;
        if (entry.IsInteger)
        {
            return (int)Math.Round(value, MidpointRounding.AwayFromZero);
        }
        return (float)Math.Round(value, SliderDecimals(entry.Step));
    }

    private static int SliderStepCount(ModSettingEntry entry)
    {
        if (entry.Step <= 0 || entry.Max < entry.Min)
        {
            return 0;
        }
        double steps = (entry.Max - entry.Min) / entry.Step;
        // A float step such as 0.1f widens to 0.10000000149, so a clean quotient like 100 can land at
        // 99.9999985 and lose the last option. A relative epsilon absorbs that error at any magnitude.
        return (int)Math.Floor(steps * (1.0 + 1e-6)) + 1;
    }

    private static int SliderDecimals(double step)
    {
        if (IsMultipleOf(step, 1.0))
        {
            return 0;
        }
        return IsMultipleOf(step, 10.0) ? 1 : IsMultipleOf(step, 100.0) ? 2 : 3;
    }

    private static bool IsMultipleOf(double value, double factor) =>
        Math.Abs(value * factor - Math.Round(value * factor)) < 1e-6;
}