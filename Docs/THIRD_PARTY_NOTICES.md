# Third Party Notices / Software Bill of Materials

Status: IN PROGRESS · Last updated 2026-11-30 (M0) · Source of truth: `Packages/manifest.json` + `Packages/packages-lock.json`

Licenses below are taken from each package's own LICENSE file in `Library/PackageCache` or the editor's built-in packages, read on 2026-11-30. "Ships in player" means the package's runtime code can end up in the Android build. Editor-only tools do not ship.

## Unity packages (project dependencies)

| Package | Version | Source | Direct? | License (per package LICENSE header) | Ships in player? |
|---|---|---|---|---|---|
| com.unity.render-pipelines.universal | 17.3.0 | builtin | direct | Unity Companion License | Yes |
| com.unity.render-pipelines.core | 17.3.0 | builtin | dep | Unity Companion License | Yes |
| com.unity.render-pipelines.universal-config | 17.0.3 | builtin | dep | Unity Companion License | Yes |
| com.unity.shadergraph | 17.3.0 | builtin | dep | Unity Companion License | Shaders only |
| com.unity.inputsystem | 1.20.1 | registry | direct | Unity Companion License | Yes |
| com.unity.ugui | 2.0.0 | builtin | direct | Unity Companion License (uGUI + TextMeshPro) | Yes |
| com.unity.timeline | 1.8.13 | registry | direct | Unity Companion License | Yes (when used) |
| com.unity.test-framework | 1.6.0 | builtin | direct | Unity Companion License | No (tests) |
| com.unity.test-framework.performance | 3.7.0 | registry | dep | Unity Companion License | No |
| com.unity.ext.nunit | 2.0.5 | builtin | dep | Unity Package Distribution License (custom NUnit) | No |
| com.unity.probuilder | 6.1.4 | registry | direct | Unity Companion License | Greybox meshes only (to be baked/replaced) |
| com.unity.mobile.android-logcat | 1.4.7 | registry | direct | Unity Companion License | No (editor tool) |
| com.unity.nuget.newtonsoft-json | 3.2.2 | registry | dep (of MCP for Unity) | Unity Companion License (Newtonsoft.Json repackage) | Not referenced by game code |
| com.unity.burst | 1.8.31 | registry | dep | Unity Companion License (source) | Possibly (dependency of collections) |
| com.unity.collections | 2.7.1 | registry | dep | Unity Companion License | Possibly |
| com.unity.mathematics | 1.3.3 | registry | dep | Unity Companion License | Possibly |
| com.unity.nuget.mono-cecil | 1.11.6 | registry | dep | Unity Companion License | No |
| com.unity.searcher | 4.9.5 | registry | dep | Unity Companion Package License v1.0 | No |
| com.unity.settings-manager | 2.1.1 | registry | dep | Unity Companion License | No |
| com.unity.ide.rider | 3.1.0 | registry | direct (template) | MIT | No |
| com.unity.ide.visualstudio | 2.0.26 | registry | direct (template) | MIT-style (Visual Studio Editor) | No |
| com.unity.modules.* | 1.0.0 | builtin | direct | Unity engine modules | Per module |

Removed 2026-11-30 (D-19): com.unity.visualscripting, com.unity.collab-proxy, com.unity.ai.navigation, com.unity.multiplayer.center.

## Developer tools (not shipped in the game)

| Tool | Version | License | Evidence |
|---|---|---|---|
| MCP for Unity (`com.coplaydev.unity-mcp`) | 10.3.0, git tag `v10.3.0` = commit `aa5fc638d623` | MIT (repository license, GitHub API `spdx_id: MIT`) | Editor-only package; telemetry disabled |
| mcpforunityserver (PyPI) | 10.3.0 (`mcp-for-unity-server` 3.4.11 at runtime) | MIT (`Server/pyproject.toml`) | Run via `uvx` by the MCP client; telemetry disabled by env var |
| git-lfs | 3.8.1 | MIT | Official GitHub release; SHA-256 verified |
| Unity Editor | 6000.3.29f1 | Unity license (owner's entitlement) | — |

## Fonts, audio, art
None imported yet. Every future asset needs a row in `ASSET_REGISTER.csv` with source, license and evidence. The concept PNGs under `Docs/WildSummit/references/` are reference material only, not shipped assets (owner to confirm rights: D-21).
