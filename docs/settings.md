# Mod settings

ConstanceKit exposes your mod's options on the game's journal "Mods" page (and the main-menu
settings screen), persisted by the game itself under `gameSettings.mods.<modId>.<Property>`.

## 1. Declare a settings class

Mark a static class with `[ModSettings]` and its static properties with `[Setting]`. Category and
label are localization keys resolved through the table you register with `Localization.Register`:

```csharp
[ModSettings("your.id.yourmod")]
public static class YourSettings
{
    [Setting("category.combat", "setting.difficulty")]
    public static Difficulty Difficulty { get; set; } = Difficulty.Normal;

    [Setting("category.combat", "setting.greeting")]
    public static bool GreetOnHit { get; set; } = true;
}
```

Supported property types:

| Type | Options |
|---|---|
| `bool` | On / Off |
| `bool?` | On / Default / Off (Default writes `null` to the property) |
| `enum` | one option per member; `[EnumValue("key")]` on a member gives it a localized label |
| `float`, `int`, `float?` + `[Slider]` | stepped options between min and max |

`[Slider(min, max, step)]` builds discrete options `min + i * step`. `AllowDefault` (nullable types
only) prepends a "Default" option that writes `null` to the property:

```csharp
[Slider(0f, 10f, 0.1f, AllowDefault = true)]
public static float? TakenMultiplier { get; set; }
```

Values are written into the property when the user changes the option. The persisted value is the
selected option **index**, so changing min, step or the enum member order in a mod update remaps
saved values; append enum members only, and keep slider min/step stable across updates.

## 2. Register it

Call `Settings.Register` from your plugin's `Awake` (after `Localization.Register`, so labels
resolve). The optional icon file name is the **mod's own** icon, shown on its row in the journal
"Mods" list; it is resolved in the mod folder in this order: `<folder>/<icon>`,
`<folder>/assets/<icon>`, `<folder>/assets/icons/<icon>`:

```csharp
public void Awake()
{
    Localization.Register(Lang);
    Settings.Register(typeof(YourSettings), icon: "difficulty.png");
}
```

The library's "Mods" carousel entry always uses a ConstanceKit-owned icon, never a mod's.

Registering marks the mod as having settings: only mods with settings appear in the journal "Mods"
list, and the carousel entry is not added at all when no mod has settings (the game stays vanilla).

## 3. React to changes

`Settings.SettingChanged` fires after the game UI writes a new value:

```csharp
Settings.SettingChanged += args =>
{
    if (args.ModId == "your.id.yourmod" && args.PropertyName == nameof(YourSettings.GreetOnHit))
    {
        // args.Value is the new value (null for a "Default" option).
    }
};
```

## 4. Localization

Category, label, enum member and "Default" keys are looked up in the game's shared "UI" string
table under namespaced keys (`<modId>.<key>`), the same scheme as `Localization.Get`. Register your
FR/EN table as usual; no extra work is needed for the settings UI.

## 5. Details on the Mods page

- The journal "Mods" page lists every mod with settings (name, version, icon). Mods whose declared
  game-version range does not match the running game are greyed out and cannot be opened.
- Opening a mod shows its settings grouped by category, in declaration order.
- Back (keyboard or gamepad) returns from a mod's details to the mod list instead of closing the
  page.
- The main menu shows the same "Mods" entry with the same behavior.