using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

[InitializeOnLoad]
public static class PigmanFSMTestPrefabBuilder
{
    private const string PrefabPath = "Assets/prefabs/Pigman_FSM_Test.prefab";
    private const string PigmanMaskPath = "Assets/sharon's prefabbb/PigmanMask.prefab";
    private const string PigmanControllerPath = "Assets/sharon's prefabbb/pigman controller.controller";
    private const string EnemyLocoPath = "Assets/Scripts/Level2/Data/L2_EnemyLocomotion.asset";
    private const string IceMatPath = "Assets/Material/VFX/M_IceEncasement.mat";
    private const string FireVfxPath = "Assets/VFXPACK_FIRE_WALLCOEUR/Prefab/VFX_Fire.prefab";
    private const string HitVfxPath = "Assets/4Tudio/ShallotStudio/Assets/Prefabs/VFX/FX_Hit_01.prefab";

    static PigmanFSMTestPrefabBuilder()
    {
        if (!File.Exists(PrefabPath))
        {
            EditorApplication.delayCall += EnsureTestPrefabExists;
        }
    }

    private static void EnsureTestPrefabExists()
    {
        if (!File.Exists(PrefabPath) && !EditorApplication.isCompiling && !EditorApplication.isUpdating)
        {
            CreateTestPrefab();
        }
    }

    [MenuItem("Tools/Pigman/Create Pigman FSM Test Prefab")]
    public static void CreateTestPrefab()
    {
        if (!AssetDatabase.IsValidFolder("Assets/prefabs"))
        {
            AssetDatabase.CreateFolder("Assets", "prefabs");
        }

        GameObject root = new GameObject("Pigman_FSM_Test");

        int enemyLayer = LayerMask.NameToLayer("Enemy");
        if (enemyLayer >= 0)
            root.layer = enemyLayer;

        // Physics & Navigation
        CapsuleCollider col = root.AddComponent<CapsuleCollider>();
        col.center = new Vector3(0f, 1f, 0f);
        col.radius = 0.5f;
        col.height = 1.5f;

        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.mass = 2f;
        rb.constraints = RigidbodyConstraints.FreezeRotation;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        NavMeshAgent agent = root.AddComponent<NavMeshAgent>();
        agent.updatePosition = false;
        agent.updateRotation = false;
        agent.stoppingDistance = 1.5f;
        agent.radius = 0.5f;
        agent.height = 2f;

        // Core Systems
        root.AddComponent<TagSystem>();

        GameObject groundCheck = new GameObject("GroundCheck");
        groundCheck.transform.SetParent(root.transform, false);
        groundCheck.transform.localPosition = Vector3.zero;

        LocomotionController motor = root.AddComponent<LocomotionController>();
        motor.groundCheck = groundCheck;
        motor.data = AssetDatabase.LoadAssetAtPath<LocomotionData>(EnemyLocoPath);

        int groundMask = 1 << LayerMask.NameToLayer("Default");
        int groundLayerIdx = LayerMask.NameToLayer("Ground");
        int interLayerIdx = LayerMask.NameToLayer("Interactables");
        if (groundLayerIdx >= 0) groundMask |= 1 << groundLayerIdx;
        if (interLayerIdx >= 0) groundMask |= 1 << interLayerIdx;
        motor.groundLayer = groundMask;

        OrientationController orientation = root.AddComponent<OrientationController>();
        orientation.isRotateWithAim = false;

        HealthComponent health = root.AddComponent<HealthComponent>();
        SerializedObject healthSO = new SerializedObject(health);
        healthSO.FindProperty("maxHealth").floatValue = 50f;
        healthSO.FindProperty("currentHealth").floatValue = 50f;
        healthSO.ApplyModifiedPropertiesWithoutUndo();

        root.AddComponent<StatusEffectListener>();

        // VFX setup for BurningVFX & VFXListener
        BurningVFX burningVfxComp = root.AddComponent<BurningVFX>();
        GameObject firePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FireVfxPath);
        if (firePrefab != null)
        {
            GameObject fireInstance = (GameObject)PrefabUtility.InstantiatePrefab(firePrefab);
            fireInstance.name = "BurningFireVFX";
            fireInstance.transform.SetParent(root.transform, false);
            fireInstance.transform.localPosition = new Vector3(0f, 0.9f, 0f);

            ParticleSystem firePs = fireInstance.GetComponent<ParticleSystem>();
            if (firePs == null)
                firePs = fireInstance.GetComponentInChildren<ParticleSystem>(true);

            if (firePs != null)
            {
                firePs.gameObject.SetActive(false);
                burningVfxComp.burningVFX = firePs.gameObject;
            }
            else
            {
                fireInstance.SetActive(false);
            }
        }

        GameObject frozenShell = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        frozenShell.name = "FrozenShell";
        Object.DestroyImmediate(frozenShell.GetComponent<Collider>());
        frozenShell.transform.SetParent(root.transform, false);
        frozenShell.transform.localPosition = new Vector3(0f, 1f, 0f);
        frozenShell.transform.localScale = new Vector3(1.6f, 1.8f, 1.6f);
        Material iceMat = AssetDatabase.LoadAssetAtPath<Material>(IceMatPath);
        if (iceMat != null)
            frozenShell.GetComponent<Renderer>().sharedMaterial = iceMat;
        frozenShell.SetActive(false);

        ParticleSystem hitPs = null;
        GameObject hitPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HitVfxPath);
        if (hitPrefab != null)
        {
            GameObject hitInstance = (GameObject)PrefabUtility.InstantiatePrefab(hitPrefab);
            hitInstance.name = "HitImpactVFX";
            hitInstance.transform.SetParent(root.transform, false);
            hitInstance.transform.localPosition = new Vector3(0f, 1f, 0f);
            hitPs = hitInstance.GetComponentInChildren<ParticleSystem>();
            if (hitPs != null)
            {
                var main = hitPs.main;
                main.playOnAwake = false;
            }
        }

        VFXListener vfxListener = root.AddComponent<VFXListener>();
        SerializedObject vfxSO = new SerializedObject(vfxListener);
        vfxSO.FindProperty("burningVFX").objectReferenceValue = burningVfxComp;
        vfxSO.FindProperty("frozenIceVFX").objectReferenceValue = frozenShell;
        if (hitPs != null)
            vfxSO.FindProperty("hitImpactVFX").objectReferenceValue = hitPs;
        vfxSO.ApplyModifiedPropertiesWithoutUndo();

        // Pigman Model & Animator
        Animator pigAnim = null;
        GameObject pigmanMaskAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PigmanMaskPath);
        if (pigmanMaskAsset != null)
        {
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(pigmanMaskAsset);
            model.name = "PigmanMask";
            model.transform.SetParent(root.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = new Vector3(3f, 3f, 3f);

            pigAnim = model.GetComponentInChildren<Animator>();
            if (pigAnim != null)
            {
                RuntimeAnimatorController animCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(PigmanControllerPath);
                if (animCtrl != null)
                    pigAnim.runtimeAnimatorController = animCtrl;
                pigAnim.applyRootMotion = false;
            }
        }

        // FSM Controller
        PigmanFSMController fsmController = root.AddComponent<PigmanFSMController>();
        if (pigAnim != null)
        {
            SerializedObject fsmSO = new SerializedObject(fsmController);
            fsmSO.FindProperty("animator").objectReferenceValue = pigAnim;
            fsmSO.ApplyModifiedPropertiesWithoutUndo();
        }

        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"[PigmanFSMTestPrefabBuilder] Created test prefab at {PrefabPath}");
    }
}
