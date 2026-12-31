# Trader 2.0 — Knarr Custom Trader Mod

Valheim custom trader NPC (Knarr) with store UI, animations, shader replacement, and config sync.

---

## Unity MCP Integration

The Unity Editor project lives at `Unity6 Project/`. When MCP is available (server name: `unity-mcp`), use it to:

- Inspect the Animator Controller at `Assets/Prefab_Instance/FatTroll/Knarr_Refactor_Controller.controller`
- Verify clip assignments and AnyState transitions
- Build asset bundles via menu items
- Check console for errors after reimport

### MCP Workflow
```
1. mcpforunity://editor/state        → confirm ready
2. find_gameobjects / resources      → inspect prefab state
3. read_console                      → check for errors
4. manage_camera(screenshot)         → visual verification
```

---

## Architecture

### Two Knarr Scripts (Same NPC, Different Contexts)

| Script | Location | Compiled Into |
|--------|----------|---------------|
| `Knarr.cs` | `Unity6 Project/Assets/Scripts/` | Asset bundle (runs on prefab) |
| `NewTrader.cs` | `Trader2.0/MonoScripts/` | Trader20.dll (BepInEx plugin) |

Both implement `Hoverable, Interactable`. `Knarr.cs` is the authoritative version — it handles animation, head tracking, greet/goodbye, and all NPC behavior. `NewTrader.cs` is a fallback/legacy path that delegates animation to Knarr.

### Key MonoScripts in DLL

| File | Role |
|------|------|
| `OdinStore.cs` | Store UI panel, buy/sell logic, cursor management |
| `NewTrader.cs` | Legacy trader behavior, delegates to Knarr |
| `Patches.cs` | Harmony patches for game integration |
| `Utilities.cs` | Connection state detection, helpers |
| `GUIShaderSwapper.cs` | Runtime shader fix for UI materials |
| `ShaderReplacerNew.cs` | Creature shader replacement at load |

---

## Animator Controller

**File:** `Unity6 Project/Assets/Prefab_Instance/FatTroll/Knarr_Refactor_Controller.controller`
**FBX:** `Assets/Prefab_Instance/FatTroll/Meshes/FatTroll.fbx` (GUID: `144517c9c2cc68940844445e252402d1`)

### Parameters
| Name | Type | Purpose |
|------|------|---------|
| Blend | Float | 0=idle, 1=standing (player nearby) |
| Talk | Trigger | Random talk, trade start |
| Greet | Trigger | Greet/goodbye when player enters/leaves range |
| Sell | Trigger | Emote when player buys from trader |
| Buy | Trigger | Emote when player sells to trader |

### States & Clips
| State | FBX Clip ID | Animation |
|-------|-------------|-----------|
| Idle (Blend Tree) | 7400066 (Idle01), 7400072 (Idle02), 7400068 (Stand) | 1D blend on `Blend` param |
| Talk | 7400046 | Talk |
| Talk01 | 7400054 | Talk01 |
| Talk02 | 7400056 | Talk02 |
| Talk03 | 7400058 | Talk03 |
| Talk04 | 7400060 | Talk04 |
| Emote | 7400040 | Emote (Sell trigger target) |
| Emote3 | 7400048 | Emote03 (Buy trigger target) |
| Emote4 | 7400050 | Emote04 |

### AnyState Transitions
| Trigger | Target State | Use Case |
|---------|-------------|----------|
| Talk | Talk | Random talk, trade start dialog |
| Greet | Talk | Player enters/leaves range |
| Sell | Emote | Player buys item (emote reaction) |
| Buy | Emote3 | Player sells item (emote reaction) |

---

## Animation Trigger Flow

```
Player walks up     → Knarr.LateUpdate: Blend=1, "Greet" trigger → Talk anim
Player trades       → Knarr.Interact: "Talk" trigger → Talk anim
Player buys item    → OdinStore.BuyButtonAction → Knarr.OnSold() → "Sell" trigger → Emote anim
Player sells item   → OdinStore.OnBuyItem → Knarr.OnBought() → "Buy" trigger → Emote3 anim
Random talk timer   → Knarr.RandomTalk: "Talk" trigger → Talk anim
Player walks away   → Knarr.LateUpdate: Blend=0, "Greet" trigger → Talk anim (goodbye)
```

---

## Build & Deploy

```powershell
# Build DLL
cd "c:\Users\zarboz\Desktop\valhoom\Trader_2.0\Trader2.0"
dotnet build -c Release
# Output: bin\Release\net48\Trader20.dll

# Asset bundle is built in Unity Editor (menu or script)
# Output: Unity6 Project/Assets/AssetBundles/traderbundle
# Embedded into DLL via csproj: <EmbeddedResource Include="..\Unity6 Project\Assets\AssetBundles\traderbundle">
```

### Deploy Files
```
Trader20.dll       → BepInEx\plugins\
traderbundle       → BepInEx\plugins\
trader_config.yaml → BepInEx\config\
```

---

## Head Tracking

Weight-based blending in `Knarr.LateUpdate`:
- Smoothly interpolates `m_lookAtWeight` toward 1 (player near) or 0 (no player)
- Reads animator's current bone pose AFTER animation, then Slerps toward look target
- Clamped to 90 degrees max rotation to prevent neck-breaking
- No jiggle because we blend FROM the animation pose, not fighting it

---

## Store UI (OdinStore)

- `IsActive()` returns true when store panel is visible
- Both `Knarr.GetHoverText()` and `NewTrader.GetHoverText()` return `""` when store is active (prevents hover text blocking clicks)
- Cursor unlocked via `StoreGui.instance.m_hiddenFrames` trick
- Buy/sell callbacks notify NPC for emote triggers

---

## Known Issues / Testing Needed

- Verify emotes play on buy/sell in-game
- Verify idle blend tree transitions (Blend 0→1 on approach, 1→0 on leave)
- Verify Talk animations fire on greet/random talk
- Shader replacement at runtime (`Custom/Creature` lookup)
- GUIShaderSwapper `litpanel` material search
- Store inventory population from `trader_config.yaml`

---

## Version Info
- **Valheim**: 0.221.12 (Unity 6000.0.61)
- **BepInEx**: 5.4.23.3
- **Unity Editor**: 6000.0.61
- **.NET**: Framework 4.8 (net48)
- **Harmony**: via 0Harmony.dll (BepInEx bundled)
