# Getting started

ConstanceKit is a BepInEx 5 library for Constance mods. It gives you a plugin base, per-mod
logging, game events, localization and manifest handling, so every mod starts from the same
foundation.

## 1. Project setup

Create a `netstandard2.1` class library and reference ConstanceKit with `ExcludeAssets="runtime"`
(the mod manager installs the library, your mod must never ship its DLL):

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>netstandard2.1</TargetFramework>
    <LangVersion>latest</LangVersion>
    <Nullable>enable</Nullable>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="ConstanceKit" Version="0.1.*" ExcludeAssets="runtime" />
    <PackageReference Include="BepInEx.Core" Version="5.4.*" ExcludeAssets="runtime" />
  </ItemGroup>
</Project>
```

The ConstanceKit package ships `buildTransitive/ConstanceKit.targets`, which wires the game
references automatically: when `$(ConstancePath)` points at a local game install (neutral default
`$(MSBuildProgramFiles32)\Steam\steamapps\common\Constance`), the managed assemblies are referenced
directly. Override the path with `-p:ConstancePath=...` or a property in your project. The shipped
targets never add a package dependency, so a CI build without a local game still restores. To build
in CI (or anywhere without the game installed), add the reference package yourself:

```xml
<PackageReference Include="Constance.GameLibs" Version="1.1.3" ExcludeAssets="runtime" PrivateAssets="all" />
```

The direct game references are marked `Publicize="true"`; to consume them you must also reference
`BepInEx.AssemblyPublicizer.MSBuild` (`Version="0.4.*"`, `PrivateAssets="all"`), otherwise internal
game members stay inaccessible.

Declare the dependency on the library so BepInEx loads ConstanceKit first:

```csharp
[BepInPlugin("your.id.yourmod", "Your Mod", "1.0.0")]
[BepInDependency(ConstanceKit.Core.ConstanceKitPlugin.Guid)]
public sealed class YourModPlugin : BaseUnityPlugin
{
    // ...
}
```

## 2. Manifest

Every published mod carries a `manifest.json` at its repository root (the mod-db format):

```json
{
  "id": "your.id.yourmod",
  "name": "Your Mod",
  "author": "your-name",
  "version": "1.0.0",
  "description": "Short description shown in the manager.",
  "gameVersion": ">=1.0.0",
  "dependencies": {
    "constance-modding.constancekit": "^0.1.0"
  },
  "conflicts": [],
  "repo": "https://github.com/you/your-mod"
}
```

- `id`, `name`, `author`, `version` are required. `version` is strict SemVer 2.0.
- `gameVersion` is an npm-style SemVer range; mods outside the range are greyed in the manager.
- `dependencies` maps mod ids to version ranges; the manager resolves them before install.

## 3. Install layout

Installed mods live in `<game>/BepInEx/plugins/<id>/`:

```
<id>/
  manifest.json
  icon.png            (optional, shown in the manager)
  plugins/
    YourMod.dll
  lang/               (optional, FR/EN string files, see docs/localization.md)
    fr.json
    en.json
```

ConstanceKit reads every `manifest.json` at startup, flags mods whose `gameVersion` range does
not match the running game (`Application.version`), and logs a warning for them. A mod without a
manifest still works but is not listed with metadata.

## 4. Lifecycle and logging

```csharp
using ConstanceKit.Core;

// Your own log source:
ModLog log = ModLog.For("your.id.yourmod");

Lifecycle.GameReady += () => log.Info("Game is ready.");
Lifecycle.MainMenuLoaded += OnMainMenu;
Lifecycle.SceneLoaded += name => log.Debug($"Scene loaded: {name}");

// Safe game access (never throws in menus):
IConSceneRegistry? registry = Game.SceneRegistry;
IConPlayerEntity? player = Game.Player;
```

With no mod registered, ConstanceKit changes nothing: the game behaves exactly like vanilla.

## 5. Building and releasing locally

A Debug build with a local game install copies your DLL and manifest to the game's plugins
folder automatically, provided your project sets:

```xml
<ConstanceModId>your.id.yourmod</ConstanceModId>
<ConstanceManifestPath>$(MSBuildThisFileDirectory)manifest.json</ConstanceManifestPath>
```

For releases, copy the structure of `examples/HelloMod` and use the org reusable workflow
(`constance-modding/.github/.github/workflows/package-mod.yml@v1`) on a `v*` tag.
