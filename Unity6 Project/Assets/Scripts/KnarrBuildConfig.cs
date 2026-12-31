using UnityEngine;

[CreateAssetMenu(fileName = "KnarrBuildConfig", menuName = "Trader2.0/Knarr Build Config")]
public class KnarrBuildConfig : ScriptableObject
{
    [Header("Prefab Selection")]
    [Tooltip("Which Knarr prefab to use in the build")]
    public GameObject knarrPrefab;

    [Header("Build Info")]
    public string buildVersion = "1.0.0";
    public bool useRefactoredVersion = false;

    [Header("Debug")]
    public bool logPrefabSelection = true;

    private static KnarrBuildConfig _instance;

    public static KnarrBuildConfig Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = Resources.Load<KnarrBuildConfig>("KnarrBuildConfig");
                if (_instance == null)
                {
                    Debug.LogWarning("[KnarrBuildConfig] No config found in Resources folder! Using defaults.");
                }
            }
            return _instance;
        }
    }

    public GameObject GetKnarrPrefab()
    {
        if (knarrPrefab == null)
        {
            Debug.LogError("[KnarrBuildConfig] No Knarr prefab assigned in config!");
            return null;
        }

        if (logPrefabSelection)
        {
            string version = useRefactoredVersion ? "REFACTORED" : "ORIGINAL";
            Debug.Log($"[KnarrBuildConfig] Using {version} Knarr prefab: {knarrPrefab.name}");
        }

        return knarrPrefab;
    }

    private void OnValidate()
    {
        // Auto-set the flag based on which prefab is selected
        if (knarrPrefab != null)
        {
            useRefactoredVersion = knarrPrefab.name.Contains("Refactor");
        }
    }
}
