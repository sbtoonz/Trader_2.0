using UnityEngine;
using UnityEditor;
using System.Reflection;
using System.Collections.Generic;

#if UNITY_EDITOR
public static class CopyNewTraderToKnarr
{
    [MenuItem("Tools/Knarr/Copy NewTrader Data to Selected")]
    public static void CopyFromMenu()
    {
        if (Selection.activeGameObject == null)
        {
            EditorUtility.DisplayDialog("Error", "Please select a GameObject with Knarr and NewTrader components!", "OK");
            return;
        }

        var knarr = Selection.activeGameObject.GetComponent<Knarr>();
        var newTrader = Selection.activeGameObject.GetComponent(System.Type.GetType("NewTrader"));

        if (knarr == null)
        {
            EditorUtility.DisplayDialog("Error", "Selected GameObject doesn't have a Knarr component!", "OK");
            return;
        }

        if (newTrader == null)
        {
            EditorUtility.DisplayDialog("Error", "Selected GameObject doesn't have a NewTrader component!", "OK");
            return;
        }

        CopyAllData(newTrader, knarr);
    }

    [MenuItem("Tools/Knarr/Copy NewTrader Data to Selected", true)]
    public static bool CopyFromMenuValidate()
    {
        if (Selection.activeGameObject == null) return false;
        var knarr = Selection.activeGameObject.GetComponent<Knarr>();
        var newTrader = Selection.activeGameObject.GetComponent(System.Type.GetType("NewTrader"));
        return knarr != null && newTrader != null;
    }

    [MenuItem("Tools/Knarr/Remove NewTrader from Selected")]
    public static void RemoveNewTrader()
    {
        if (Selection.activeGameObject == null) return;

        var newTrader = Selection.activeGameObject.GetComponent(System.Type.GetType("NewTrader"));
        if (newTrader == null)
        {
            EditorUtility.DisplayDialog("Error", "NewTrader component not found!", "OK");
            return;
        }

        if (EditorUtility.DisplayDialog("Remove NewTrader?",
            "Are you sure you want to remove the NewTrader component?\n\nMake sure you've copied the data first!",
            "Yes, Remove It", "Cancel"))
        {
            Undo.DestroyObjectImmediate(newTrader);
            EditorUtility.SetDirty(Selection.activeGameObject);
            Debug.Log("[Knarr] Removed NewTrader component");
        }
    }

    [MenuItem("Tools/Knarr/Remove NewTrader from Selected", true)]
    public static bool RemoveNewTraderValidate()
    {
        if (Selection.activeGameObject == null) return false;
        var newTrader = Selection.activeGameObject.GetComponent(System.Type.GetType("NewTrader"));
        return newTrader != null;
    }

    private static void CopyAllData(Component newTrader, Knarr knarr)
    {
        Undo.RecordObject(knarr, "Copy NewTrader to Knarr");

        int copiedCount = 0;

        // Copy basic fields
        copiedCount += CopyField(newTrader, knarr, "m_name");
        copiedCount += CopyField(newTrader, knarr, "m_standRange");
        copiedCount += CopyField(newTrader, knarr, "m_greetRange");
        copiedCount += CopyField(newTrader, knarr, "m_byeRange");
        copiedCount += CopyField(newTrader, knarr, "m_hideDialogDelay");
        copiedCount += CopyField(newTrader, knarr, "m_randomTalkInterval");

        // Copy string lists
        copiedCount += CopyStringList(newTrader, knarr, "m_randomTalk");
        copiedCount += CopyStringList(newTrader, knarr, "m_randomGreets");
        copiedCount += CopyStringList(newTrader, knarr, "m_randomGoodbye");
        copiedCount += CopyStringList(newTrader, knarr, "m_randomStartTrade");
        copiedCount += CopyStringList(newTrader, knarr, "m_randomBuy");
        copiedCount += CopyStringList(newTrader, knarr, "m_randomSell");

        // Copy EffectLists
        copiedCount += CopyField(newTrader, knarr, "m_randomTalkFX");
        copiedCount += CopyField(newTrader, knarr, "m_randomGreetFX");
        copiedCount += CopyField(newTrader, knarr, "m_randomGoodbyeFX");
        copiedCount += CopyField(newTrader, knarr, "m_randomStartTradeFX");
        copiedCount += CopyField(newTrader, knarr, "m_randomSellFX");

        // Copy component references
        copiedCount += CopyField(newTrader, knarr, "m_netview");
        copiedCount += CopyField(newTrader, knarr, "_snapper");
        copiedCount += CopyField(newTrader, knarr, "_store");
        copiedCount += CopyField(newTrader, knarr, "rotateAtPlayerSpeed");

        // Mark as dirty
        EditorUtility.SetDirty(knarr);
        EditorUtility.SetDirty(knarr.gameObject);

        EditorUtility.DisplayDialog("Success!",
            $"Successfully copied {copiedCount} fields from NewTrader to Knarr!\n\n" +
            "✓ Name and ranges\n" +
            "✓ Dialog timing\n" +
            "✓ All dialog text lists\n" +
            "✓ All effect lists (audio FX)\n\n" +
            "Save the prefab (Ctrl+S) to apply changes.",
            "OK");

        Debug.Log($"[Knarr] Copied {copiedCount} fields from NewTrader");
    }

    private static int CopyField(Component source, Knarr target, string fieldName)
    {
        var sourceField = source.GetType().GetField(fieldName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        var targetField = typeof(Knarr).GetField(fieldName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

        if (sourceField == null || targetField == null)
        {
            Debug.LogWarning($"[Knarr] Field '{fieldName}' not found");
            return 0;
        }

        var value = sourceField.GetValue(source);
        targetField.SetValue(target, value);
        Debug.Log($"[Knarr] Copied {fieldName}: {value}");
        return 1;
    }

    private static int CopyStringList(Component source, Knarr target, string fieldName)
    {
        var sourceField = source.GetType().GetField(fieldName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        var targetField = typeof(Knarr).GetField(fieldName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

        if (sourceField == null || targetField == null)
        {
            Debug.LogWarning($"[Knarr] List field '{fieldName}' not found");
            return 0;
        }

        var sourceList = sourceField.GetValue(source) as List<string>;
        if (sourceList == null)
        {
            Debug.LogWarning($"[Knarr] Source list '{fieldName}' is null");
            return 0;
        }

        // Create a new list and copy all items
        var targetList = new List<string>(sourceList);
        targetField.SetValue(target, targetList);

        Debug.Log($"[Knarr] Copied {fieldName}: {sourceList.Count} items");
        return 1;
    }
}
#endif
