using System;
using System.Reflection;
using Constance;
using ConstanceKit.Core;
using Leo;
using UnityEngine;
using UnityEngine.Localization.Tables;

namespace ConstanceKit;

internal sealed class ModSetting : AConGameSetting_IndexBased
{
    private readonly IPlayerPrefEntry.Int _pref;
    private readonly ModSettingEntry _entry;
    private readonly PropertyInfo _property;
    private readonly ConSettingsOption[] _options;
    private readonly ConLocalizationRef _label;
    private readonly string _saveKey;

    internal ModSetting(ModSettingEntry entry, PropertyInfo property)
    {
        _entry = entry;
        _property = property;
        _saveKey = SettingsKeys.BuildSaveKey(entry.ModId, entry.PropertyName);
        // The pref defaults to the option matching the property's built-in value, so a fresh install
        // keeps that value instead of snapping to option 0.
        _pref = new IPlayerPrefEntry.Int(_saveKey, SettingValues.IndexForValue(entry, property.GetValue(null)));
        _options = ToGameOptions(SettingValues.BuildOptions(entry, SettingsKeys.BuildLocalizationKey(LibStrings.ModId, LibStrings.DefaultOption)));
        _label = new ConLocalizationRef(
            (TableReference)entry.Table,
            (TableEntryReference)SettingsKeys.BuildLocalizationKey(entry.ModId, entry.LabelKey));
    }

    internal string ModId => _entry.ModId;

    internal string PropertyName => _entry.PropertyName;

    internal string CategoryKey => _entry.CategoryKey;

    internal ModSettingEntry Entry => _entry;

    internal bool IsToggleGrid => _entry.Kind == ModSettingKind.ToggleGrid;

    internal bool IsCellOn(int cell) => SettingValues.IsCellOn(_entry, SelectedIndex, cell);

    internal void ToggleCell(int cell)
    {
        SelectedIndex = SettingValues.ToggleCell(_entry, SelectedIndex, cell);
        Apply(notify: true);
    }

    public override ConLocalizationRef Label => _label;

    public override ConSettingsOption[] GetAvailableOptions() => _options;

    public override IPlayerPrefEntry.Int GetPref() => _pref;

    public override float CurrentFillAmount
    {
        get
        {
            if (_options.Length <= 1)
            {
                return 0f;
            }
            float fill = GetSliderFillAmount();
            return _entry.Kind is ModSettingKind.Bool or ModSettingKind.NullableBool ? 1f - fill : fill;
        }
    }

    public override void ApplyOption() => Apply(notify: true);

    internal void ApplyInitial()
    {
        if (!LPlayerPrefs.HasKey(_saveKey))
        {
            return;
        }
        Apply(notify: false);
    }

    private void Apply(bool notify)
    {
        object? value;
        try
        {
            value = SettingValues.ValueForIndex(_entry, SelectedIndex);
            _property.SetValue(null, value);
        }
        catch (Exception ex)
        {
            Settings.Log?.Warning($"Could not apply '{_entry.ModId}.{_entry.PropertyName}' (index {SelectedIndex}): {ex.Message}");
            return;
        }

        Settings.Log?.Debug($"Applied '{_entry.ModId}.{_entry.PropertyName}' = {value}");
        if (notify)
        {
            Settings.RaiseChanged(_entry.ModId, _entry.PropertyName, value);
        }
    }

    private static ConSettingsOption[] ToGameOptions(System.Collections.Generic.IReadOnlyList<SettingOptionSpec> specs)
    {
        var options = new ConSettingsOption[specs.Count];
        for (int i = 0; i < specs.Count; i++)
        {
            options[i] = specs[i].IsLocalizationKey
                ? ConSettingsOption.Localized(specs[i].Value)
                : ConSettingsOption.Raw(specs[i].Value);
        }
        return options;
    }
}