using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class Knarr : SerializedMonoBehaviour, Hoverable, Interactable
{

    #region Variables

    [TitleGroup("Knarr Configuration")]
    [BoxGroup("Knarr Configuration/Identity")]
    [OdinSerialize][LabelText("Trader Name")][TextArea(1,1)]internal string m_name = "Knarr";

    [BoxGroup("Knarr Configuration/Interaction Ranges")]
    [OdinSerialize][LabelText("Stand Distance")][Range(5f, 50f)]private float m_standRange = 15f;
    [BoxGroup("Knarr Configuration/Interaction Ranges")]
    [OdinSerialize][LabelText("Greet Distance")][Range(1f, 20f)]private float m_greetRange = 5f;
    [BoxGroup("Knarr Configuration/Interaction Ranges")]
    [OdinSerialize][LabelText("Bye Distance")][Range(1f, 20f)]private float m_byeRange = 7.5f;

    [TitleGroup("Dialog Settings")]
    [BoxGroup("Dialog Settings/Timing")]
    [OdinSerialize][LabelText("Hide Dialog Delay")]private float m_hideDialogDelay = 5f;
    [BoxGroup("Dialog Settings/Timing")]
    [OdinSerialize][LabelText("Random Talk Interval")]private float m_randomTalkInterval = 240f;

    [TabGroup("Dialog Settings/Lines", "Random Talk")]
    [OdinSerialize][ListDrawerSettings(ShowIndexLabels = true)]private List<string> m_randomTalk = new List<string>
    {
        "You've probably met my cousin",
        "Have you seen Haldor around?",
        "You waste most of your money by spending it.",
        "Another Viking, I wonder what you'll want? More weapons? Fine...",
        "Shop smart, shop Knarr"
    };
    [TabGroup("Dialog Settings/Lines", "Random Talk")]
    [OdinSerialize][Title("FX List")][HideLabel]private EffectList m_randomTalkFX = new EffectList();

    [TabGroup("Dialog Settings/Lines", "Greet")]
    [OdinSerialize][ListDrawerSettings(ShowIndexLabels = true)]private List<string> m_randomGreets = new List<string>
    {
        "Welcome to the shop!",
        "Hello traveler",
        "Shop smart, shop Knarr",
        "Haldor's only taken the worthless items. I still have the good stuff.",
        "Whadya buyin!? Heard that in a game once."
    };
    [TabGroup("Dialog Settings/Lines", "Greet")]
    [OdinSerialize][Title("FX List")][HideLabel]private EffectList m_randomGreetFX = new EffectList();

    [TabGroup("Dialog Settings/Lines", "Goodbye")]
    [OdinSerialize][ListDrawerSettings(ShowIndexLabels = true)]private List<string> m_randomGoodbye = new List<string>
    {
        "See you soon!",
        "Come back when you like.",
        "If you see Haldor kick him for me.",
        "If you need to learn how to talk to an asshole. Just go see Haldor",
        "Please rate me on Yelp"
    };
    [TabGroup("Dialog Settings/Lines", "Goodbye")]
    [OdinSerialize][Title("FX List")][HideLabel]private EffectList m_randomGoodbyeFX = new EffectList();

    [TabGroup("Dialog Settings/Lines", "Trade")]
    [OdinSerialize][ListDrawerSettings(ShowIndexLabels = true)]private List<string> m_randomStartTrade = new List<string>
    {
        "Feel free to look at my wares",
        "Check out my items.",
        "Want the best deals? The trick is to stop thinking of it as 'your' money",
        "well, they had to do something with the coins"
    };
    [TabGroup("Dialog Settings/Lines", "Trade")]
    [OdinSerialize][Title("FX List")][HideLabel]private EffectList m_randomStartTradeFX = new EffectList();

    [TabGroup("Dialog Settings/Lines", "Buy")]
    [OdinSerialize][ListDrawerSettings(ShowIndexLabels = true)]private List<string> m_randomBuy = new List<string>
    {
        "Wonderful choice"
    };
    [TabGroup("Dialog Settings/Lines", "Buy")]
    [OdinSerialize][Title("FX List")][HideLabel]private EffectList m_randomBuyFX = new EffectList();

    [TabGroup("Dialog Settings/Lines", "Sell")]
    [OdinSerialize][ListDrawerSettings(ShowIndexLabels = true)]private List<string> m_randomSell = new List<string>
    {
        "Enjoy",
        "Here's your things",
        "Stock up while you can.",
        "Shop smart, shop Knarr",
        "i'll spend that on a hot tub and some mead"
    };
    [TabGroup("Dialog Settings/Lines", "Sell")]
    [OdinSerialize][Title("FX List")][HideLabel]private EffectList m_randomSellFX = new EffectList();
    
    
    [BoxGroup("Knarr Configuration/State")]
    [OdinSerialize][ReadOnly][ShowInInspector] private bool m_didGreet;
    [BoxGroup("Knarr Configuration/State")]
    [OdinSerialize][ReadOnly][ShowInInspector] private bool m_didGoodbye;

    [TitleGroup("Components")]
    [BoxGroup("Components/References")]
    [OdinSerialize][Required][ChildGameObjectsOnly] private Animator m_animator;
    [BoxGroup("Components/References")]
    [OdinSerialize][Required] internal ZNetView m_netview;
    [BoxGroup("Components/References")]
    [OdinSerialize] internal SnapToGround _snapper;

    [BoxGroup("Components/Store")]
    [OdinSerialize][AssetsOnly][InfoBox("Reference to the OdinStore prefab/asset")]
    internal OdinStore _store;

    [BoxGroup("Components/Behavior")]
    [OdinSerialize][LabelText("Head Turn Speed")][Range(0.5f, 10f)]
    internal float m_headTurnSpeed = 3f;

    [System.NonSerialized] private Transform m_headBone;
    [System.NonSerialized] private Transform[] m_neckChain;
    [System.NonSerialized] private float m_lookAtWeight;

    [TitleGroup("Scene Setup")]
    [BoxGroup("Scene Setup/Trade Inventory")]
    [OdinSerialize][ListDrawerSettings(ShowIndexLabels = true, ListElementLabelName = "@GetItemLabel()")]
    private List<KnarrItem> m_tradeInventory = new List<KnarrItem>();

    [TitleGroup("Scene Prefabs")]
    [InfoBox("Assign prefabs to slots. Empty slots will show as faded gizmos with X marks. Use the offset fields below to position them.", InfoMessageType.Info)]

    [TabGroup("Scene Prefabs/Categories", "Main Structures")]
    [OdinSerialize][ListDrawerSettings(ShowIndexLabels = true, ListElementLabelName = "@GetPrefabName()", Expanded = true)]
    [InfoBox("Wagons, tents, large structures. Click + to add slots, drag prefabs, edit labels & offsets.", InfoMessageType.Info)]
    private List<SpawnSlot> m_mainStructures = new List<SpawnSlot>();

    [TabGroup("Scene Prefabs/Categories", "Storage")]
    [OdinSerialize][ListDrawerSettings(ShowIndexLabels = true, ListElementLabelName = "@GetPrefabName()", Expanded = true)]
    [InfoBox("Chests and storage containers. Click + to add more slots.", InfoMessageType.Info)]
    private List<SpawnSlot> m_storage = new List<SpawnSlot>();

    [TabGroup("Scene Prefabs/Categories", "Lighting")]
    [OdinSerialize][ListDrawerSettings(ShowIndexLabels = true, ListElementLabelName = "@GetPrefabName()", Expanded = true)]
    [InfoBox("Lamps, torches, campfires, light sources. Click + to add slots.", InfoMessageType.Info)]
    private List<SpawnSlot> m_lighting = new List<SpawnSlot>();

    [TabGroup("Scene Prefabs/Categories", "Furniture")]
    [OdinSerialize][ListDrawerSettings(ShowIndexLabels = true, ListElementLabelName = "@GetPrefabName()", Expanded = true)]
    [InfoBox("Tables, chairs, carpets, maptables. Click + to add slots.", InfoMessageType.Info)]
    private List<SpawnSlot> m_furniture = new List<SpawnSlot>();

    [TabGroup("Scene Prefabs/Categories", "Decorations")]
    [OdinSerialize][ListDrawerSettings(ShowIndexLabels = true, ListElementLabelName = "@GetPrefabName()", Expanded = true)]
    [InfoBox("Runes, barrels, clothesracks, decorative items. Click + to add slots.", InfoMessageType.Info)]
    private List<SpawnSlot> m_decorations = new List<SpawnSlot>();

    [TabGroup("Scene Prefabs/Categories", "Additional")]
    [OdinSerialize][ListDrawerSettings(ShowIndexLabels = true, ListElementLabelName = "@GetPrefabName()", Expanded = true)]
    [InfoBox("Extra items arranged in a circle. Change radius in Spawn Settings below.", InfoMessageType.Info)]
    private List<SpawnSlot> m_additionalItems = new List<SpawnSlot>();

    [TitleGroup("Spawn Settings")]
    [BoxGroup("Spawn Settings/Circle Layout")]
    [OdinSerialize][LabelText("Additional Items Radius")][Range(2f, 20f)]
    [InfoBox("Radius for arranging 'Additional' items in a circle")]
    private float m_decorationRadius = 7f;

    [BoxGroup("Scene Setup/Debug Visualization")]
    [OdinSerialize][LabelText("Show Spawn Gizmos")]private bool m_showSpawnGizmos = true;
    [BoxGroup("Scene Setup/Debug Visualization")]
    [OdinSerialize][LabelText("Gizmo Size")][Range(0.2f, 2f)]private float m_gizmoSize = 0.5f;

    [BoxGroup("Scene Setup/Spawned Objects")]
    [OdinSerialize][ReadOnly][ShowInInspector] private List<GameObject> m_spawnedObjects = new List<GameObject>();

    #endregion

    #region Debug Visualization

    private void OnDrawGizmos()
    {
        if (!m_showSpawnGizmos) return;

        // Draw interaction ranges
        Gizmos.color = new Color(0f, 1f, 0f, 0.1f);
        DrawWireCircle(transform.position, m_greetRange);

        Gizmos.color = new Color(1f, 1f, 0f, 0.1f);
        DrawWireCircle(transform.position, m_standRange);

        Gizmos.color = new Color(1f, 0f, 0f, 0.1f);
        DrawWireCircle(transform.position, m_byeRange);

        // Draw spawn point previews - ALWAYS show for all slots

        // Main Structures (brown/tan cubes)
        DrawSpawnSlots(m_mainStructures, new Color(0.6f, 0.3f, 0f), GizmoShape.Cube);

        // Storage (gold cubes)
        DrawSpawnSlots(m_storage, new Color(0.8f, 0.6f, 0f), GizmoShape.Cube);

        // Lighting (yellow capsules)
        DrawSpawnSlots(m_lighting, new Color(1f, 1f, 0f), GizmoShape.Capsule);

        // Furniture (green cubes)
        DrawSpawnSlots(m_furniture, new Color(0.4f, 0.8f, 0.4f), GizmoShape.Cube);

        // Decorations (purple spheres)
        DrawSpawnSlots(m_decorations, new Color(0.5f, 0f, 1f), GizmoShape.Sphere);

        // Additional items in circle (orange spheres)
        for (int i = 0; i < m_additionalItems.Count; i++)
        {
            if (m_additionalItems[i] == null) continue;

            float angle = (360f / m_additionalItems.Count) * i;
            Vector3 localPos = Quaternion.Euler(0, angle, 0) * (Vector3.forward * m_decorationRadius);
            Vector3 worldPos = transform.position + transform.TransformDirection(localPos);

            bool hasAssignment = m_additionalItems[i].prefab != null;
            Gizmos.color = hasAssignment ? new Color(1f, 0.5f, 0f, 0.8f) : new Color(1f, 0.5f, 0f, 0.3f);
            DrawSpawnGizmo(worldPos, GizmoShape.Sphere, m_additionalItems[i].name, hasAssignment);
        }

        // Draw circle for additional items if there are any
        if (m_additionalItems.Count > 0)
        {
            Gizmos.color = new Color(1f, 0.5f, 0f, 0.3f);
            DrawWireCircle(transform.position, m_decorationRadius);
        }
    }

    private void DrawSpawnSlots(List<SpawnSlot> slots, Color baseColor, GizmoShape shape)
    {
        if (slots == null) return;

        foreach (var slot in slots)
        {
            if (slot == null) continue;

            // Skip disabled slots entirely
            if (!slot.enabled) continue;

            Vector3 worldPos = transform.position + transform.TransformDirection(slot.offset);
            bool hasAssignment = slot.prefab != null;

            Gizmos.color = hasAssignment ? baseColor : new Color(baseColor.r, baseColor.g, baseColor.b, 0.3f);
            DrawSpawnGizmo(worldPos, shape, slot.name, hasAssignment);
        }
    }

    private enum GizmoShape { Cube, Sphere, Capsule }

    private void DrawSpawnGizmo(Vector3 worldPos, GizmoShape shape, string label, bool isAssigned)
    {
        // Draw line to spawn point
        Gizmos.DrawLine(transform.position, worldPos);

        // Draw shape based on type
        switch (shape)
        {
            case GizmoShape.Cube:
                Gizmos.DrawWireCube(worldPos, Vector3.one * m_gizmoSize);
                if (!isAssigned)
                {
                    // Draw X inside for empty slots
                    float halfSize = m_gizmoSize * 0.5f;
                    Gizmos.DrawLine(worldPos + new Vector3(-halfSize, 0, -halfSize), worldPos + new Vector3(halfSize, 0, halfSize));
                    Gizmos.DrawLine(worldPos + new Vector3(halfSize, 0, -halfSize), worldPos + new Vector3(-halfSize, 0, halfSize));
                }
                break;
            case GizmoShape.Sphere:
                Gizmos.DrawWireSphere(worldPos, m_gizmoSize * 0.5f);
                if (!isAssigned)
                {
                    // Draw small X for empty slots
                    float size = m_gizmoSize * 0.3f;
                    Gizmos.DrawLine(worldPos + new Vector3(-size, 0, -size), worldPos + new Vector3(size, 0, size));
                    Gizmos.DrawLine(worldPos + new Vector3(size, 0, -size), worldPos + new Vector3(-size, 0, size));
                }
                break;
            case GizmoShape.Capsule:
                // Draw capsule as cylinder with spheres
                float capsuleHeight = m_gizmoSize * 1.5f;
                float capsuleRadius = m_gizmoSize * 0.3f;
                Vector3 top = worldPos + Vector3.up * (capsuleHeight * 0.5f);
                Vector3 bottom = worldPos - Vector3.up * (capsuleHeight * 0.5f);

                Gizmos.DrawWireSphere(top, capsuleRadius);
                Gizmos.DrawWireSphere(bottom, capsuleRadius);

                // Draw lines connecting the spheres
                Gizmos.DrawLine(top + Vector3.forward * capsuleRadius, bottom + Vector3.forward * capsuleRadius);
                Gizmos.DrawLine(top - Vector3.forward * capsuleRadius, bottom - Vector3.forward * capsuleRadius);
                Gizmos.DrawLine(top + Vector3.right * capsuleRadius, bottom + Vector3.right * capsuleRadius);
                Gizmos.DrawLine(top - Vector3.right * capsuleRadius, bottom - Vector3.right * capsuleRadius);

                if (!isAssigned)
                {
                    // Draw X for empty slots
                    Gizmos.DrawLine(worldPos + new Vector3(-capsuleRadius, 0, -capsuleRadius), worldPos + new Vector3(capsuleRadius, 0, capsuleRadius));
                    Gizmos.DrawLine(worldPos + new Vector3(capsuleRadius, 0, -capsuleRadius), worldPos + new Vector3(-capsuleRadius, 0, capsuleRadius));
                }
                break;
        }

        #if UNITY_EDITOR
        // Draw label with color indicator
        string prefix = isAssigned ? "✓ " : "○ ";
        UnityEditor.Handles.Label(worldPos + Vector3.up * (m_gizmoSize + 0.3f), prefix + label);
        #endif
    }

    private void DrawWireCircle(Vector3 center, float radius, int segments = 32)
    {
        float angleStep = 360f / segments;
        Vector3 previousPoint = center + Vector3.forward * radius;

        for (int i = 1; i <= segments; i++)
        {
            float angle = angleStep * i;
            Vector3 newPoint = center + Quaternion.Euler(0, angle, 0) * (Vector3.forward * radius);
            Gizmos.DrawLine(previousPoint, newPoint);
            previousPoint = newPoint;
        }
    }

    #endregion

    #region Scene Building Methods

    [Button("Build Trader Scene", ButtonSizes.Large)]
    [GUIColor(0.4f, 0.8f, 1f)]
    [PropertySpace(SpaceBefore = 10)]
    private void BuildTraderScene()
    {
        #if UNITY_EDITOR
        ClearScene();

        int spawnedCount = 0;

        // Spawn all slot categories
        spawnedCount += SpawnSlotCategory(m_mainStructures, "Structure");
        spawnedCount += SpawnSlotCategory(m_storage, "Storage");
        spawnedCount += SpawnSlotCategory(m_lighting, "Light");
        spawnedCount += SpawnSlotCategory(m_furniture, "Furniture");
        spawnedCount += SpawnSlotCategory(m_decorations, "Decoration");

        // Spawn additional items in circle (only count enabled items for angle calculation)
        var enabledAdditional = new List<SpawnSlot>();
        foreach (var item in m_additionalItems)
        {
            if (item?.enabled == true && item.prefab != null)
                enabledAdditional.Add(item);
        }

        for (int i = 0; i < enabledAdditional.Count; i++)
        {
            float angle = (360f / enabledAdditional.Count) * i;
            Vector3 position = Quaternion.Euler(0, angle, 0) * (Vector3.forward * m_decorationRadius);
            SpawnPrefab(enabledAdditional[i].prefab, position, enabledAdditional[i].name);
            spawnedCount++;
        }

        Debug.Log($"[Knarr] Built trader scene with {spawnedCount} objects around {m_name}");
        #endif
    }

    private int SpawnSlotCategory(List<SpawnSlot> slots, string categoryPrefix)
    {
        #if UNITY_EDITOR
        if (slots == null) return 0;

        int count = 0;
        foreach (var slot in slots)
        {
            // Only spawn if enabled and has a prefab assigned
            if (slot?.enabled == true && slot.prefab != null)
            {
                SpawnPrefab(slot.prefab, slot.offset, slot.name);
                count++;
            }
        }
        return count;
        #else
        return 0;
        #endif
    }

    [Button("Clear Scene", ButtonSizes.Medium)]
    [GUIColor(1f, 0.4f, 0.4f)]
    private void ClearScene()
    {
        #if UNITY_EDITOR
        for (int i = m_spawnedObjects.Count - 1; i >= 0; i--)
        {
            if (m_spawnedObjects[i] != null)
            {
                DestroyImmediate(m_spawnedObjects[i]);
            }
        }
        m_spawnedObjects.Clear();
        Debug.Log($"[Knarr] Cleared scene for {m_name}");
        #endif
    }

    private void SpawnPrefab(GameObject prefab, Vector3 localOffset, string objectName)
    {
        #if UNITY_EDITOR
        GameObject spawned = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
        if (spawned != null)
        {
            spawned.transform.SetParent(transform);
            spawned.transform.localPosition = localOffset;
            spawned.name = objectName;
            m_spawnedObjects.Add(spawned);
            Undo.RegisterCreatedObjectUndo(spawned, "Spawn " + objectName);
        }
        #endif
    }

    #endregion
    
    
    
    #region Runtime Behavior

    private static Knarr m_instance;
    private static readonly int BlendHash = Animator.StringToHash("Blend");
    private static readonly int ShuffleRightHash = Animator.StringToHash("ShuffleRight");
    private static readonly int ShuffleLeftHash = Animator.StringToHash("ShuffleLeft");

    [BoxGroup("Components/Behavior")]
    [OdinSerialize][LabelText("Body Turn Speed")][Range(0.5f, 5f)]
    internal float m_bodyTurnSpeed = 1.5f;
    [BoxGroup("Components/Behavior")]
    [OdinSerialize][LabelText("Head Angle Before Body Turns")][Range(20f, 70f)]
    internal float m_bodyTurnThreshold = 45f;

    [System.NonSerialized] private bool m_isTurning;

    public static Knarr instance => m_instance;

    private void Awake()
    {
        m_instance = this;
        m_animator = GetComponentInChildren<Animator>();

        // Find head bone via LookAt (which sits on troll_head), then destroy IK-based components
        var lookAt = GetComponentInChildren<LookAt>();
        if (lookAt != null)
        {
            m_headBone = lookAt.transform;
            Destroy(lookAt);
        }
        else
        {
            m_headBone = GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t => t.name == "troll_head");
        }

        if (m_headBone != null)
        {
            var limiter = m_headBone.GetComponent<HeadRotationLimiter>();
            if (limiter != null) Destroy(limiter);

            // Build neck chain: spine_upper → neck_01 → neck_02 → neck_03 → head
            var allTransforms = GetComponentsInChildren<Transform>(true);
            m_neckChain = new[] { "troll_spine_upper", "troll_neck_01", "troll_neck_02", "troll_neck_03", "troll_head" }
                .Select(n => allTransforms.FirstOrDefault(t => t.name == n))
                .Where(t => t != null)
                .ToArray();
        }
    }

    private void Start()
    {
        InvokeRepeating(nameof(RandomTalk), m_randomTalkInterval, m_randomTalkInterval);
        if (_snapper != null)
        {
            SnapToGround.SnappAll();
        }

        // Spawn all scene objects at runtime
        SpawnSceneObjects();
    }

    /// <summary>
    /// Spawns all configured scene objects from spawn slots
    /// </summary>
    private void SpawnSceneObjects()
    {
        m_spawnedObjects.Clear();

        // Spawn main structures (wagons, tents)
        SpawnSlots(m_mainStructures);

        // Spawn storage containers (chests)
        SpawnSlots(m_storage);

        // Spawn lighting (lamps, fires)
        SpawnSlots(m_lighting);

        // Spawn furniture (tables, chairs)
        SpawnSlots(m_furniture);

        // Spawn decorations (runes, barrels)
        SpawnSlots(m_decorations);

        // Spawn additional items in a circle
        for (int i = 0; i < m_additionalItems.Count; i++)
        {
            var slot = m_additionalItems[i];
            if (slot == null || !slot.enabled || slot.prefab == null) continue;

            float angle = (360f / m_additionalItems.Count) * i;
            Vector3 localPos = Quaternion.Euler(0, angle, 0) * (Vector3.forward * m_decorationRadius);
            Vector3 worldPos = transform.position + transform.TransformDirection(localPos);

            InstantiateSlot(slot, worldPos);
        }
    }

    /// <summary>
    /// Spawns a list of spawn slots at their configured offsets
    /// </summary>
    private void SpawnSlots(List<SpawnSlot> slots)
    {
        if (slots == null) return;

        foreach (var slot in slots)
        {
            if (slot == null || !slot.enabled || slot.prefab == null) continue;

            Vector3 worldPos = transform.position + transform.TransformDirection(slot.offset);
            Debug.Log($"[Knarr] SpawnSlot: {slot.name}, offset={slot.offset}, localToWorld={transform.TransformDirection(slot.offset)}, worldPos={worldPos}");
            InstantiateSlot(slot, worldPos);
        }
    }

    /// <summary>
    /// Instantiates a single spawn slot prefab at the given position
    /// </summary>
    private void InstantiateSlot(SpawnSlot slot, Vector3 worldPosition)
    {
        if (slot.prefab == null) return;

        // Deactivate source so clone is born inactive (Awake won't run)
        bool wasActive = slot.prefab.activeSelf;
        slot.prefab.SetActive(false);

        GameObject instance = Instantiate(slot.prefab, worldPosition, Quaternion.identity, null);

        // Restore source immediately
        slot.prefab.SetActive(wasActive);

        instance.name = $"{slot.name} ({slot.prefab.name})";

        // Strip networking/interaction while still inactive
        StripAllComponents(instance);

        // Activate — ZNetView is gone, no registration
        instance.SetActive(true);

        m_spawnedObjects.Add(instance);
    }

    /// <summary>
    /// Recursively strips all non-visual MonoBehaviours.
    /// Props are decorative only — keep renderers, meshes, LOD, particles, lights, animators.
    /// Called on inactive objects so DestroyImmediate is safe.
    /// </summary>
    private void StripAllComponents(GameObject obj)
    {
        var behaviours = obj.GetComponents<MonoBehaviour>();
        foreach (var mb in behaviours)
        {
            if (mb == null) continue;
            var type = mb.GetType();
            if (IsVisualComponent(type)) continue;
            DestroyImmediate(mb);
        }

        var znet = obj.GetComponent<ZNetView>();
        if (znet != null)
            DestroyImmediate(znet);

        foreach (Transform child in obj.transform)
            StripAllComponents(child.gameObject);
    }

    private static bool IsVisualComponent(System.Type type)
    {
        var name = type.Name;
        return name == "MeshFilter" || name == "MeshRenderer" || name == "SkinnedMeshRenderer" ||
               name == "LODGroup" || name == "Animator" || name == "Animation" ||
               name == "ParticleSystem" || name == "ParticleSystemRenderer" ||
               name == "Light" || name == "LightLOD" ||
               name == "TrailRenderer" || name == "LineRenderer";
    }

    private void OnDestroy()
    {
        if (m_instance == this)
        {
            m_instance = null;
        }

        // Clean up spawned objects
        CleanupSpawnedObjects();
    }

    /// <summary>
    /// Destroys all spawned scene objects
    /// </summary>
    private void CleanupSpawnedObjects()
    {
        foreach (var obj in m_spawnedObjects)
        {
            if (obj != null)
            {
                Destroy(obj);
            }
        }
        m_spawnedObjects.Clear();
    }

    private void Update()
    {
        // Unused in NewTrader but kept for compatibility
    }

    private void LateUpdate()
    {
        if(m_animator == null || m_headBone == null)
            return;

        var closestPlayer = Player.GetClosestPlayer(transform.position, m_standRange);
        bool hasTarget = closestPlayer != null;

        float targetWeight = hasTarget ? 1f : 0f;
        m_lookAtWeight = Mathf.MoveTowards(m_lookAtWeight, targetWeight, Time.deltaTime * m_headTurnSpeed);

        if(hasTarget)
        {
            m_animator.SetFloat(BlendHash, 1f);

            float distance = Vector3.Distance(closestPlayer.transform.position, transform.position);

            if(!m_didGreet && distance <= m_greetRange)
            {
                m_didGreet = true;
                m_didGoodbye = false;
                Say(m_randomGreets, "Greet");
                PlayRandomFX(m_randomGreetFX);
            }

            if(m_didGreet && !m_didGoodbye && distance >= m_byeRange)
            {
                m_didGoodbye = true;
                m_didGreet = false;
                Say(m_randomGoodbye, "Greet");
                PlayRandomFX(m_randomGoodbyeFX);
            }

            // Body rotation: turn toward player when head angle exceeds threshold
            var dirToPlayer = closestPlayer.transform.position - transform.position;
            dirToPlayer.y = 0f;
            if(dirToPlayer.sqrMagnitude > 0.01f)
            {
                float signedAngle = Vector3.SignedAngle(transform.forward, dirToPlayer, Vector3.up);
                if(Mathf.Abs(signedAngle) > m_bodyTurnThreshold)
                {
                    if(!m_isTurning)
                    {
                        m_isTurning = true;
                        m_animator.SetTrigger(signedAngle > 0f ? ShuffleLeftHash : ShuffleRightHash);
                    }
                    var targetRot = Quaternion.LookRotation(dirToPlayer, Vector3.up);
                    transform.rotation = Quaternion.RotateTowards(
                        transform.rotation, targetRot, m_bodyTurnSpeed * 60f * Time.deltaTime);
                }
                else
                {
                    m_isTurning = false;
                }
            }
        }
        else
        {
            m_animator.SetFloat(BlendHash, 0f);
            m_isTurning = false;
        }

        if(m_lookAtWeight < 0.001f || m_neckChain == null || m_neckChain.Length == 0)
            return;

        // Distributed look-at: spread rotation across spine/neck/head chain
        if(hasTarget)
        {
            var targetPoint = closestPlayer.GetHeadPoint();
            var direction = targetPoint - m_headBone.position;
            if(direction.sqrMagnitude < 0.01f) return;

            var worldTarget = Quaternion.LookRotation(direction, transform.up);
            var localTarget = Quaternion.Inverse(m_headBone.parent.rotation) * worldTarget;
            var animPose = m_headBone.localRotation;
            float totalAngle = Quaternion.Angle(animPose, localTarget);
            if(totalAngle > 90f)
                totalAngle = 90f;

            // Weight distribution: spine gets least, head gets most
            // [spine_upper, neck_01, neck_02, neck_03, head]
            float[] weights = { 0.08f, 0.12f, 0.15f, 0.25f, 0.40f };
            for(int i = 0; i < m_neckChain.Length; i++)
            {
                var bone = m_neckChain[i];
                float w = (i < weights.Length ? weights[i] : 0.1f) * m_lookAtWeight;
                var boneAnimPose = bone.localRotation;
                var boneDir = targetPoint - bone.position;
                if(boneDir.sqrMagnitude < 0.01f) continue;
                var boneWorldTarget = Quaternion.LookRotation(boneDir, transform.up);
                var boneLocalTarget = Quaternion.Inverse(bone.parent.rotation) * boneWorldTarget;
                float boneAngle = Quaternion.Angle(boneAnimPose, boneLocalTarget);
                if(boneAngle > 90f)
                    boneLocalTarget = Quaternion.RotateTowards(boneAnimPose, boneLocalTarget, 90f);
                bone.localRotation = Quaternion.Slerp(boneAnimPose, boneLocalTarget, w);
            }
        }
    }

    private void RandomTalk()
    {
        // Check if standing (Blend > 0.5) and player in range
        if (m_animator != null && m_animator.GetFloat(BlendHash) > 0.5f &&
            !StoreGui.IsVisible() &&
            Player.IsPlayerInRange(transform.position, m_greetRange))
        {
            Say(m_randomTalk, "Talk");
            PlayRandomFX(m_randomTalkFX);
        }
    }

    private void Say(List<string> texts, string trigger)
    {
        // NewTrader doesn't check Count - matches that behavior
        Say(texts[UnityEngine.Random.Range(0, texts.Count)], trigger);
    }

    private void Say(string text, string trigger)
    {
        Chat.instance.SetNpcText(gameObject, Vector3.up * 1.5f, 20f, m_hideDialogDelay, "", text, false);
        if (trigger.Length > 0 && m_animator != null)
        {
            m_animator.SetTrigger(trigger);
        }
    }

    public void OnSold()
    {
        Say(m_randomSell, "Sell");
        PlayRandomFX(m_randomSellFX);
    }

    public void OnBought()
    {
        Say(m_randomBuy, "Buy");
    }

    private void PlayRandomFX(EffectList fxList)
    {
        if (fxList.m_effectPrefabs == null || fxList.m_effectPrefabs.Length == 0) return;
        var fx = fxList.m_effectPrefabs[UnityEngine.Random.Range(0, fxList.m_effectPrefabs.Length)];
        if (fx.m_prefab == null) return;
        var instance = Instantiate(fx.m_prefab, transform.position, Quaternion.identity);
        var audioSource = instance.GetComponent<AudioSource>();
        if (audioSource != null && AudioMan.instance != null)
        {
            audioSource.outputAudioMixerGroup = AudioMan.instance.m_ambientMixer;
        }
    }

    #endregion

    #region Hoverable & Interactable Implementation

    public string GetHoverText()
    {
        if (OdinStore.instance != null && OdinStore.instance.IsActive())
            return "";
        return Localization.instance.Localize(m_name + "\n[<color=yellow><b>$KEY_Use</b></color>] $raven_interact");
    }

    public string GetHoverName()
    {
        return Localization.instance.Localize(m_name);
    }

    public float GetHoverOffset() => 0f;

    public bool Interact(Humanoid character, bool hold, bool alt)
    {
        if (hold)
            return false;

        if (OdinStore.instance != null)
            OdinStore.instance.Show();

        if (m_randomStartTrade.Count > 0)
            Say(m_randomStartTrade, "Talk");

        PlayRandomFX(m_randomStartTradeFX);
        return true;
    }

    public bool UseItem(Humanoid user, ItemDrop.ItemData item)
    {
        return false;
    }

    #endregion
}


[Serializable]
public class SpawnSlot
{
    [OdinSerialize][HorizontalGroup("Slot", Width = 100)][HideLabel][PreviewField(50)]
    [AssetsOnly]
    public GameObject prefab;

    [OdinSerialize][VerticalGroup("Slot/Info")][HorizontalGroup("Slot/Info/Top")]
    [LabelText("Enabled")][ToggleLeft]
    public bool enabled = true;

    [OdinSerialize][HorizontalGroup("Slot/Info/Top")][LabelText("Label")][HideLabel]
    public string name = "New Slot";

    [OdinSerialize][VerticalGroup("Slot/Info")][LabelText("Position Offset")]
    public Vector3 offset = Vector3.zero;

    public string GetPrefabName()
    {
        string statusIcon = enabled ? (prefab != null ? "✓" : "○") : "✖";
        string prefabName = prefab != null ? $" ({prefab.name})" : "";
        return $"{statusIcon} {name}{prefabName}";
    }
}

[Serializable]
public class KnarrItem
{
    [OdinSerialize][HorizontalGroup("Item", Width = 150)][HideLabel][PreviewField(55)]
    private ItemDrop m_prefab;

    [OdinSerialize][VerticalGroup("Item/Info")][LabelText("Item")]
    private string m_itemName;

    [OdinSerialize][VerticalGroup("Item/Info")][LabelText("Stock")][Range(1, 999)]
    private int m_itemCount = 10;

    [OdinSerialize][HorizontalGroup("Item/Info/Pricing")][LabelText("Buy Price")]
    private int m_itemPurchaseFromPrice = 100;

    [OdinSerialize][HorizontalGroup("Item/Info/Pricing")][LabelText("Sell Price")]
    private int m_itemSellToCost = 50;

    [OdinSerialize][VerticalGroup("Item/Info")][LabelText("Required Key")]
    private string m_requiredKey = "";

    public ItemDrop Prefab => m_prefab;
    public int Count => m_itemCount;
    public int BuyPrice => m_itemPurchaseFromPrice;
    public int SellPrice => m_itemSellToCost;
    public string RequiredKey => m_requiredKey;

    public string GetItemLabel()
    {
        return !string.IsNullOrEmpty(m_itemName) ? m_itemName : (m_prefab != null ? m_prefab.name : "Empty Item");
    }
}