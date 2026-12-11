using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Constance;
using ConstanceKit.Core;
using Leo;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ConstanceKit;

internal sealed class ConUiJournalPage_Mods : AConUiJournalPage_GameSettings, ICancelHandler
{
    private enum PageState
    {
        List,
        Details,
    }

    private static readonly HashSet<string> RowNameEntries = new(StringComparer.Ordinal);

    internal static ConUiJournalPage_Mods? JournalInstance { get; set; }

    internal static ConUiJournalPage_Mods? MainMenuInstance { get; set; }

    internal ConLocalize_TMP? TitleLabel { get; set; }

    private readonly List<ModInfo> _listedMods = new();
    private PageState _state;
    private string? _detailsModId;
    private int _lastModIndex = -1;
    private ISelectHandler? _detailsFirst;

    private void OnEnable()
    {
        LocalizationSettings.SelectedLocaleChanged += OnSelectedLocaleChanged;
    }

    private void OnDisable()
    {
        LocalizationSettings.SelectedLocaleChanged -= OnSelectedLocaleChanged;
    }

    private void OnSelectedLocaleChanged(Locale locale)
    {
        if (!gameObject.activeInHierarchy)
        {
            return;
        }
        if (_state == PageState.List)
        {
            BuildList();
        }
        else if (_detailsModId is not null && ModRegistry.Find(_detailsModId) is ModInfo mod)
        {
            BuildDetails(mod);
        }
    }

    public override IReadOnlyList<IConGameSetting> Settings => Array.Empty<IConGameSetting>();

    public override void OnSubPageOpened()
    {
        _state = PageState.List;
        _detailsModId = null;
        SetTitle(LibStrings.ModsPageTitle);
        BuildList();
    }

    public override bool ShouldBeVisible()
    {
        foreach (ModInfo mod in ModRegistry.RegisteredMods)
        {
            if (mod.HasSettings)
            {
                return true;
            }
        }
        return false;
    }

    public override bool TryGetNewSelection(out ISelectHandler selectable)
    {
        selectable = null!;
        if (_state == PageState.Details && _detailsFirst is not null)
        {
            selectable = _detailsFirst;
            return true;
        }
        if (_items.Count == 0)
        {
            return false;
        }
        int index = _state == PageState.List ? Math.Clamp(_lastModIndex, 0, _items.Count - 1) : 0;
        selectable = _items[index];
        return true;
    }

    internal bool TryGoBackToList()
    {
        if (_state != PageState.Details)
        {
            return false;
        }
        _state = PageState.List;
        _detailsModId = null;
        SetTitle(LibStrings.ModsPageTitle);
        BuildList();
        return true;
    }

    // Found by the game's cancel dispatch (CConUiInputHandler.SearchForHandler) before the panel's own
    // ICancelHandler. In list state the input is deliberately not consumed, so it bubbles up and the
    // vanilla close behavior is kept.
    void ICancelHandler.OnCancel(BaseEventData eventData)
    {
        if (TryGoBackToList())
        {
            eventData.Use();
        }
    }

    private void BuildList()
    {
        _items.Clear();
        _detailsFirst = null;
        _listedMods.Clear();
        settingItemParent.DestroyAllChildren();

        foreach (ModInfo mod in ModRegistry.RegisteredMods)
        {
            if (!mod.HasSettings)
            {
                continue;
            }
            _listedMods.Add(mod);
            BuildModRow(mod);
        }

        if (_listedMods.Count == 0)
        {
            BuildText("ModsEmpty", Localization.Get(LibStrings.ModId, LibStrings.NoMods));
        }
    }

    private void BuildModRow(ModInfo mod)
    {
        GameObject row = Object.Instantiate(settingItemPrefab, settingItemParent);
        CConUiPanel_Settings_Item item = row.GetComponentInChildren<CConUiPanel_Settings_Item>();
        item.gameObject.name = "ModRow-" + mod.Id;
        EnsureRowNameEntry(mod);
        item.Init(new ModListRowSetting(mod));
        _items.Add(item);
        item.UpdateState(init: true);
        HookRowOpen(item, () => OpenMod(mod));
        if (!mod.IsGameVersionCompatible)
        {
            GreyOutRow(item);
        }
        AttachRowIcon(item, mod);
    }

    private void OpenMod(ModInfo mod)
    {
        if (_state != PageState.List)
        {
            return;
        }
        int index = _listedMods.IndexOf(mod);
        if (index < 0 || !mod.IsGameVersionCompatible)
        {
            return;
        }
        _lastModIndex = index;
        _state = PageState.Details;
        _detailsModId = mod.Id;
        SetTitle(LibStrings.TitlePrefix + mod.Id);
        BuildDetails(mod);
    }

    private void SetTitle(string key)
    {
        if (TitleLabel is null)
        {
            return;
        }
        TitleLabel.StringReference = new LocalizedString(
            (TableReference)SettingsKeys.DefaultTable,
            (TableEntryReference)SettingsKeys.BuildLocalizationKey(LibStrings.ModId, key));
        if (TitleLabel.isActiveAndEnabled)
        {
            TitleLabel.Refresh();
        }
    }

    private void BuildDetails(ModInfo mod)
    {
        _items.Clear();
        _detailsFirst = null;
        settingItemParent.DestroyAllChildren();

        IReadOnlyList<ModSetting>? settings = global::ConstanceKit.Settings.GetSettings(mod.Id);
        if (settings is null)
        {
            return;
        }

        var categories = new List<KeyValuePair<string, List<ModSetting>>>();
        foreach (ModSetting setting in settings)
        {
            int existing = categories.FindIndex(category => category.Key == setting.CategoryKey);
            if (existing < 0)
            {
                categories.Add(new KeyValuePair<string, List<ModSetting>>(setting.CategoryKey, new List<ModSetting>()));
                existing = categories.Count - 1;
            }
            categories[existing].Value.Add(setting);
        }

        foreach (KeyValuePair<string, List<ModSetting>> category in categories)
        {
            BuildText("Category_" + category.Key, Localization.Get(mod.Id, category.Key));
            foreach (ModSetting setting in category.Value)
            {
                if (setting.IsToggleGrid)
                {
                    BuildToggleGrid(mod, setting);
                }
                else
                {
                    BuildSettingRow(setting);
                }
            }
        }
    }

    private void BuildToggleGrid(ModInfo mod, ModSetting setting)
    {
        var cells = new List<Selectable>();
        GameObject? grid = ToggleGridView.Build(settingItemParent, mod.Id, setting, settingItemPrefab, key => Localization.Get(mod.Id, key), cells);
        if (grid is null)
        {
            return;
        }
        if (_detailsFirst is null && cells.Count > 0)
        {
            _detailsFirst = cells[0];
        }
    }

    private void BuildSettingRow(ModSetting setting)
    {
        GameObject row = Object.Instantiate(setting.IsSubSetting() ? settingItemSubPrefab : settingItemPrefab, settingItemParent);
        CConUiPanel_Settings_Item item = row.GetComponentInChildren<CConUiPanel_Settings_Item>();
        item.gameObject.name = "GameSettingItem-" + setting.PropertyName;
        item.Init(setting);
        item.OnSettingChanged += OnAnySettingChanged;
        _items.Add(item);
        _detailsFirst ??= item;
        item.UpdateState(init: true);
    }

    private void OnAnySettingChanged()
    {
        CoroutineRefHolder holder = _updateSettingsRoutineRef ??= new CoroutineRefHolder(this);
        holder.KillCurrentRoutine();
        holder.Start(UpdateSettingsRoutine());
    }

    private IEnumerator UpdateSettingsRoutine()
    {
        yield return null;
        foreach (CConUiPanel_Settings_Item item in _items)
        {
            item.QueueUpdate();
        }
        IConSceneListener_GameSettingsChanged.Notify();
        if ((bool)scrollRect)
        {
            scrollRect.OnSizeChanged();
        }
    }

    private void BuildText(string name, string text)
    {
        // A plain TMP row, not a settings item: headers and the empty label are not selectable, so the
        // gamepad navigation skips them. ConLocalize_TMP is deliberately avoided (its OnEnable
        // dereferences the text field, which must be wired before activation).
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.SetActive(false);
        go.transform.SetParent(settingItemParent, false);
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.color = new Color(0.32f, 0.23f, 0.4f);
        tmp.fontSize = 78;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.margin = new Vector4(20, 0, 0, 20);
        tmp.fontWeight = FontWeight.SemiBold;
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(rect.sizeDelta.x, 100);
        go.SetActive(true);
    }

    private static void HookRowOpen(CConUiPanel_Settings_Item item, Action open)
    {
        GameObject target = item.selectable is not null ? item.selectable.gameObject : item.gameObject;
        ModRowSubmit submit = target.AddComponent<ModRowSubmit>();
        submit.Open = open;
    }

    private static void GreyOutRow(CConUiPanel_Settings_Item item)
    {
        Color grey = new Color(0.45f, 0.45f, 0.45f);
        if (item.label != null)
        {
            item.label.color = grey;
        }
        if (item.currentSelected != null)
        {
            item.currentSelected.color = grey;
        }
    }

    private static void AttachRowIcon(CConUiPanel_Settings_Item item, ModInfo mod)
    {
        string? iconPath = mod.SettingsIconPath ?? mod.IconPath;
        if (iconPath is null || !File.Exists(iconPath))
        {
            return;
        }
        Sprite? sprite = ModIcons.Load(iconPath);
        if (sprite is null)
        {
            return;
        }

        const float size = 110f;
        const float gap = 24f;
        GameObject icon = new GameObject("ModIcon", typeof(RectTransform), typeof(Image));
        RectTransform rect = icon.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.sizeDelta = new Vector2(size, size);
        if (item.label != null)
        {
            icon.transform.SetParent(item.label.rectTransform, false);
            // Centers on the text area rather than the rect (top/bottom margins differ), nudged down to
            // match the glyphs' optical center, which TMP places below the line box center.
            Vector4 m = item.label.margin;
            rect.anchoredPosition = new Vector2(m.x, (m.w - m.y) / 2f - 4f);
            Vector4 margin = item.label.margin;
            margin.x += size + gap;
            item.label.margin = margin;
        }
        else
        {
            icon.transform.SetParent(item.transform, false);
            rect.anchoredPosition = Vector2.zero;
        }
        Image image = icon.GetComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
    }

    private static void EnsureRowNameEntry(ModInfo mod)
    {
        string key = LibStrings.RowNamePrefix + mod.Id;
        if (RowNameEntries.Add(key))
        {
            string text = BuildRowName(mod);
            LibStrings.Table.Add(key, text, text);
            LibStrings.Table.Add(LibStrings.TitlePrefix + mod.Id, mod.Name, mod.Name);
            Localization.Refresh();
        }
    }

    private static string BuildRowName(ModInfo mod)
    {
        string name = "<noparse>" + mod.Name.Replace("</noparse>", string.Empty) + "</noparse>";
        return name + " <size=55%><color=#8C8C8C>v" + mod.Version + "</color></size>";
    }

    private sealed class ModListRowSetting : IConGameSetting
    {
        private readonly ModInfo _mod;

        internal ModListRowSetting(ModInfo mod)
        {
            _mod = mod;
        }

        public ConLocalizationRef Label => new(
            (TableReference)SettingsKeys.DefaultTable,
            (TableEntryReference)SettingsKeys.BuildLocalizationKey(LibStrings.ModId, LibStrings.RowNamePrefix + _mod.Id));

        public ConSettingsOption CurrentSelected => _mod.IsGameVersionCompatible
            ? ConSettingsOption.Localized(SettingsKeys.BuildLocalizationKey(LibStrings.ModId, LibStrings.SettingsButton))
            : ConSettingsOption.Localized(SettingsKeys.BuildLocalizationKey(LibStrings.ModId, LibStrings.IncompatibleLabel));

        public float CurrentFillAmount => 0f;

        public ConSettingsOption SwitchSelected(DirectionX direction) => CurrentSelected;

        public void ApplyOption()
        {
        }

        public void OnLevelLoaded()
        {
        }

        public bool ShouldBeVisible() => true;

        public bool IsSubSetting() => false;

        public bool IsReadOnly() => true;

        public Bool2 GetAllowedSwitchDirs() => Bool2.False;
    }
}

internal sealed class ModRowSubmit : MonoBehaviour, ISubmitHandler, IPointerClickHandler
{
    internal Action? Open;

    public void OnSubmit(BaseEventData eventData)
    {
        eventData.Use();
        InvokeOpen();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }
        eventData.Use();
        InvokeOpen();
    }

    private void InvokeOpen()
    {
        try
        {
            Open?.Invoke();
        }
        catch (Exception ex)
        {
            Settings.Log?.Error($"Mod row open handler threw: {ex.Message}");
        }
    }
}