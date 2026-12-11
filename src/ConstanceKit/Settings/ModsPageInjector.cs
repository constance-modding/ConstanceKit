using System;
using Constance;
using ConstanceKit.Core;
using ConstanceKit.Ui;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ConstanceKit;

internal static class ModsPageInjector
{
    private const string SubPageName = "SubPage_Mods";
    private const string NavItemName = "navItem_Mods";

    private static bool _journalDisabled;
    private static bool _mainMenuDisabled;

    internal static void OnSceneLoaded(Scene scene)
    {
        switch (scene.name)
        {
            case UiPaths.Scenes.StartMenu:
                TryInjectMainMenu(scene);
                break;
            case UiPaths.Scenes.Main:
                TryInjectJournal(scene);
                break;
        }
    }

    internal static void TryInjectJournal(Scene scene)
    {
        if (!_journalDisabled)
        {
            TryInject(scene, isMainMenu: false);
        }
    }

    internal static void TryInjectMainMenu(Scene scene)
    {
        if (!_mainMenuDisabled)
        {
            TryInject(scene, isMainMenu: true);
        }
    }

    private static void TryInject(Scene scene, bool isMainMenu)
    {
        try
        {
            Inject(scene, isMainMenu);
        }
        catch (Exception ex)
        {
            Disable(isMainMenu, $"unexpected error: {ex.Message}");
        }
    }

    private static void Inject(Scene scene, bool isMainMenu)
    {
        if (!HasAnySettings())
        {
            return;
        }

        string subPagePath = isMainMenu ? UiPaths.MainMenu.SettingsSubPageTemplate : UiPaths.Journal.SettingsSubPageTemplate;
        string navItemPath = isMainMenu ? UiPaths.MainMenu.NavItemTemplate : UiPaths.Journal.NavItemTemplate;
        string carouselPath = isMainMenu ? UiPaths.MainMenu.Carousel : UiPaths.Journal.Carousel;

        GameObject? templatePage = FindInactive(scene, subPagePath);
        if (templatePage is null)
        {
            Disable(isMainMenu, $"template not found at '{subPagePath}'");
            return;
        }

        Transform parent = templatePage.transform.parent;
        if (parent.Find(SubPageName) is not null)
        {
            return;
        }

        GameObject? templateNav = FindInactive(scene, navItemPath);
        CConUiJournalSubPageCarousel? carousel = FindInactive(scene, carouselPath)?.GetComponent<CConUiJournalSubPageCarousel>();
        if (templateNav is null || carousel is null)
        {
            Disable(isMainMenu, $"carousel template not found at '{navItemPath}' or '{carouselPath}'");
            return;
        }

        if (templatePage.GetComponent<AConUiJournalPage_GameSettings>() is null)
        {
            Disable(isMainMenu, $"no settings page component on '{subPagePath}'");
            return;
        }

        GameObject pageGo = Object.Instantiate(templatePage, parent);
        pageGo.name = SubPageName;

        // The cloned accessibility component is replaced by ours; only the clone's copy is destroyed,
        // never the game's template component.
        AConUiJournalPage_GameSettings? clonedOriginal = pageGo.GetComponent<AConUiJournalPage_GameSettings>();
        ConUiJournalPage_Mods page = pageGo.AddComponent<ConUiJournalPage_Mods>();
        if (clonedOriginal is not null)
        {
            page.settingItemPrefab = clonedOriginal.settingItemPrefab;
            page.settingItemSubPrefab = clonedOriginal.settingItemSubPrefab;
            page.settingItemParent = clonedOriginal.settingItemParent;
            page.scrollRect = clonedOriginal.scrollRect;
            Object.Destroy(clonedOriginal);
        }

        ConLocalize_TMP? title = pageGo.GetComponentInChildren<ConLocalize_TMP>(includeInactive: true);
        if (title is not null)
        {
            page.TitleLabel = title;
            title.StringReference = new LocalizedString(
                (TableReference)SettingsKeys.DefaultTable,
                (TableEntryReference)SettingsKeys.BuildLocalizationKey(LibStrings.ModId, LibStrings.ModsPageTitle));
        }
        else
        {
            Settings.Log?.Debug($"Mods page title label not found under '{subPagePath}'; the cloned title keeps its template text.");
        }

        GameObject navGo = Object.Instantiate(templateNav, templateNav.transform.parent);
        navGo.name = NavItemName;
        CConUiJournalSubPageCarouselItem navItem = navGo.GetComponent<CConUiJournalSubPageCarouselItem>();
        if (navItem is null)
        {
            Object.Destroy(navGo);
            Disable(isMainMenu, $"no carousel item component on '{navItemPath}'");
            return;
        }

        Transform? iconChild = navGo.transform.Find(UiPaths.Nodes.CarouselItemIcon);
        Image? iconImage = iconChild?.GetComponent<Image>();
        if (iconImage is not null)
        {
            Sprite? sprite = ModIcons.CreateFallback();
            if (sprite is not null)
            {
                iconImage.sprite = sprite;
            }
        }

        navItem.linkedSubPage = page;

        CConUiJournalSubPageCarouselItem[] oldItems = carousel.items;
        var items = new CConUiJournalSubPageCarouselItem[oldItems.Length + 1];
        Array.Copy(oldItems, items, oldItems.Length);
        items[oldItems.Length] = navItem;
        carousel.items = items;

        int index = items.Length - 1;
        navItem.OnClick += () => carousel.SelectItem(index);

        if (isMainMenu)
        {
            ConUiJournalPage_Mods.MainMenuInstance = page;
        }
        else
        {
            ConUiJournalPage_Mods.JournalInstance = page;
        }
    }

    private static bool HasAnySettings()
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

    private static void Disable(bool isMainMenu, string reason)
    {
        if (isMainMenu)
        {
            _mainMenuDisabled = true;
        }
        else
        {
            _journalDisabled = true;
        }
        Settings.Log?.Warning($"Mods page disabled ({(isMainMenu ? "main menu" : "journal")}): {reason}. Vanilla settings UI is kept.");
    }

    private static GameObject? FindInactive(Scene scene, string path)
    {
        string[] parts = path.Split('/');
        Transform? current = null;
        foreach (string part in parts)
        {
            if (current is null)
            {
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    if (root.name == part)
                    {
                        current = root.transform;
                        break;
                    }
                }
            }
            else
            {
                current = current.Find(part);
            }

            if (current is null)
            {
                return null;
            }
        }
        return current?.gameObject;
    }
}
