# Knarr Build Configuration Guide

## Quick Setup

### 1. Open the Build Config Window
Go to: **Tools → Trader 2.0 → Knarr Build Config**

### 2. Select Your Prefab
Two big buttons at the top:
- **Use Original Knarr** - Old prefab with NewTrader component
- **Use Refactored Knarr** - New prefab with Knarr component (fancy Odin UI)

Click one to activate it (turns green when selected).

### 3. Build
Click the big blue **"Build AssetBundles Now"** button at the bottom.

## Testing Workflow

### Test the REFACTORED version:
1. Open build config window
2. Click **"Use Refactored Knarr"**
3. Click **"Build AssetBundles Now"**
4. Install the mod in Valheim
5. Test in-game

### Switch back to ORIGINAL if needed:
1. Open build config window
2. Click **"Use Original Knarr"**
3. Rebuild

## What Gets Built

The selected prefab is used when Unity builds the AssetBundles.

**Original Knarr:**
- Path: `Assets/Prefab_Instance/FatTroll/Knarr.prefab`
- Component: `NewTrader`
- No fancy UI, no scene builder

**Refactored Knarr:**
- Path: `Assets/Prefab_Instance/FatTroll/Knarr_Refactor.prefab`
- Component: `Knarr`
- Has Odin Inspector UI with tabs, groups, buttons
- Has scene building system with debug gizmos
- Runtime behavior identical to original

## Build Output

AssetBundles are saved to: `Assets/AssetBundles/`

Look for console logs:
```
[BuildAssetBundles] Building with REFACTORED Knarr: Knarr_Refactor
[BuildAssetBundles] Build complete! Output: Assets/AssetBundles
```

## Troubleshooting

**Config window is empty?**
- Click the "Reload" button
- Config auto-creates at `Assets/Resources/KnarrBuildConfig.asset`

**Build uses wrong prefab?**
- Check the config window shows the correct green button
- The config saves automatically when you click a button

**Want to manually inspect?**
- Select `Assets/Resources/KnarrBuildConfig.asset` in Project view
- The Inspector shows the currently selected prefab

## Files Created

```
Assets/
├── Resources/
│   └── KnarrBuildConfig.asset          # The config (auto-created)
├── Scripts/
│   └── KnarrBuildConfig.cs              # Config script
└── Editor/
    ├── KnarrBuildConfigEditor.cs        # Build config window
    └── BuildAssetBundles.cs              # Updated build script
```

## Important Notes

- The config persists between Unity sessions
- You can have multiple configs if needed (just load different ones)
- The "Use Refactored Version" checkbox updates automatically based on prefab name
- Build logs show which version is being used

---

**Remember:** Test BOTH versions before releasing to make sure the refactored one works exactly like the original!
