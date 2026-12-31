using UnityEditor;
using System.IO;
using UnityEngine;

public class BuildAndDeployTrader
{
    [MenuItem("Tools/Knarr/Build and Deploy Asset Bundle")]
    public static void BuildAndDeploy()
    {
        // Step 1: Build asset bundles
        Debug.Log("[BuildAndDeploy] Step 1: Building asset bundles...");
        string bundleOutputPath = "Assets/AssetBundles";
        if (!Directory.Exists(bundleOutputPath))
            Directory.CreateDirectory(bundleOutputPath);

        BuildPipeline.BuildAssetBundles(bundleOutputPath,
            BuildAssetBundleOptions.None,
            BuildTarget.StandaloneWindows64);

        AssetDatabase.Refresh();
        Debug.Log("[BuildAndDeploy] ✓ Asset bundle built");

        // Step 2: Copy to mod project
        string sourceBundlePath = Path.Combine(bundleOutputPath, "traderbundle");
        string destBundlePath = Path.GetFullPath("../../../../Trader_2.0/Assets/AssetBundles/traderbundle");

        if (File.Exists(sourceBundlePath))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(destBundlePath));
            File.Copy(sourceBundlePath, destBundlePath, true);
            Debug.Log($"[BuildAndDeploy] ✓ Copied bundle to: {destBundlePath}");
        }
        else
        {
            Debug.LogError($"[BuildAndDeploy] ✗ Bundle not found at: {sourceBundlePath}");
            return;
        }

        // Step 3: Report bundle contents
        var bundle = AssetBundle.LoadFromFile(sourceBundlePath);
        if (bundle != null)
        {
            string[] assetNames = bundle.GetAllAssetNames();
            Debug.Log($"[BuildAndDeploy] Bundle contains {assetNames.Length} assets:");
            foreach (string name in assetNames)
            {
                Debug.Log($"  - {name}");
            }
            bundle.Unload(true);
        }

        Debug.Log("[BuildAndDeploy] ✅ Complete! Now rebuild Trader20.dll and deploy to BepInEx/plugins/");
    }

    [MenuItem("Tools/Knarr/Check Bundle Contents")]
    public static void CheckBundleContents()
    {
        string bundlePath = "Assets/AssetBundles/traderbundle";
        if (!File.Exists(bundlePath))
        {
            Debug.LogError($"Bundle not found: {bundlePath}");
            return;
        }

        var bundle = AssetBundle.LoadFromFile(bundlePath);
        if (bundle == null)
        {
            Debug.LogError("Failed to load bundle!");
            return;
        }

        string[] assetNames = bundle.GetAllAssetNames();
        Debug.Log($"=== Bundle Contents ({assetNames.Length} assets) ===");
        foreach (string name in assetNames)
        {
            Debug.Log($"  {name}");
        }

        // Check specifically for Knarr_Refactor
        bool hasRefactor = System.Array.Exists(assetNames, name => name.Contains("knarr_refactor"));
        Debug.Log(hasRefactor ? "✓ Knarr_Refactor found in bundle" : "✗ Knarr_Refactor NOT in bundle");

        bundle.Unload(true);
    }
}
