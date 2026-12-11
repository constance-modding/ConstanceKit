using System;
using System.Collections.Generic;
using System.Reflection;
using Constance;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ConstanceKit;

internal sealed class ToggleCell : MonoBehaviour, ISubmitHandler, IPointerClickHandler
{
    private static readonly Color Accent = new Color(0.5f, 0.31f, 0.62f);
    private static readonly Color TextOn = new Color(1f, 0.97f, 0.92f);
    private static readonly Color TextOff = new Color(0.32f, 0.23f, 0.4f);

    private ModSetting? _setting;
    private int _cell;
    private Graphic? _shape;
    private Graphic? _outline;
    private TMP_Text? _label;
    private Image? _check;

    internal void Bind(ModSetting setting, int cell, Graphic? shape, Graphic? outline, TMP_Text label, Image? check)
    {
        _setting = setting;
        _cell = cell;
        _shape = shape;
        _outline = outline;
        _label = label;
        _check = check;
        Refresh();
    }

    internal void Refresh()
    {
        if (_setting is null)
        {
            return;
        }
        bool on = _setting.IsCellOn(_cell);
        if (_shape != null)
        {
            _shape.color = on ? Accent : new Color(Accent.r, Accent.g, Accent.b, 0f);
        }
        if (_outline != null)
        {
            _outline.gameObject.SetActive(!on);
            _outline.color = Accent;
        }
        if (_label != null)
        {
            _label.color = on ? TextOn : TextOff;
        }
        if (_check != null)
        {
            _check.enabled = on;
        }
    }

    public void OnSubmit(BaseEventData eventData)
    {
        eventData.Use();
        Toggle();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }
        eventData.Use();
        Toggle();
    }

    private void Toggle()
    {
        if (_setting is null)
        {
            return;
        }
        try
        {
            _setting.ToggleCell(_cell);
        }
        catch (Exception ex)
        {
            Settings.Log?.Error($"Toggle cell handler threw: {ex.Message}");
        }
        Refresh();
    }
}

internal static class ToggleGridView
{
    private const float Gap = 14f;
    private const float FallbackHeight = 120f;
    private const float SidePadding = 30f;
    private const float Inset = 4f;

    private static Sprite? _checkSprite;

    internal static GameObject? Build(
        Transform parent,
        string modId,
        ModSetting setting,
        GameObject? rowPrefab,
        Func<string, string> label,
        List<Selectable> cells)
    {
        if (rowPrefab == null)
        {
            return null;
        }

        ModSettingEntry entry = setting.Entry;
        int count = entry.EnumNames.Length;
        int columns = Math.Max(1, entry.Columns);
        int rows = (count + columns - 1) / columns;

        GameObject root = new GameObject("ToggleGrid-" + setting.PropertyName, typeof(RectTransform));
        root.transform.SetParent(parent, false);
        RectTransform rootRect = (RectTransform)root.transform;
        rootRect.anchorMin = new Vector2(0f, 1f);
        rootRect.anchorMax = new Vector2(1f, 1f);
        rootRect.pivot = new Vector2(0.5f, 1f);
        LayoutElement rootLayout = root.AddComponent<LayoutElement>();
        rootLayout.flexibleWidth = 1f;
        VerticalLayoutGroup vertical = root.AddComponent<VerticalLayoutGroup>();
        vertical.spacing = Gap;
        vertical.padding = new RectOffset((int)SidePadding, (int)SidePadding, 0, 0);
        vertical.childControlWidth = true;
        vertical.childControlHeight = true;
        vertical.childForceExpandWidth = true;
        vertical.childForceExpandHeight = false;

        var rowLayouts = new List<LayoutElement>();
        var cellLayouts = new List<LayoutElement>();
        float cellHeight = 0f;
        for (int row = 0; row < rows; row++)
        {
            GameObject rowGo = new GameObject("Row" + row, typeof(RectTransform));
            rowGo.transform.SetParent(root.transform, false);
            rowLayouts.Add(rowGo.AddComponent<LayoutElement>());
            HorizontalLayoutGroup horizontal = rowGo.AddComponent<HorizontalLayoutGroup>();
            horizontal.spacing = Gap;
            horizontal.childControlWidth = true;
            horizontal.childControlHeight = true;
            horizontal.childForceExpandWidth = true;
            horizontal.childForceExpandHeight = true;

            for (int column = 0; column < columns; column++)
            {
                int index = row * columns + column;
                if (index >= count)
                {
                    GameObject spacer = new GameObject("Spacer", typeof(RectTransform));
                    spacer.transform.SetParent(rowGo.transform, false);
                    LayoutElement spacerLayout = spacer.AddComponent<LayoutElement>();
                    spacerLayout.flexibleWidth = 1f;
                    spacerLayout.preferredWidth = 0f;
                    continue;
                }
                GameObject cellGo = Object.Instantiate(rowPrefab, rowGo.transform);
                LayoutElement layout = cellGo.GetComponent<LayoutElement>() ?? cellGo.AddComponent<LayoutElement>();
                layout.flexibleWidth = 1f;
                layout.preferredWidth = 0f;
                cellLayouts.Add(layout);
                RectTransform cellRect = (RectTransform)cellGo.transform;
                cellHeight = Math.Max(cellHeight, Math.Max(LayoutUtility.GetPreferredHeight(cellRect), cellRect.sizeDelta.y));
                Selectable? selectable = SetUpCell(cellGo, modId, setting, index, label);
                if (selectable != null)
                {
                    cells.Add(selectable);
                }
            }
        }

        if (cellHeight < 1f)
        {
            cellHeight = FallbackHeight;
        }
        foreach (LayoutElement layout in cellLayouts)
        {
            layout.preferredHeight = cellHeight;
            layout.minHeight = cellHeight;
        }
        float totalHeight = rows * cellHeight + (rows - 1) * Gap;
        foreach (LayoutElement layout in rowLayouts)
        {
            layout.preferredHeight = cellHeight;
            layout.minHeight = cellHeight;
        }
        rootLayout.preferredHeight = totalHeight;
        rootLayout.minHeight = totalHeight;
        rootRect.sizeDelta = new Vector2(0f, totalHeight);
        return root;
    }

    private static Selectable? SetUpCell(GameObject cellGo, string modId, ModSetting setting, int index, Func<string, string> label)
    {
        CConUiPanel_Settings_Item? item = cellGo.GetComponentInChildren<CConUiPanel_Settings_Item>(true);
        if (item == null || item.label == null)
        {
            Settings.Log?.Warning("Toggle grid: settings row prefab layout not recognized; cell skipped.");
            Object.Destroy(cellGo);
            return null;
        }

        ModSettingEntry entry = setting.Entry;
        TMP_Text text = item.label;
        Selectable? selectable = item.selectable != null ? item.selectable : item.GetComponentInChildren<Selectable>(true);
        Graphic? shape = Field<Graphic>(item, "imgShape");
        Graphic? outline = Field<Graphic>(item, "imgOutline");
        Graphic? fill = Field<Graphic>(item, "imgFill");

        if (item.buttonLeft != null)
        {
            item.buttonLeft.gameObject.SetActive(false);
        }
        if (item.buttonRight != null)
        {
            item.buttonRight.gameObject.SetActive(false);
        }
        if (item.currentSelected != null)
        {
            item.currentSelected.gameObject.SetActive(false);
        }
        if (fill != null)
        {
            fill.gameObject.SetActive(false);
        }
        Object.DestroyImmediate(item);

        if (selectable == null)
        {
            selectable = cellGo.GetComponentInChildren<Selectable>(true);
        }
        if (selectable == null)
        {
            Settings.Log?.Warning("Toggle grid: no selectable found on the settings row prefab; cell skipped.");
            Object.Destroy(cellGo);
            return null;
        }
        selectable.navigation = new Navigation { mode = Navigation.Mode.Automatic };

        Transform frame = selectable.transform;
        if (frame != cellGo.transform)
        {
            Stretch((RectTransform)frame, 0f);
        }
        foreach (Graphic graphic in cellGo.GetComponentsInChildren<Graphic>(true))
        {
            if (graphic != shape && graphic != outline && graphic != text)
            {
                graphic.enabled = false;
            }
        }
        if (shape != null)
        {
            shape.transform.SetParent(frame, false);
            Stretch((RectTransform)shape.transform, Inset);
            shape.transform.SetSiblingIndex(0);
            shape.raycastTarget = true;
        }
        if (outline != null)
        {
            outline.transform.SetParent(frame, false);
            Stretch((RectTransform)outline.transform, Inset);
            outline.transform.SetSiblingIndex(1);
            outline.raycastTarget = false;
        }
        text.transform.SetParent(frame, false);
        Stretch(text.rectTransform, 0f);
        text.transform.SetAsLastSibling();
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        FieldInfo? bounds = typeof(CConUiSelectionBlobSupport).GetField("selectionBlobBounds", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        CConUiSelectionBlobSupport? blob = selectable.GetComponent<CConUiSelectionBlobSupport>();
        if (blob != null && bounds != null)
        {
            bounds.SetValue(blob, (RectTransform)frame);
        }

        string? labelKey = entry.EnumLabelKeys.Length > index ? entry.EnumLabelKeys[index] : null;
        text.text = labelKey is null ? entry.EnumNames[index] : label(labelKey);
        cellGo.name = "Cell-" + entry.EnumNames[index];

        float height = Math.Max(((RectTransform)frame).rect.height, FallbackHeight);
        Vector4 margin = text.margin;
        margin.x = Math.Max(margin.x, 24f);
        margin.y = 0f;
        margin.w = 0f;
        string? iconKey = entry.EnumIconKeys.Length > index ? entry.EnumIconKeys[index] : null;
        Sprite? sprite = iconKey is null ? null : global::ConstanceKit.Settings.GetIcon(modId, iconKey);
        if (sprite != null)
        {
            float size = Math.Min(110f, height * 0.8f);
            GameObject iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(text.rectTransform, false);
            RectTransform iconRect = (RectTransform)iconGo.transform;
            iconRect.anchorMin = new Vector2(0f, 0.5f);
            iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.sizeDelta = new Vector2(size, size);
            iconRect.anchoredPosition = new Vector2(margin.x, 0f);
            Image iconImage = iconGo.GetComponent<Image>();
            iconImage.sprite = sprite;
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;
            margin.x += size + 24f;
        }

        float checkSize = Math.Min(70f, height * 0.5f);
        GameObject checkGo = new GameObject("Check", typeof(RectTransform), typeof(Image));
        checkGo.transform.SetParent(selectable.transform, false);
        RectTransform checkRect = (RectTransform)checkGo.transform;
        checkRect.anchorMin = new Vector2(1f, 0.5f);
        checkRect.anchorMax = new Vector2(1f, 0.5f);
        checkRect.pivot = new Vector2(1f, 0.5f);
        checkRect.sizeDelta = new Vector2(checkSize, checkSize);
        checkRect.anchoredPosition = new Vector2(-28f, 0f);
        Image check = checkGo.GetComponent<Image>();
        check.sprite = GetCheckSprite();
        check.raycastTarget = false;
        margin.z += checkSize + 28f;
        text.margin = margin;

        ToggleCell cell = selectable.gameObject.AddComponent<ToggleCell>();
        cell.Bind(setting, index, shape, outline, text, check);
        return selectable;
    }

    private static void Stretch(RectTransform rect, float inset)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }

    private static T? Field<T>(object target, string name) where T : class =>
        target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(target) as T;

    private static Sprite GetCheckSprite()
    {
        if (_checkSprite != null)
        {
            return _checkSprite;
        }
        const int size = 64;
        var pixels = new Color32[size * size];
        Vector2 a = new Vector2(0.2f, 0.5f);
        Vector2 b = new Vector2(0.42f, 0.28f);
        Vector2 c = new Vector2(0.8f, 0.74f);
        const float half = 0.065f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x + 0.5f) / size, (y + 0.5f) / size);
                float d = Mathf.Min(SegmentDistance(p, a, b), SegmentDistance(p, b, c));
                float alpha = Mathf.Clamp01((half - d) * size * 0.5f + 0.5f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
        }
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        texture.SetPixels32(pixels);
        texture.Apply();
        _checkSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        return _checkSprite;
    }

    private static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return (p - (a + ab * t)).magnitude;
    }
}
