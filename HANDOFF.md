# Trader 2.0 Handoff Guide

Custom trader NPC mod for Valheim. Adds "Knarr" — a troll merchant with a store UI, animated greetings, head tracking, and server-synced inventory configured via YAML. Targets Valheim 0.221.12 on Unity 6.

---

## Prerequisites

| Tool | Version | Notes |
|------|---------|-------|
| Valheim | 0.221.12 | Steam install at default path |
| BepInEx | 5.4.23.3 | BepInExPack Valheim 5.4.2333 |
| .NET SDK | 4.8 targeting pack | SDK-style csproj with `net48` |
| Unity Editor | 6000.0.61 | Only needed for asset bundle changes |
| Odin Inspector | In repo under `Unity6 Project/Assets/Plugins/Sirenix/` | Commercial Unity plugin, already committed |

**Valheim must be installed** — the csproj references DLLs directly from `C:\Program Files (x86)\Steam\steamapps\common\Valheim\`. If your install path differs, set the `GamePath` MSBuild property.

**ConfigSync submodule** — after cloning, run:
```
git submodule update --init
```
If `ConfigSync/` is empty, the build will fail looking for `ConfigSyncAPI.csproj`.

---

## Build

### DLL (the mod)
```powershell
cd Trader2.0
dotnet build -c Release
```
Output: `bin\Release\net48\Trader20.dll` (ILRepack merges YamlDotNet, ConfigSyncAPI, and Sirenix into one DLL).

### Asset Bundle (only if you change prefabs/UI)
1. Open `Unity6 Project/` in Unity 6000.0.61
2. Menu: `Assets > Build AssetBundles` (or use `BuildAndDeployTrader` editor script)
3. Output: `Unity6 Project/Assets/AssetBundles/traderbundle`

The bundle is embedded into the DLL via `<EmbeddedResource>` in the csproj — rebuild the DLL after rebuilding the bundle.

---

## Deploy

Copy these to `<Valheim>/BepInEx/plugins/`:
- `Trader20.dll` (the merged DLL — this is the only required file)

Copy to `<Valheim>/BepInEx/config/`:
- `trader_config.yaml` (store inventory — created empty on first run if missing)

A sample `trader_config.yaml` is in `Thunderstore_Release/config/`.

**That's it.** The asset bundle is embedded in the DLL. No separate `traderbundle` file needed at deploy time.

---

## Project Structure

```
Trader_2.0/
├── Trader2.0/                    C# mod source (compiles to Trader20.dll)
│   ├── ModCore.cs                Plugin entry point, config, YAML watcher
│   ├── Patches.cs                Harmony patches (ObjectDB, StoreGui, RPCs)
│   ├── Utilities.cs              Connection state detection
│   ├── KnarrPrefabConfig.cs      Compile-time switch: Knarr vs Knarr_Refactor
│   ├── ILRepack.targets          Merge rules for the final DLL
│   └── MonoScripts/
│       ├── OdinStore.cs          Store UI: buy/sell panel, inventory management
│       ├── NewTrader.cs          Legacy NPC behavior (fallback to Knarr.cs)
│       ├── GUIShaderSwapper.cs   Runtime material fix for UI panels
│       ├── KnarrSceneBuilder.cs  Spawns decorative props around Knarr_Refactor
│       └── (linked from Unity6 Project/Assets/Scripts/ via csproj)
│
├── Unity6 Project/               Unity editor project
│   ├── Assets/Scripts/
│   │   ├── Knarr.cs              THE authoritative NPC script (animation, head tracking, greet/goodbye)
│   │   ├── OdinStore.cs          Store UI (same code, compiled into bundle AND DLL)
│   │   ├── HeadRotationLimiter.cs  Smooth head-look clamped to 90 degrees
│   │   ├── KnarrBuildConfig.cs   ScriptableObject for editor build settings
│   │   └── ShaderReplacerNew.cs  Creature shader replacement at bundle load
│   ├── Assets/Prefab_Instance/
│   │   ├── FatTroll/             Knarr mesh, animators, materials
│   │   │   ├── Knarr_Refactor.prefab
│   │   │   ├── Knarr_Refactor_Controller.controller
│   │   │   └── Meshes/FatTroll.fbx
│   │   └── SalesPanel/           Store UI prefabs (CustomTrader, ItemElement, Tooltip)
│   └── Assets/AssetBundles/traderbundle
│
├── ConfigSync/                   Git submodule — server-to-client config sync library
├── Thunderstore_Release/         Thunderstore package files (manifest, README, toml)
└── CLAUDE.md                     Detailed architecture docs (read this too)
```

---

## Architecture: The Two Knarr Scripts

This is the most important thing to understand.

**`Knarr.cs`** (in `Unity6 Project/Assets/Scripts/`) is the real NPC brain. It lives on the prefab in the asset bundle and handles:
- Animation blend tree (Idle/Stand via `Blend` parameter)
- Head tracking with weight-based Slerp interpolation
- Greet/goodbye triggers when players enter/leave range
- Random talk timers
- Buy/sell emote triggers (`OnSold()`, `OnBought()`)

**`NewTrader.cs`** (in `Trader2.0/MonoScripts/`) is a legacy fallback. It implements `Hoverable` and `Interactable` so the game recognizes it as an NPC, but its `LateUpdate` was removed — Knarr.cs handles all that now. NewTrader still:
- Opens the store on interact
- Has `RandomTalk()` for the original `Knarr` prefab path
- Provides `GetHoverText()` / `GetHoverName()`

**Which prefab loads?** Controlled by `KnarrPrefabConfig.cs`:
- **Both Debug and Release** currently define `USE_KNARR_REFACTOR` → loads `Knarr_Refactor` prefab
- To switch back to the legacy `Knarr` prefab, remove `USE_KNARR_REFACTOR` from the csproj `<DefineConstants>`

**`KnarrSceneBuilder.cs`** only runs for `Knarr_Refactor`. It patches `ZNetScene.Awake` and `ZNetView.Awake` to:
1. Populate spawn slot lists on the prefab with Valheim props (wagons, chests, fires, etc.)
2. Instantiate those props as visual-only decorations when Knarr spawns in-world (strips ZNetView and gameplay components)

---

## Config Sync Flow

1. Server reads `trader_config.yaml` on startup and whenever the file changes (FileSystemWatcher, debounced 500ms)
2. `TraderConfig` is a `CustomSyncedValue<Dictionary<string, TraderItem>>` from ConfigSync
3. ConfigSync pushes the value to all clients on connect and on change
4. `OnValChangUpdateStore()` fires on value change → repopulates `OdinStore._storeInventory`
5. Clients ignore local YAML file changes (source-of-truth check in `ReadYamlConfigFile()`)

---

## v1.0.0 Changes (What Was Done)

- **Full Unity 6 rebuild** — asset bundle, prefabs, shaders all targeting Unity 6000.0.61
- **Knarr_Refactor prefab** with new animator controller (Blend/Talk/Greet/Sell/Buy params)
- **Head tracking** via HeadRotationLimiter with weight-based Slerp, clamped to 90 degrees
- **Store UI overhaul** — Norse font auto-applied, canvas-aware show/hide, works with both Knarr types
- **GUIShaderSwapper** falls back to default Canvas material when `litpanel` missing
- **NewTrader simplified** — LateUpdate removed, Knarr.cs is authoritative for animation
- **YAML reload hardened** — debounce, empty-file guard, source-of-truth check, detailed logging
- **Console commands** added: `findknarr`, `removeknarr`, `dumpobjectlist` (admin-only)
- **ILRepack** now merges Sirenix assemblies (Odin Inspector attributes + serialization)
- **Shuffle animations** added (Knarr_Shuffle_Left/Right FBX)
- **Thunderstore** bumped to v1.0.0 with updated BepInEx dependency

---

## What Still Needs Testing

These are known unknowns — the code compiles and the logic looks correct, but none have been verified in-game:

1. **Emote animations on buy/sell** — do `Sell` and `Buy` triggers fire the correct Emote/Emote3 states?
2. **Idle blend tree** — does `Blend` 0→1 on player approach and 1→0 on leave work smoothly?
3. **Head tracking** — does the Slerp look natural? Does it snap or jitter?
4. **Shader replacement** — `ShaderReplacerNew` looks for `Custom/Creature` at runtime; if Valheim renamed or removed it, Knarr will be pink
5. **GUIShaderSwapper** — the `litpanel` material search may fail (falls back to default Canvas material now, but verify UI looks correct)
6. **Store inventory** — does `trader_config.yaml` populate correctly? Does the store show items?
7. **KnarrSceneBuilder props** — do the decorative objects (wagon, chests, fire, etc.) spawn around Knarr and look right?
8. **Multiplayer** — does config sync push items to clients? Do RPCs work for `findknarr`/`removeknarr`?
9. **Knarr_Refactor vs Knarr** — test both prefab paths if you plan to ship the legacy one

**How to test:** Launch Valheim with BepInEx, spawn Knarr via console (`spawn Knarr_Refactor` or `spawn Knarr`), approach, interact, buy/sell, walk away. Watch `Player.log` for `[Trader]` and `[KnarrSceneBuilder]` prefixed lines.

---

## Console Commands

| Command | Access | What It Does |
|---------|--------|-------------|
| `findknarr` | Admin | Finds all Knarr/Knarr_Refactor ZDOs and pins them on the map |
| `removeknarr` | Admin | Destroys all Knarr/Knarr_Refactor instances in the world |
| `dumpobjectlist` | Admin | Writes all loaded items to a YAML file in `BepInEx/config/` |

---

## Gotchas

**The csproj has duplicate Sirenix references.** Lines 66-77 and 146-162 both reference Sirenix DLLs. The second set (with `<Private>true</Private>`) wins and gets ILRepacked. The first set is harmless but confusing — clean it up if it bothers you.

**Scripts are linked, not copied.** The csproj uses `<Compile Include="..\..\Unity6 Project\Assets\Scripts\Knarr.cs">` to compile Unity scripts into the DLL. If you edit `Knarr.cs` in the Unity project, the DLL build picks it up automatically. But the **asset bundle has its own compiled copy** — after editing scripts that live on prefabs, you must rebuild both the bundle and the DLL.

**OdinStore exists in two places.** `Trader2.0/MonoScripts/OdinStore.cs` is the DLL version. `Unity6 Project/Assets/Scripts/OdinStore.cs` is the bundle version. They share most logic but can drift. The DLL version is what actually runs at runtime (the bundle version is for Unity editor preview).

**The traderbundle is embedded.** It's in the DLL as an embedded resource, extracted at runtime by `ModCore.cs`. You don't deploy it separately. If you're debugging bundle issues, check `Utilities.LoadAssets()`.

**ConfigSync is a submodule.** If `ConfigSync/` is empty after clone, run `git submodule update --init`. The build will fail with a missing project reference otherwise.

**BepInEx publicizer.** The csproj uses `BepInEx.AssemblyPublicizer.MSBuild` to access private fields in Valheim assemblies. This is normal for Valheim modding but means your IDE may show warnings about accessing private members.

**KnarrSceneBuilder uses heavy reflection.** It interacts with the Knarr component via `AccessTools` because the type is compiled into the asset bundle, not the DLL. If you change field names in `Knarr.cs`, update the string literals in `KnarrSceneBuilder.cs` to match.

---

## Log Watching

```powershell
# Tail the log
Get-Content "$env:LOCALAPPDATA\..\LocalLow\IronGate\Valheim\Player.log" -Wait -Tail 50

# Search for mod output
Select-String -Path "$env:LOCALAPPDATA\..\LocalLow\IronGate\Valheim\Player.log" -Pattern "\[Trader\]|\[OdinStore\]|\[KnarrSceneBuilder\]|\[KnarrPrefabConfig\]|ShaderReplacer|GUIShaderSwapper"
```

---

## Thunderstore Release

The `Thunderstore_Release/` folder is set up for publishing:
- `manifest.json` — v1.0.0, depends on `denikson-BepInExPack_Valheim-5.4.2333`
- `thunderstore.toml` — build config
- `plugins/Trader2.0/Trader20.dll` — the built DLL (may be stale, rebuild before publishing)
- `config/trader_config.yaml` — sample config
- `README.md` — Thunderstore page content with changelog

To publish: build the DLL, copy it to `Thunderstore_Release/plugins/Trader2.0/`, then use `tcli` or zip and upload manually.
