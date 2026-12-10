using System;
using System.Collections.Generic;
using System.Reflection;

namespace ConstanceKit;

/// <summary>
/// Parses <see cref="ModSettingsAttribute"/> containers and their <see cref="SettingAttribute"/> properties
/// into <see cref="ModSettingEntry"/> metadata. Pure logic (System.Reflection only), Unity-free.
/// </summary>
internal static class SettingParser
{
    /// <summary>Returns the <see cref="ModSettingsAttribute"/> of <paramref name="type"/>, or null.</summary>
    public static ModSettingsAttribute? GetContainer(Type type)
    {
        if (type is null)
        {
            throw new ArgumentNullException(nameof(type));
        }
        return type.GetCustomAttribute<ModSettingsAttribute>();
    }

    /// <summary>
    /// Parses every supported static property of <paramref name="type"/> marked with
    /// <see cref="SettingAttribute"/> into an entry, preserving declaration order as reported by reflection.
    /// Unsupported or invalid properties are skipped and described in <paramref name="issues"/>.
    /// </summary>
    public static List<ModSettingEntry> ParseEntries(Type type, ModSettingsAttribute container, List<string>? issues = null)
    {
        if (type is null)
        {
            throw new ArgumentNullException(nameof(type));
        }
        if (container is null)
        {
            throw new ArgumentNullException(nameof(container));
        }

        var entries = new List<ModSettingEntry>();
        foreach (PropertyInfo property in type.GetProperties(BindingFlags.Static | BindingFlags.Public))
        {
            SettingAttribute? setting = property.GetCustomAttribute<SettingAttribute>();
            if (setting is null)
            {
                continue;
            }

            ModSettingEntry? entry = TryParseProperty(type, container, property, setting, issues);
            if (entry is not null)
            {
                entries.Add(entry);
            }
        }
        return entries;
    }

    private static ModSettingEntry? TryParseProperty(
        Type type,
        ModSettingsAttribute container,
        PropertyInfo property,
        SettingAttribute setting,
        List<string>? issues)
    {
        Type propertyType = property.PropertyType;
        SliderAttribute? slider = property.GetCustomAttribute<SliderAttribute>();

        if (!property.CanWrite || property.GetSetMethod(nonPublic: false) is null)
        {
            Report(issues, property, "is read-only; settings properties need a public setter.");
            return null;
        }

        ModSettingKind kind;
        if (propertyType == typeof(bool))
        {
            kind = ModSettingKind.Bool;
        }
        else if (propertyType == typeof(bool?))
        {
            kind = ModSettingKind.NullableBool;
        }
        else if (propertyType.IsEnum)
        {
            kind = ModSettingKind.Enum;
        }
        else if (slider is not null && (propertyType == typeof(float) || propertyType == typeof(int) || propertyType == typeof(float?)))
        {
            kind = ModSettingKind.Slider;
        }
        else
        {
            Report(issues, property, "unsupported type; use bool, bool?, an enum, or float/int/float? with [Slider].");
            return null;
        }

        if (slider is not null && kind != ModSettingKind.Slider)
        {
            Report(issues, property, "[Slider] is only valid on float, int or float? properties.");
            return null;
        }

        var entry = new ModSettingEntry(container.ModId, container.Table, property.Name, setting.CategoryKey, setting.LabelKey, kind);
        if (kind == ModSettingKind.Slider)
        {
            return TryParseSlider(entry, slider!, propertyType, issues);
        }
        if (kind == ModSettingKind.Enum)
        {
            return TryParseEnum(entry, propertyType, issues);
        }
        return entry;
    }

    private static ModSettingEntry? TryParseSlider(ModSettingEntry entry, SliderAttribute slider, Type propertyType, List<string>? issues)
    {
        if (slider.Step <= 0)
        {
            Report(issues, entry.PropertyName, "[Slider] step must be positive.");
            return null;
        }
        if (slider.Max < slider.Min)
        {
            Report(issues, entry.PropertyName, "[Slider] max must be greater than or equal to min.");
            return null;
        }

        entry.Min = slider.Min;
        entry.Max = slider.Max;
        entry.Step = slider.Step;
        entry.IsInteger = propertyType == typeof(int);
        entry.AllowDefault = slider.AllowDefault;
        if (entry.AllowDefault && Nullable.GetUnderlyingType(propertyType) is null)
        {
            entry.AllowDefault = false;
            Report(issues, entry.PropertyName, "[Slider] AllowDefault ignored: the property is not nullable, so a default value cannot be stored.");
        }
        return entry;
    }

    private static ModSettingEntry? TryParseEnum(ModSettingEntry entry, Type enumType, List<string>? issues)
    {
        Array values = Enum.GetValues(enumType);
        if (values.Length == 0)
        {
            Report(issues, entry.PropertyName, "enum has no members; a settings enum needs at least one member.");
            return null;
        }
        var names = new string[values.Length];
        var labelKeys = new string?[values.Length];
        for (int i = 0; i < values.Length; i++)
        {
            string name = values.GetValue(i)!.ToString()!;
            names[i] = name;
            MemberInfo[] members = enumType.GetMember(name, BindingFlags.Public | BindingFlags.Static);
            labelKeys[i] = members.Length > 0 ? members[0].GetCustomAttribute<EnumValueAttribute>()?.LabelKey : null;
        }
        entry.EnumType = enumType;
        entry.EnumNames = names;
        entry.EnumLabelKeys = labelKeys;
        return entry;
    }

    private static void Report(List<string>? issues, string propertyName, string problem) =>
        issues?.Add($"Property '{propertyName}': {problem}");

    private static void Report(List<string>? issues, PropertyInfo property, string problem) =>
        Report(issues, property.Name, problem);
}