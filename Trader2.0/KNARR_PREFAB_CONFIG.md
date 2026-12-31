# Knarr Prefab Configuration - Debug/Release Build System

## What Was Added

A compile-time build configuration system that uses **Debug** and **Release** builds like traditional C# projects:

- **Debug builds** → Load "Knarr_Refactor" (testing/development)
- **Release builds** → Load "Knarr" (production)

### Modified Files:
- `Trader2.0.csproj` - Added Debug/Release configurations with conditional defines
- `KnarrPrefabConfig.cs` - Uses `#if USE_KNARR_REFACTOR` compile-time directives
- `Patches.cs` - Uses `KnarrPrefabConfig.GetPrefabName()` to load correct prefab

## How to Build

### Build for Testing (Debug = Refactored Knarr)

**Visual Studio:**
1. Set build configuration to **Debug**
2. Build → Build Solution
3. Output: `bin/Debug/Trader20.dll`

**Rider:**
1. Set configuration dropdown to **Debug**
2. Build → Build Solution
3. Output: `bin/Debug/Trader20.dll`

**Command Line:**
```bash
dotnet build -c Debug
```

### Build for Release (Release = Original Knarr)

**Visual Studio:**
1. Set build configuration to **Release**
2. Build → Build Solution
3. Output: `bin/Release/Trader20.dll`

**Rider:**
1. Set configuration dropdown to **Release**
2. Build → Build Solution
3. Output: `bin/Release/Trader20.dll`

**Command Line:**
```bash
dotnet build -c Release
```

## How It Works

### Debug Configuration
- Defines: `DEBUG;TRACE;USE_KNARR_REFACTOR`
- Prefab name: `"Knarr_Refactor"`
- Debug symbols: Full
- Optimization: Off

### Release Configuration
- Defines: `TRACE`
- Prefab name: `"Knarr"`
- Debug symbols: Portable
- Optimization: On

The `USE_KNARR_REFACTOR` symbol controls which prefab name is compiled into the DLL:

```csharp
#if USE_KNARR_REFACTOR
    private const string PREFAB_NAME = "Knarr_Refactor";
#else
    private const string PREFAB_NAME = "Knarr";
#endif
```

## Unity AssetBundle Workflow

### Step 1: Build AssetBundles

1. Open the Unity project
2. Go to **Tools → Trader 2.0 → Knarr Build Config**
3. Select which prefab to include:
   - **"Use Refactored Knarr"** for Debug builds
   - **"Use Original Knarr"** for Release builds
4. Click **"Build AssetBundles Now"**

**IMPORTANT:** The AssetBundle must contain the prefab that matches your build configuration!

### Step 2: Build the C# Mod

Choose Debug or Release configuration (see above).

### Step 3: Test Installation

1. Copy the built AssetBundle to: `BepInEx/plugins/KnarrTheTrader/`
2. Copy the built DLL to: `BepInEx/plugins/`
3. Launch Valheim
4. Check BepInEx logs for:

**Debug build:**
```
[Info   : KnarrTheTrader] [KnarrPrefabConfig] Loading REFACTORED prefab: Knarr_Refactor
```

**Release build:**
```
[Info   : KnarrTheTrader] [KnarrPrefabConfig] Loading ORIGINAL prefab: Knarr
```

## Testing Workflow

### Test Refactored Version:

1. **Unity side:**
   - Open Knarr Build Config
   - Select **"Use Refactored Knarr"**
   - Build AssetBundles

2. **C# mod side:**
   - Build in **Debug** configuration
   - Output: `bin/Debug/Trader20.dll`

3. **Install & Test:**
   - Copy AssetBundle and Debug DLL
   - Launch Valheim
   - Verify "REFACTORED" prefab loads in logs

### Build for Release:

1. **Unity side:**
   - Select **"Use Original Knarr"**
   - Rebuild AssetBundles

2. **C# mod side:**
   - Build in **Release** configuration
   - Output: `bin/Release/Trader20.dll`

3. **Install & Test:**
   - Copy AssetBundle and Release DLL
   - Launch Valheim
   - Verify "ORIGINAL" prefab loads in logs

## Debugging

### Check Which Prefab Is Loading:

The mod always logs which prefab is being loaded. Check BepInEx console for:
```
[KnarrPrefabConfig] Loading REFACTORED prefab: Knarr_Refactor
```
or
```
[KnarrPrefabConfig] Loading ORIGINAL prefab: Knarr
```

### Prefab Not Found Error:

If you see:
```
[Error] Failed to load Knarr_Refactor prefab!
```

**Solution:**
- Make sure the AssetBundle contains the prefab matching your build configuration
- Debug builds need "Knarr_Refactor" in the AssetBundle
- Release builds need "Knarr" in the AssetBundle

### Wrong Prefab Loading:

Check which configuration you built with:
- Debug build → Always uses Knarr_Refactor
- Release build → Always uses Knarr

To change, rebuild in the correct configuration.

## Console Commands

These work with both prefab versions:
- `/findknarr` - Locates all Knarr instances and pins them on map
- `/removeknarr` - Removes all Knarr instances from the world
- `/dumpobjectlist` - Dumps all loaded items to YAML

## Release Checklist

Before releasing the mod:
- [ ] Build Unity AssetBundle with **"Use Original Knarr"** selected
- [ ] Build C# mod in **Release** configuration
- [ ] Test that Original Knarr works correctly
- [ ] Verify Release DLL logs "Loading ORIGINAL prefab: Knarr"
- [ ] (Optional) Include both prefabs in AssetBundle for flexibility

## Development Workflow

**Daily Testing:**
- Use **Debug** configuration
- Unity uses "Knarr_Refactor"
- Fast iteration with debug symbols

**Release/Production:**
- Use **Release** configuration
- Unity uses "Knarr"
- Optimized, production-ready

## Benefits of This Approach

✅ No runtime config needed - compile-time decision  
✅ Can't accidentally ship the wrong prefab (determined at build time)  
✅ Familiar Debug/Release workflow for C# developers  
✅ Smaller Release builds (no unused config code)  
✅ Clear separation: Debug = Test, Release = Production

---

**Quick Reference:**
- **Testing?** → Build Debug (Knarr_Refactor)
- **Releasing?** → Build Release (Knarr)
