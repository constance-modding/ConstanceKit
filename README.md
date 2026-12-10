# ConstanceKit

Shared library for Constance mods: BepInEx 5 plugin base with lifecycle hooks, per-mod logging,
game events (signals and a unified damage event), per-mod FR/EN localization, mod manifest
reading with SemVer game-version compatibility checks, and a single source of truth for UI
hierarchy paths.

- **Game**: Constance (Unity 6000.3.23f1, Mono), BepInEx 5.
- **Target**: netstandard2.1, consumed as the `ConstanceKit` NuGet package (LGPL-3.0-only).
- **Mod id / GUID**: `constance-modding.constancekit`.

## Repository layout

```
ConstanceKit/
  src/ConstanceKit/          the library (Core, Events, Localization, Manifests, Ui)
  tests/ConstanceKit.Tests/  pure-logic unit tests (net10.0, xUnit, linked sources)
  examples/HelloMod/         smallest possible mod (one localized string, one damage handler)
  docs/                      modder guide (Markdown)
  build/                     shared MSBuild logic (game references, local deploy)
  manifest.json              mod manifest (mod-db format)
```

## Building

Requires the .NET SDK 10.0.301+ and, for local builds, a Constance install at
`B:\SteamLibrary\steamapps\common\Constance` (override with `-p:ConstancePath=...`). When the
game is not present locally, builds fall back to the private `Constance.GameLibs` reference
package (used by CI).

```powershell
dotnet build ConstanceKit.slnx            # Debug (also deploys to the local game)
dotnet test tests/ConstanceKit.Tests      # pure-logic tests
dotnet pack src/ConstanceKit -c Release -o ../_feed
```

Debug builds automatically deploy the built DLL and manifest to
`<game>/BepInEx/plugins/<mod-id>/` using the standard installed-mod layout.

## For modders

See [docs/getting-started.md](docs/getting-started.md), [docs/events.md](docs/events.md) and
[docs/localization.md](docs/localization.md). The `examples/HelloMod` project is the smallest
working reference.

## Releasing

Tag `v<version>` on `main`. The release workflow checks that the tag, `manifest.json` and
`Directory.Build.props` agree, packages the mod zip and the NuGet package, publishes a GitHub
release, pushes to GitHub Packages (and nuget.org when `NUGET_API_KEY` is set) and notifies
mod-db.

## License

LGPL-3.0-only. See [LICENSE](LICENSE).
