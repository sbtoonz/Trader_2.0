using UnityEditor;
using System.IO;
using UnityEngine;

public class BuildAssetBundles
{
    [MenuItem("Assets/Build AssetBundles")]
    public static void BuildAllAssetBundles()
    {
        // Log which Knarr prefab is configured
        var config = Resources.Load<KnarrBuildConfig>("KnarrBuildConfig");
        if (config != null && config.knarrPrefab != null)
        {
            string version = config.useRefactoredVersion ? "REFACTORED" : "ORIGINAL";
            UnityEngine.Debug.Log($"[BuildAssetBundles] Building with {version} Knarr: {config.knarrPrefab.name}");
        }
        else
        {
            UnityEngine.Debug.LogWarning("[BuildAssetBundles] No KnarrBuildConfig found! Build may use default prefab.");
        }

        string outputPath = "Assets/AssetBundles";
        if (!Directory.Exists(outputPath))
            Directory.CreateDirectory(outputPath);

        BuildPipeline.BuildAssetBundles(outputPath,
            BuildAssetBundleOptions.None,
            BuildTarget.StandaloneWindows64);

        UnityEngine.Debug.Log("[BuildAssetBundles] Build complete! Output: " + outputPath);
        AssetDatabase.Refresh();
    }
}
