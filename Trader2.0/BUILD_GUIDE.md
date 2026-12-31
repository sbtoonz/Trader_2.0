# Trader 2.0 Build Guide - Debug/Release Configurations

## Quick Start

### Build for Testing (Debug)
Loads **"Knarr_Refactor"** prefab with Odin UI

```bash
dotnet build -c Debug
```
Output: `bin/Debug/net48/Trader20.dll`

### Build for Production (Release)
Loads **"Knarr"** (original) prefab

```bash
dotnet build -c Release
```
Output: `bin/Release/net48/Trader20.dll`

## How It Works

The project uses **conditional compilation** via the `USE_KNARR_REFACTOR` symbol:

| Configuration | Defines | Prefab Loaded | Use For |
|--------------|---------|---------------|---------|
| **Debug** | `DEBUG;TRACE;USE_KNARR_REFACTOR` | `Knarr_Refactor` | Testing new features |
| **Release** | `TRACE` | `Knarr` | Production release |

## Visual Studio / Rider

### Debug Build:
1. Set configuration dropdown to **Debug**
2. Build → Build Solution
3. DLL: `bin/Debug/net48/Trader20.dll`

### Release Build:
1. Set configuration dropdown to **Release**
2. Build → Build Solution
3. DLL: `bin/Release/net48/Trader20.dll`

## Unity AssetBundle Requirements

Make sure your Unity AssetBundle contains the matching prefab:

- **Debug builds** need: `Knarr_Refactor` in the AssetBundle
- **Release builds** need: `Knarr` in the AssetBundle

Use the Unity build config window: **Tools → Trader 2.0 → Knarr Build Config**

## Installation

1. Copy AssetBundle to: `BepInEx/plugins/KnarrTheTrader/`
2. Copy the built DLL to: `BepInEx/plugins/`
3. Launch Valheim

## Verification

Check BepInEx logs for:

**Debug build:**
```
[Info: KnarrTheTrader] [KnarrPrefabConfig] Loading REFACTORED prefab: Knarr_Refactor
```

**Release build:**
```
[Info: KnarrTheTrader] [KnarrPrefabConfig] Loading ORIGINAL prefab: Knarr
```

## Troubleshooting

### "Failed to load Knarr_Refactor prefab!"
- You built a **Debug** DLL but the AssetBundle contains only "Knarr"
- Solution: Rebuild Unity AssetBundles with "Use Refactored Knarr" selected

### "Failed to load Knarr prefab!"
- You built a **Release** DLL but the AssetBundle contains only "Knarr_Refactor"
- Solution: Rebuild Unity AssetBundles with "Use Original Knarr" selected

### How do I know which configuration I built?
Check the file timestamps:
```bash
ls -l bin/Debug/net48/Trader20.dll
ls -l bin/Release/net48/Trader20.dll
```
The most recently modified one is your latest build.

## Development Workflow

**Daily Testing:**
```bash
# Unity side
Tools → Trader 2.0 → Knarr Build Config → "Use Refactored Knarr" → Build

# C# side
dotnet build -c Debug

# Install both and test
```

**Pre-Release:**
```bash
# Unity side
Tools → Trader 2.0 → Knarr Build Config → "Use Original Knarr" → Build

# C# side
dotnet build -c Release

# Test thoroughly before shipping
```

## Configuration Details

Defined in [Trader2.0.csproj:3-24](C:/Users/zarboz/Desktop/valhoom/Trader_2.0/Trader2.0/Trader2.0.csproj#L3-L24):

```xml
<!-- Debug Configuration: Uses Knarr_Refactor -->
<PropertyGroup Condition="'$(Configuration)' == 'Debug'">
  <DefineConstants>DEBUG;TRACE;USE_KNARR_REFACTOR</DefineConstants>
  <DebugType>full</DebugType>
  <DebugSymbols>true</DebugSymbols>
  <Optimize>false</Optimize>
</PropertyGroup>

<!-- Release Configuration: Uses Knarr (Original) -->
<PropertyGroup Condition="'$(Configuration)' == 'Release'">
  <DefineConstants>TRACE</DefineConstants>
  <DebugType>portable</DebugType>
  <DebugSymbols>false</DebugSymbols>
  <Optimize>true</Optimize>
</PropertyGroup>
```

Used in [KnarrPrefabConfig.cs:7-15](C:/Users/zarboz/Desktop/valhoom/Trader_2.0/Trader2.0/KnarrPrefabConfig.cs#L7-L15):

```csharp
#if USE_KNARR_REFACTOR
    private const string PREFAB_NAME = "Knarr_Refactor";
    private const string VERSION_NAME = "REFACTORED";
#else
    private const string PREFAB_NAME = "Knarr";
    private const string VERSION_NAME = "ORIGINAL";
#endif
```

## Benefits

✅ **No runtime config** - Decision made at compile time  
✅ **Can't ship wrong prefab** - Build config determines which prefab loads  
✅ **Familiar workflow** - Standard Debug/Release like any C# project  
✅ **Smaller Release builds** - Optimized, no debug symbols  
✅ **Clear separation** - Debug = Test, Release = Production

---

**Quick Reference:**
- Testing? → **Debug** build (Knarr_Refactor)
- Releasing? → **Release** build (Knarr)
