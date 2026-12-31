using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Trader20
{
    /// <summary>
    /// Runtime patch to populate Knarr's scene prefab lists when using Knarr_Refactor
    /// This uses reflection to interact with Unity MonoBehaviour classes compiled into the AssetBundle
    /// </summary>
    [HarmonyPatch]
    public static class KnarrSceneBuilder
    {
        private static Type _knarrType;
        private static Type _spawnSlotType;
        private static FieldInfo _spawnSlotPrefabField;
        private static FieldInfo _spawnSlotNameField;
        private static FieldInfo _spawnSlotOffsetField;
        private static FieldInfo _spawnSlotEnabledField;

        /// <summary>
        /// After Knarr_Refactor is instantiated, populate its spawn slots with Valheim prefabs
        /// </summary>
        [HarmonyPatch(typeof(ZNetScene), nameof(ZNetScene.Awake))]
        [HarmonyPostfix]
        [HarmonyPriority(Priority.Last)]
        public static void PopulateKnarrScenePrefabs(ZNetScene __instance)
        {
            // Only run for Knarr_Refactor (debug builds)
            if (!KnarrPrefabConfig.IsUsingRefactored())
            {
                Trader20.knarrlogger.LogInfo("[KnarrSceneBuilder] Skipping - not using refactored Knarr");
                return;
            }

            var knarrPrefab = __instance.GetPrefab("Knarr_Refactor");
            if (knarrPrefab == null)
            {
                Trader20.knarrlogger.LogError("[KnarrSceneBuilder] Knarr_Refactor prefab not found!");
                return;
            }

            // Find the Knarr type from the loaded assemblies (it's compiled into the AssetBundle)
            var knarr = knarrPrefab.GetComponent("Knarr");
            if (knarr == null)
            {
                Trader20.knarrlogger.LogError("[KnarrSceneBuilder] Knarr component not found on Knarr_Refactor!");
                return;
            }

            _knarrType = knarr.GetType();
            Trader20.knarrlogger.LogInfo($"[KnarrSceneBuilder] Found Knarr type: {_knarrType.FullName}");

            // Find the SpawnSlot type (should be in the same assembly)
            _spawnSlotType = _knarrType.Assembly.GetType("SpawnSlot");
            if (_spawnSlotType == null)
            {
                Trader20.knarrlogger.LogError("[KnarrSceneBuilder] SpawnSlot type not found in Knarr assembly!");
                return;
            }

            // Cache field info for SpawnSlot
            _spawnSlotPrefabField = AccessTools.Field(_spawnSlotType, "prefab");
            _spawnSlotNameField = AccessTools.Field(_spawnSlotType, "name");
            _spawnSlotOffsetField = AccessTools.Field(_spawnSlotType, "offset");
            _spawnSlotEnabledField = AccessTools.Field(_spawnSlotType, "enabled");

            Trader20.knarrlogger.LogInfo("[KnarrSceneBuilder] Populating scene prefabs for Knarr_Refactor...");

            // Create lists to hold spawn slots (we'll use IList to avoid type issues)
            var mainStructures = CreateSpawnSlotList();
            var storage = CreateSpawnSlotList();
            var lighting = CreateSpawnSlotList();
            var furniture = CreateSpawnSlotList();
            var decorations = CreateSpawnSlotList();
            var additionalItems = CreateSpawnSlotList();

            // ===== MAIN STRUCTURES (wagons, tents) =====
            // Use trader_ prefabs from AssetBundle, fallback to vanilla
            AddSpawnSlotWithFallback(mainStructures, __instance,
                new[] { "trader_wagon", "Cart" }, "Wagon", new Vector3(-5f, 0f, 8f));
            AddSpawnSlotWithFallback(mainStructures, __instance,
                new[] { "TraderTent", "piece_workbench" }, "Tent", new Vector3(6f, 0f, 6f));

            // ===== STORAGE (chests) =====
            AddSpawnSlotWithFallback(storage, __instance,
                new[] { "TraderChest_d", "TraderChest_static", "piece_chest_wood" }, "Chest 1", new Vector3(-3f, 0f, 5f));
            AddSpawnSlotWithFallback(storage, __instance,
                new[] { "TraderChest_n", "TreasureChest_meadows" }, "Chest 2", new Vector3(3f, 0f, 5f));
            AddSpawnSlotWithFallback(storage, __instance,
                new[] { "TraderChest_Mat", "barrell" }, "Barrel", new Vector3(-4f, 0f, 3f));

            // ===== LIGHTING (lamps, fires) =====
            AddSpawnSlotWithFallback(lighting, __instance,
                new[] { "fire_pit_hildir", "fire_pit", "Campfire" }, "Fire Pit", new Vector3(0f, 0f, 3f));
            AddSpawnSlotWithFallback(lighting, __instance,
                new[] { "TraderLamp", "piece_groundtorch_wood" }, "Lamp 1", new Vector3(-2f, 0f, 6f));
            AddSpawnSlotWithFallback(lighting, __instance,
                new[] { "TraderLamp", "piece_groundtorch_wood" }, "Lamp 2", new Vector3(2f, 0f, 6f));

            // ===== FURNITURE (tables, chairs, carpets) =====
            AddSpawnSlotWithFallback(furniture, __instance,
                new[] { "piece_table" }, "Main Table", new Vector3(0f, 0f, 1f));
            AddSpawnSlotWithFallback(furniture, __instance,
                new[] { "piece_chair" }, "Chair", new Vector3(-1f, 0f, 1f));
            AddSpawnSlotWithFallback(furniture, __instance,
                new[] { "Rug" }, "Rug", new Vector3(0f, 0f, 0f));

            // ===== DECORATIONS (runes, clothesracks, barrels) =====
            AddSpawnSlotWithFallback(decorations, __instance,
                new[] { "TraderRune", "RuneStone_Boar", "stone_pillar" }, "Rune 1", new Vector3(2f, 0f, -2f));
            AddSpawnSlotWithFallback(decorations, __instance,
                new[] { "TraderRunestone_d", "TraderRunestone_n", "TraderRunestone_e" }, "Runestone", new Vector3(-2f, 0f, -2f));
            AddSpawnSlotWithFallback(decorations, __instance,
                new[] { "ArmorStand_Male" }, "Armor Stand 1", new Vector3(4f, 0f, 1f));
            AddSpawnSlotWithFallback(decorations, __instance,
                new[] { "ArmorStand_Female" }, "Armor Stand 2", new Vector3(-4f, 0f, 1f));
            AddSpawnSlotWithFallback(decorations, __instance,
                new[] { "piece_bench01" }, "Bench", new Vector3(3f, 0f, -1f));
            AddSpawnSlotWithFallback(decorations, __instance,
                new[] { "barrell" }, "Barrel 1", new Vector3(5f, 0f, 2f));
            AddSpawnSlotWithFallback(decorations, __instance,
                new[] { "Beech_small1", "Pickable_Stone" }, "Decoration 1", new Vector3(-5f, 0f, 2f));
            AddSpawnSlotWithFallback(decorations, __instance,
                new[] { "piece_banner01" }, "Banner 1", new Vector3(1f, 0f, -3f));
            AddSpawnSlotWithFallback(decorations, __instance,
                new[] { "piece_brazierceiling01", "piece_groundtorch" }, "Brazier", new Vector3(-1f, 0f, -3f));

            // ===== ADDITIONAL ITEMS (arranged in circle) =====
            AddSpawnSlotWithFallback(additionalItems, __instance,
                new[] { "TraderTent_cloth", "piece_banner02" }, "Banner 2");
            AddSpawnSlotWithFallback(additionalItems, __instance,
                new[] { "guard_stone" }, "Ward Stone");
            AddSpawnSlotWithFallback(additionalItems, __instance,
                new[] { "piece_banner03" }, "Banner 3");
            AddSpawnSlotWithFallback(additionalItems, __instance,
                new[] { "sign", "Wood" }, "Sign");

            // Set the private fields on the Knarr component
            AccessTools.Field(_knarrType, "m_mainStructures").SetValue(knarr, mainStructures);
            AccessTools.Field(_knarrType, "m_storage").SetValue(knarr, storage);
            AccessTools.Field(_knarrType, "m_lighting").SetValue(knarr, lighting);
            AccessTools.Field(_knarrType, "m_furniture").SetValue(knarr, furniture);
            AccessTools.Field(_knarrType, "m_decorations").SetValue(knarr, decorations);
            AccessTools.Field(_knarrType, "m_additionalItems").SetValue(knarr, additionalItems);

            int totalSlots = GetListCount(mainStructures) + GetListCount(storage) + GetListCount(lighting) +
                           GetListCount(furniture) + GetListCount(decorations) + GetListCount(additionalItems);

            Trader20.knarrlogger.LogInfo($"[KnarrSceneBuilder] Successfully populated {totalSlots} spawn slots:");
            Trader20.knarrlogger.LogInfo($"  - Main Structures: {GetListCount(mainStructures)}");
            Trader20.knarrlogger.LogInfo($"  - Storage: {GetListCount(storage)}");
            Trader20.knarrlogger.LogInfo($"  - Lighting: {GetListCount(lighting)}");
            Trader20.knarrlogger.LogInfo($"  - Furniture: {GetListCount(furniture)}");
            Trader20.knarrlogger.LogInfo($"  - Decorations: {GetListCount(decorations)}");
            Trader20.knarrlogger.LogInfo($"  - Additional Items (circle): {GetListCount(additionalItems)}");
        }

        /// <summary>
        /// Patch Knarr instances when they spawn to build the scene
        /// </summary>
        [HarmonyPatch(typeof(ZNetView), nameof(ZNetView.Awake))]
        [HarmonyPostfix]
        public static void OnKnarrInstanceSpawned(ZNetView __instance)
        {
            if (!KnarrPrefabConfig.IsUsingRefactored())
                return;

            // Fast name check before expensive GetComponent
            if (!__instance.name.StartsWith("Knarr_Refactor"))
                return;

            var knarr = __instance.GetComponent("Knarr");
            if (knarr == null)
                return;

            // This is a Knarr instance, build its scene
            // Get the prefab so we can read the populated spawn slots from it
            var prefab = ZNetScene.instance.GetPrefab("Knarr_Refactor");
            if (prefab == null)
            {
                Trader20.knarrlogger.LogError("[KnarrSceneBuilder] Cannot find Knarr_Refactor prefab to read spawn slots!");
                return;
            }

            var prefabKnarr = prefab.GetComponent("Knarr");
            if (prefabKnarr == null)
            {
                Trader20.knarrlogger.LogError("[KnarrSceneBuilder] Knarr_Refactor prefab has no Knarr component!");
                return;
            }

            BuildSceneForKnarrInstance(knarr, prefabKnarr);
        }

        /// <summary>
        /// Instantiate all prefabs from the spawn slot lists around a Knarr instance
        /// </summary>
        private static void BuildSceneForKnarrInstance(Component knarrInstance, Component knarrPrefab)
        {
            var knarrTransform = knarrInstance.transform;
            Trader20.knarrlogger.LogInfo($"[KnarrSceneBuilder] Building scene for Knarr instance at {knarrTransform.position}");

            int spawned = 0;

            // Get decoration radius from prefab
            var decorationRadiusField = AccessTools.Field(_knarrType, "m_decorationRadius");
            float decorationRadius = decorationRadiusField != null ? (float)decorationRadiusField.GetValue(knarrPrefab) : 7f;

            // Spawn all categories (read from PREFAB, spawn around INSTANCE)
            spawned += SpawnSlotCategory(knarrPrefab, "m_mainStructures", knarrTransform);
            spawned += SpawnSlotCategory(knarrPrefab, "m_storage", knarrTransform);
            spawned += SpawnSlotCategory(knarrPrefab, "m_lighting", knarrTransform);
            spawned += SpawnSlotCategory(knarrPrefab, "m_furniture", knarrTransform);
            spawned += SpawnSlotCategory(knarrPrefab, "m_decorations", knarrTransform);

            // Spawn additional items in circle
            var additionalItemsField = AccessTools.Field(_knarrType, "m_additionalItems");
            if (additionalItemsField != null)
            {
                var additionalItems = additionalItemsField.GetValue(knarrPrefab) as IList;
                if (additionalItems != null)
                {
                    int enabledCount = 0;
                    // Count enabled items first
                    for (int i = 0; i < additionalItems.Count; i++)
                    {
                        var slot = additionalItems[i];
                        bool enabled = (bool)_spawnSlotEnabledField.GetValue(slot);
                        var prefab = _spawnSlotPrefabField.GetValue(slot) as GameObject;
                        if (enabled && prefab != null)
                            enabledCount++;
                    }

                    // Spawn them in circle
                    int index = 0;
                    for (int i = 0; i < additionalItems.Count; i++)
                    {
                        var slot = additionalItems[i];
                        bool enabled = (bool)_spawnSlotEnabledField.GetValue(slot);
                        var prefab = _spawnSlotPrefabField.GetValue(slot) as GameObject;
                        string name = _spawnSlotNameField.GetValue(slot) as string;

                        if (enabled && prefab != null)
                        {
                            float angle = (360f / enabledCount) * index;
                            Vector3 localPos = Quaternion.Euler(0, angle, 0) * (Vector3.forward * decorationRadius);
                            InstantiatePrefab(prefab, knarrTransform, localPos, name);
                            spawned++;
                            index++;
                        }
                    }
                }
            }

            Trader20.knarrlogger.LogInfo($"[KnarrSceneBuilder] Spawned {spawned} objects for Knarr scene");
        }

        /// <summary>
        /// Spawn all enabled slots from a category
        /// </summary>
        private static int SpawnSlotCategory(Component knarr, string fieldName, Transform parent)
        {
            var field = AccessTools.Field(_knarrType, fieldName);
            if (field == null)
                return 0;

            var slots = field.GetValue(knarr) as IList;
            if (slots == null)
                return 0;

            int count = 0;
            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                bool enabled = (bool)_spawnSlotEnabledField.GetValue(slot);
                var prefab = _spawnSlotPrefabField.GetValue(slot) as GameObject;
                var offset = (Vector3)_spawnSlotOffsetField.GetValue(slot);
                string name = _spawnSlotNameField.GetValue(slot) as string;

                if (enabled && prefab != null)
                {
                    InstantiatePrefab(prefab, parent, offset, name);
                    count++;
                }
            }

            return count;
        }

        /// <summary>
        /// Instantiate prefab at world position as a visual-only prop.
        /// Never deactivate source prefab — ZNetScene prefabs must stay untouched.
        /// </summary>
        private static void InstantiatePrefab(GameObject prefab, Transform parent, Vector3 localOffset, string objectName)
        {
            Vector3 worldPos = parent.position + parent.TransformDirection(localOffset);

            GameObject spawned = UnityEngine.Object.Instantiate(prefab, worldPos, Quaternion.identity);
            spawned.name = objectName;

            // Immediately destroy ZNetView before it can register with ZDOMan
            var znv = spawned.GetComponent<ZNetView>();
            if (znv != null)
                UnityEngine.Object.DestroyImmediate(znv);

            // Strip all non-visual MonoBehaviours (Fireplace, Container, Piece, etc.)
            StripAllComponents(spawned);

            ForceEnableFireVisuals(spawned);
        }

        /// <summary>
        /// Recursively strips all non-visual MonoBehaviours.
        /// Props are decorative only — keep renderers, meshes, LOD, particles, lights, animators.
        /// Called on inactive objects so DestroyImmediate is safe.
        /// </summary>
        private static void StripAllComponents(GameObject obj)
        {
            var behaviours = obj.GetComponents<MonoBehaviour>();
            foreach (var mb in behaviours)
            {
                if (mb == null) continue;
                var type = mb.GetType();
                if (IsVisualComponent(type)) continue;
                UnityEngine.Object.DestroyImmediate(mb);
            }

            // Also strip ZNetView (it's a Component, not MonoBehaviour in some builds)
            var znet = obj.GetComponent<ZNetView>();
            if (znet != null)
                UnityEngine.Object.DestroyImmediate(znet);

            for (int i = 0; i < obj.transform.childCount; i++)
                StripAllComponents(obj.transform.GetChild(i).gameObject);
        }

        private static bool IsVisualComponent(Type type)
        {
            var name = type.Name;
            return name == "MeshFilter" || name == "MeshRenderer" || name == "SkinnedMeshRenderer" ||
                   name == "LODGroup" || name == "Animator" || name == "Animation" ||
                   name == "ParticleSystem" || name == "ParticleSystemRenderer" ||
                   name == "Light" || name == "LightLOD" ||
                   name == "TrailRenderer" || name == "LineRenderer";
        }

        private static void ForceEnableFireVisuals(GameObject obj)
        {
            // Valheim fires keep flame effects under "_enabled"/"_enabled_low"/"_enabled_high"
            // children that Fireplace toggles via fuel. We stripped Fireplace, so force them on.
            foreach (var t in obj.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.Contains("_enabled"))
                    t.gameObject.SetActive(true);
            }

            var particles = obj.GetComponentsInChildren<ParticleSystem>(true);
            if (particles.Length == 0) return;
            foreach (var ps in particles)
            {
                ps.gameObject.SetActive(true);
                ps.Play(true);
            }
            foreach (var light in obj.GetComponentsInChildren<Light>(true))
                light.gameObject.SetActive(true);
        }

        /// <summary>
        /// Create a new List of SpawnSlot type using reflection
        /// </summary>
        private static IList CreateSpawnSlotList()
        {
            var listType = typeof(List<>).MakeGenericType(_spawnSlotType);
            return (IList)Activator.CreateInstance(listType);
        }

        /// <summary>
        /// Get count from IList
        /// </summary>
        private static int GetListCount(IList list)
        {
            return list?.Count ?? 0;
        }

        /// <summary>
        /// Create a SpawnSlot instance with prefab lookup and add it to the list
        /// </summary>
        private static void AddSpawnSlot(IList list, ZNetScene zNetScene, string prefabName, string label, Vector3 offset = default)
        {
            var prefab = zNetScene.GetPrefab(prefabName);

            if (prefab == null)
            {
                Trader20.knarrlogger.LogWarning($"[KnarrSceneBuilder] Prefab '{prefabName}' not found in ZNetScene - slot will be empty");
            }

            // Create a new SpawnSlot instance using reflection
            var slot = Activator.CreateInstance(_spawnSlotType);

            _spawnSlotPrefabField.SetValue(slot, prefab);
            _spawnSlotNameField.SetValue(slot, label);
            _spawnSlotOffsetField.SetValue(slot, offset);
            _spawnSlotEnabledField.SetValue(slot, true);

            list.Add(slot);
        }

        /// <summary>
        /// Try multiple prefab names in order, use the first one that exists
        /// </summary>
        private static void AddSpawnSlotWithFallback(IList list, ZNetScene zNetScene, string[] prefabNames, string label, Vector3 offset = default)
        {
            GameObject prefab = null;
            string usedName = null;

            foreach (var name in prefabNames)
            {
                prefab = zNetScene.GetPrefab(name);
                if (prefab != null)
                {
                    usedName = name;
                    break;
                }
            }

            if (prefab == null)
            {
                Trader20.knarrlogger.LogWarning($"[KnarrSceneBuilder] None of the prefabs found: [{string.Join(", ", prefabNames)}] - slot will be empty");
            }

            // Create a new SpawnSlot instance using reflection
            var slot = Activator.CreateInstance(_spawnSlotType);

            _spawnSlotPrefabField.SetValue(slot, prefab);
            _spawnSlotNameField.SetValue(slot, label);
            _spawnSlotOffsetField.SetValue(slot, offset);
            _spawnSlotEnabledField.SetValue(slot, prefab != null); // Only enable if prefab found

            list.Add(slot);
        }
    }
}
