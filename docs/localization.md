# Localization

Every mod ships French and English strings. ConstanceKit gives you a small string table with
an English fallback, optional JSON files, and automatic re-injection when the player changes
the game language.

## Registering strings in code

```csharp
using ConstanceKit;

private static readonly LangTable Lang = new("your.id.yourmod");

public void Awake()
{
    Lang.Add("greeting", "Bonjour !", "Hello!");       // key, French, English
    Localization.Register(Lang);

    string hello = Localization.Get("your.id.yourmod", "greeting");
}
```

- `Lang.Add(key, french, english)` registers both translations at once.
- `Lang.Set(key, value, languageCode)` registers or replaces a single language.
- `Localization.Get(modId, key)` resolves the current game language, falls back to English,
  then to the key itself.
- Keys are automatically namespaced with the mod id, so mods never collide.

## Loading `lang/*.json` files

Put translation files in your mod folder (`<game>/BepInEx/plugins/<id>/lang/`):

```
lang/
  fr.json    { "greeting": "Bonjour !" }
  en.json    { "greeting": "Hello!" }
```

Each file is a flat JSON object mapping keys to translations. Load them at startup:

```csharp
Lang.TryLoadFolder(Path.Combine(BepInEx.Paths.PluginPath, "your.id.yourmod"));
```

Malformed files are skipped (a warning is not raised per file; the load count reflects what
was actually read). Code-registered strings and file-loaded strings merge; `Set`/`Add` calls
after loading win.

## Language changes

Entries are injected into the game's shared "UI" string table under namespaced keys
(`<modId>.<key>`), which is the approach proven by earlier Constance mods: Unity cannot create
physical string tables at runtime reliably. ConstanceKit re-injects your entries whenever the
selected language changes, so a language switch in the game menu picks up new strings without
a restart.

## Library strings

ConstanceKit's own strings (the journal "Mods" page, version and compatibility labels) live in
`ConstanceKit.LibStrings` and are registered automatically. Use them in UI code that should
match the library's wording:

```csharp
string modsTitle = Localization.Get(LibStrings.ModId, LibStrings.ModsPageTitle);
```
