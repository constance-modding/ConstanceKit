namespace ConstanceKit.Ui;

/// <summary>
/// Every Unity hierarchy path and scene name ConstanceKit and its mods rely on, in one place.
/// A game update that renames a node or scene should only require editing this class.
/// </summary>
internal static class UiPaths
{
    /// <summary>Scene names (matching <c>Constance.ConSceneIds</c>).</summary>
    public static class Scenes
    {
        /// <summary>The start / main-menu scene.</summary>
        public const string StartMenu = "ProdStartMenu";

        /// <summary>The in-game scene that hosts the journal panel.</summary>
        public const string Main = "ProdMainScene";
    }

    /// <summary>In-game journal hierarchy (scene <c>ProdMainScene</c>).</summary>
    public static class Journal
    {
        /// <summary>Root of the journal panel.</summary>
        public const string PanelRoot = "UI/ui_Panel_Journal";

        /// <summary>The journal content container that hosts the pages.</summary>
        public const string Content = "UI/ui_Panel_Journal/Journal/JournalContent";

        /// <summary>The settings page that hosts the sub-page carousel.</summary>
        public const string SettingsPage = "UI/ui_Panel_Journal/Journal/JournalContent/Page_Settings";

        /// <summary>Template sub-page to clone for a new settings sub-page.</summary>
        public const string SettingsSubPageTemplate = "UI/ui_Panel_Journal/Journal/JournalContent/Page_Settings/SubPage_Accessibility";

        /// <summary>The settings sub-page carousel.</summary>
        public const string Carousel = "UI/ui_Panel_Journal/Journal/JournalContent/Page_Settings/DiaryCarousel";

        /// <summary>Template carousel navigation button to clone for a new entry.</summary>
        public const string NavItemTemplate = "UI/ui_Panel_Journal/Journal/JournalContent/Page_Settings/DiaryCarousel/navItem_Accessibility";
    }

    /// <summary>Main-menu settings hierarchy (scene <c>ProdStartMenu</c>).</summary>
    public static class MainMenu
    {
        /// <summary>Root of the main-menu settings panel.</summary>
        public const string SettingsRoot = "UI/Menu_Settings/Menu_Settings";

        /// <summary>Template sub-page to clone for a new settings sub-page.</summary>
        public const string SettingsSubPageTemplate = "UI/Menu_Settings/Menu_Settings/SubPage_Accessibility";

        /// <summary>The settings sub-page carousel.</summary>
        public const string Carousel = "UI/Menu_Settings/Menu_Settings/DiaryCarousel";

        /// <summary>Template carousel navigation button to clone for a new entry.</summary>
        public const string NavItemTemplate = "UI/Menu_Settings/Menu_Settings/DiaryCarousel/navItem_Accessibility";
    }

    /// <summary>Well-known child node names used when cloning templates.</summary>
    public static class Nodes
    {
        /// <summary>The icon child of a carousel navigation item.</summary>
        public const string CarouselItemIcon = "img_Item";

        /// <summary>Prefix used when naming a cloned sub-page.</summary>
        public const string SubPagePrefix = "SubPage_";

        /// <summary>Prefix used when naming a cloned carousel navigation button.</summary>
        public const string NavItemPrefix = "navItem_";
    }
}