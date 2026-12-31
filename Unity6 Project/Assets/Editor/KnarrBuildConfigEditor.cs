using UnityEngine;
using UnityEditor;

public class KnarrBuildConfigEditor : EditorWindow
{
    private KnarrBuildConfig config;
    private GameObject originalKnarr;
    private GameObject refactoredKnarr;

    [MenuItem("Tools/Trader 2.0/Knarr Build Config")]
    public static void ShowWindow()
    {
        GetWindow<KnarrBuildConfigEditor>("Knarr Build Config");
    }

    private void OnEnable()
    {
        LoadConfig();
        LoadPrefabs();
    }

    private void LoadConfig()
    {
        // Try to find existing config
        string[] guids = AssetDatabase.FindAssets("t:KnarrBuildConfig");
        if (guids.Length > 0)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            config = AssetDatabase.LoadAssetAtPath<KnarrBuildConfig>(path);
        }

        // Create if doesn't exist
        if (config == null)
        {
            config = CreateInstance<KnarrBuildConfig>();

            // Create Resources folder if it doesn't exist
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            {
                AssetDatabase.CreateFolder("Assets", "Resources");
            }

            AssetDatabase.CreateAsset(config, "Assets/Resources/KnarrBuildConfig.asset");
            AssetDatabase.SaveAssets();
            Debug.Log("[KnarrBuildConfig] Created new config at Assets/Resources/KnarrBuildConfig.asset");
        }
    }

    private void LoadPrefabs()
    {
        // Find the two Knarr prefabs
        string[] allPrefabs = AssetDatabase.FindAssets("t:Prefab Knarr", new[] { "Assets/Prefab_Instance/FatTroll" });

        foreach (string guid in allPrefabs)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);

            if (prefab == null) continue;

            if (path.Contains("Refactor"))
            {
                refactoredKnarr = prefab;
            }
            else if (path.EndsWith("Knarr.prefab"))
            {
                originalKnarr = prefab;
            }
        }
    }

    private void OnGUI()
    {
        GUILayout.Space(10);
        EditorGUILayout.LabelField("Knarr Build Configuration", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Select which Knarr prefab to use when building the mod.\n\n" +
            "• Original: Uses the old Knarr prefab with NewTrader component\n" +
            "• Refactored: Uses the new Knarr_Refactor with Knarr component (Odin UI + Scene Builder)",
            MessageType.Info);

        GUILayout.Space(10);

        if (config == null)
        {
            EditorGUILayout.HelpBox("Config not loaded! Reopen this window.", MessageType.Error);
            if (GUILayout.Button("Reload"))
            {
                LoadConfig();
                LoadPrefabs();
            }
            return;
        }

        // Quick selection buttons
        EditorGUILayout.LabelField("Quick Select:", EditorStyles.boldLabel);

        EditorGUILayout.BeginHorizontal();

        GUI.backgroundColor = config.knarrPrefab == originalKnarr ? Color.green : Color.white;
        if (GUILayout.Button("Use Original Knarr", GUILayout.Height(40)))
        {
            Undo.RecordObject(config, "Select Original Knarr");
            config.knarrPrefab = originalKnarr;
            config.useRefactoredVersion = false;
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            Debug.Log("[KnarrBuildConfig] Switched to ORIGINAL Knarr");
        }

        GUI.backgroundColor = config.knarrPrefab == refactoredKnarr ? Color.green : Color.white;
        if (GUILayout.Button("Use Refactored Knarr", GUILayout.Height(40)))
        {
            Undo.RecordObject(config, "Select Refactored Knarr");
            config.knarrPrefab = refactoredKnarr;
            config.useRefactoredVersion = true;
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            Debug.Log("[KnarrBuildConfig] Switched to REFACTORED Knarr");
        }

        GUI.backgroundColor = Color.white;
        EditorGUILayout.EndHorizontal();

        GUILayout.Space(20);

        // Manual selection
        EditorGUILayout.LabelField("Manual Selection:", EditorStyles.boldLabel);
        EditorGUI.BeginChangeCheck();
        GameObject newPrefab = (GameObject)EditorGUILayout.ObjectField("Knarr Prefab", config.knarrPrefab, typeof(GameObject), false);
        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(config, "Change Knarr Prefab");
            config.knarrPrefab = newPrefab;
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
        }

        GUILayout.Space(10);

        // Current status
        EditorGUILayout.LabelField("Current Selection:", EditorStyles.boldLabel);
        if (config.knarrPrefab != null)
        {
            string status = config.useRefactoredVersion ? "✓ REFACTORED" : "✓ ORIGINAL";
            EditorGUILayout.HelpBox($"{status}\n\nPrefab: {config.knarrPrefab.name}\nPath: {AssetDatabase.GetAssetPath(config.knarrPrefab)}", MessageType.None);
        }
        else
        {
            EditorGUILayout.HelpBox("⚠ No prefab selected!", MessageType.Warning);
        }

        GUILayout.Space(10);

        // Build version
        EditorGUILayout.LabelField("Build Info:", EditorStyles.boldLabel);
        EditorGUI.BeginChangeCheck();
        string newVersion = EditorGUILayout.TextField("Build Version", config.buildVersion);
        bool newLogFlag = EditorGUILayout.Toggle("Log Prefab Selection", config.logPrefabSelection);
        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(config, "Update Build Config");
            config.buildVersion = newVersion;
            config.logPrefabSelection = newLogFlag;
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
        }

        GUILayout.Space(20);

        // Build button
        GUI.backgroundColor = new Color(0.4f, 0.8f, 1f);
        if (GUILayout.Button("Build AssetBundles Now", GUILayout.Height(50)))
        {
            if (config.knarrPrefab == null)
            {
                EditorUtility.DisplayDialog("Error", "Please select a Knarr prefab first!", "OK");
            }
            else
            {
                BuildAssetBundles.BuildAllAssetBundles();
            }
        }
        GUI.backgroundColor = Color.white;

        GUILayout.Space(10);

        // Info footer
        EditorGUILayout.HelpBox(
            "The selected prefab will be used when building the mod.\n" +
            "Make sure to test both versions before releasing!",
            MessageType.Info);
    }
}
