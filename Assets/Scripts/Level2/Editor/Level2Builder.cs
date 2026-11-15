using System.Collections.Generic;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

/// <summary>
/// Tools > Level 2 menu.
///  - Build Frozen Lake Greybox: creates the whole Level 2 layout (banks, freezable lake, ice shrine,
///    thawing ice, brazier puzzle, enemies, gate, checkpoints, hints, HUD) in the open scene.
///  - Configure Selected Player: adds/sets everything the player needs for Level 2.
/// Safe to re-run: the old "Level2_FrozenLake" root is replaced.
/// </summary>
public static class Level2Builder
{
    const string RootName = "Level2_FrozenLake";
    const string MatFolder = "Assets/Material/Level2";
    const string DataFolder = "Assets/Scripts/Level2/Data";
    const string PigmanFsmPrefabPath = "Assets/prefabs/Pigman_FSM_Test.prefab";

    static int groundLayer, interLayer, enemyLayer;
    static Material snowMat, rockMat, stoneMat, enemyMat, orbMat, waterIceMat, deepWaterMat, iceBlockMat, emberMat;
    static PhysicsMaterial icePhys;
    static GameObject firePrefab, pigmanModel, pigmanFsmPrefab;
    static RuntimeAnimatorController pigmanController;
    static LocomotionData enemyLoco;

    // ------------------------------------------------------------------ BUILD
    [MenuItem("Tools/Level 2/Build Frozen Lake Greybox")]
    public static void Build()
    {
        groundLayer = LayerMask.NameToLayer("Ground");
        interLayer = LayerMask.NameToLayer("Interactables");
        enemyLayer = LayerMask.NameToLayer("Enemy");
        if (groundLayer < 0 || interLayer < 0 || enemyLayer < 0)
        {
            EditorUtility.DisplayDialog("Level 2", "Layers 'Ground', 'Interactables' and 'Enemy' must exist (Project Settings > Tags and Layers).", "OK");
            return;
        }

        GameObject old = GameObject.Find(RootName);
        if (old != null)
        {
            if (!EditorUtility.DisplayDialog("Level 2", "Replace the existing " + RootName + "?", "Replace", "Cancel")) return;
            Undo.DestroyObjectImmediate(old);
        }

        LoadAssets();

        GameObject root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Build Level 2");
        Transform env = Group(root, "Environment");
        Transform water = Group(root, "Lake");
        Transform puzzles = Group(root, "Puzzles");
        Transform enemies = Group(root, "Enemies");
        Transform triggers = Group(root, "Triggers");
        Transform hints = Group(root, "Hints");

        // Old flat floor from the empty scene would z-fight with the banks
        GameObject floor = GameObject.Find("Floor");
        if (floor != null && floor.transform.parent == null)
        {
            Undo.RecordObject(floor, "Disable Floor");
            floor.SetActive(false);
            Debug.Log("[Level2] Disabled the old 'Floor' object (re-enable it if you still need it).");
        }

        // ---------- Spawn ----------
        GameObject spawn = new GameObject("PlayerSpawn");
        spawn.transform.SetParent(root.transform);
        spawn.transform.position = new Vector3(0f, 1f, 3f);

        // ---------- Banks (walkable ground, top at y = 0) ----------
        Bank(env, "Bank1_Start", 0f, 10f, 16f, 20f);
        Bank(env, "Bank2", 0f, 31f, 16f, 10f);
        Bank(env, "Bank3", 0f, 55f, 16f, 10f);
        Bank(env, "Bank4_Arena", 0f, 84f, 22f, 32f);

        // Gate wall across the arena
        Box(env, "GateWall_L", new Vector3(-6.5f, 2f, 88f), new Vector3(9f, 4f, 1f), rockMat, 0);
        Box(env, "GateWall_R", new Vector3(6.5f, 2f, 88f), new Vector3(9f, 4f, 1f), rockMat, 0);

        // ---------- Lake ----------
        GameObject deep = GameObject.CreatePrimitive(PrimitiveType.Quad);
        deep.name = "DeepWater_Visual";
        deep.transform.SetParent(water);
        deep.transform.position = new Vector3(0f, -0.35f, 50f);
        deep.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        deep.transform.localScale = new Vector3(70f, 130f, 1f);
        Object.DestroyImmediate(deep.GetComponent<Collider>());
        deep.GetComponent<Renderer>().sharedMaterial = deepWaterMat;

        GameObject hazard = Box(water, "WaterHazard", new Vector3(0f, -1.6f, 50f), new Vector3(80f, 1.6f, 140f), null, 0);
        hazard.GetComponent<Renderer>().enabled = false;
        hazard.GetComponent<Collider>().isTrigger = true;
        hazard.AddComponent<WaterHazard>();

        // ---------- Zone 1: Ice Shrine (fire melts the seal, collect ICE) ----------
        Transform shrine = Group(puzzles.gameObject, "Z1_IceShrine");
        GameObject pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pedestal.name = "Pedestal";
        pedestal.transform.SetParent(shrine);
        pedestal.transform.position = new Vector3(5f, 0.2f, 14f);
        pedestal.transform.localScale = new Vector3(1.4f, 0.2f, 1.4f);
        pedestal.layer = groundLayer;
        pedestal.GetComponent<Renderer>().sharedMaterial = stoneMat;

        GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        orb.name = "IceElementOrb";
        orb.transform.SetParent(shrine);
        orb.transform.position = new Vector3(5f, 1.3f, 14f);
        orb.transform.localScale = Vector3.one * 0.5f;
        orb.GetComponent<Renderer>().sharedMaterial = orbMat;
        SphereCollider orbCol = orb.GetComponent<SphereCollider>();
        orbCol.isTrigger = true;
        orbCol.radius = 2.6f; // ~1.3 m reach so the player can grab it from the pedestal edge
        ElementPickup pickup = orb.AddComponent<ElementPickup>();
        pickup.elementTag = GameplayTags.Element.frost;

        GameObject seal = Box(shrine, "IceSeal", new Vector3(5f, 0.4f + 1.1f, 14f), new Vector3(1.8f, 2.2f, 1.8f), iceBlockMat, interLayer);
        MeltableIceBlock sealBlock = seal.AddComponent<MeltableIceBlock>();
        sealBlock.canRefreeze = false;
        pickup.sealedBy = sealBlock;
        Label(shrine, "ICE SHRINE", new Vector3(5f, 3.4f, 14f));

        // ---------- Zone 2: tutorial channel (freeze to cross) ----------
        Transform ch1 = Group(water.gameObject, "Z2_Channel_Tutorial");
        for (int i = 0; i < 3; i++)
            Tile(ch1, "Tile_" + i, 0f, 21f + i * 2f, 4f, 2f, LakeIceTile.StartState.Water, 0f);

        // ---------- Zone 3: Pigmen + thin (thawing) ice ----------
        Transform g1 = Group(enemies.gameObject, "Bank2_Pigmen");
        g1.gameObject.AddComponent<EnemyGroup>();
        PigmanEnemy(g1, "LakePigman_A", new Vector3(-4f, 0f, 32.5f),
            new[] { new Vector3(-5.5f, 0f, 32.5f), new Vector3(-1.5f, 0f, 32.5f) }, 9f, 12f);
        PigmanEnemy(g1, "LakePigman_B", new Vector3(4f, 0f, 32.5f),
            new[] { new Vector3(5.5f, 0f, 32.5f), new Vector3(1.5f, 0f, 32.5f) }, 9f, 12f);

        Transform thin = Group(water.gameObject, "Z3_ThinIce");
        float[] xs = { 0f, 1f, 2f, 1f, 0f, -1f, 0f };
        for (int i = 0; i < xs.Length; i++)
            Tile(thin, "ThinIce_" + i, xs[i], 37f + i * 2f, 3f, 2f, LakeIceTile.StartState.Water, 7f);
        Label(thin, "THIN ICE", new Vector3(0f, 2.5f, 36f));

        // ---------- Zone 4: brazier heat melts the bridge (douse with frost, then freeze) ----------
        Transform heat = Group(puzzles.gameObject, "Z4_HeatPuzzle");
        Brazier hotBrazier = MakeBrazier(heat, "Brazier_Hot", new Vector3(2.5f, 0f, 59f), true, true);
        hotBrazier.heatRadius = 8f;
        hotBrazier.meltInterval = 3f;
        hotBrazier.solvedWhen = Brazier.SolvedWhen.Unlit;
        Transform ch3 = Group(water.gameObject, "Z4_Channel_Heated");
        for (int i = 0; i < 4; i++)
            Tile(ch3, "Tile_" + i, 0f, 61f + i * 2f, 3f, 2f, LakeIceTile.StartState.Water, 0f);

        // ---------- Zone 5: arena + fire/ice gate ----------
        Transform g2 = Group(enemies.gameObject, "Arena_Guardians");
        EnemyGroup arenaGroup = g2.gameObject.AddComponent<EnemyGroup>();
        arenaGroup.clearedMessage = "Guardians defeated! Now light both braziers with FIRE.";
        Enemy(g2, "Guardian_A", new Vector3(-5f, 1f, 77f), 9f, 12f);
        Enemy(g2, "Guardian_B", new Vector3(5f, 1f, 77f), 9f, 12f);
        Enemy(g2, "Guardian_C", new Vector3(0f, 1f, 82f), 9f, 12f);

        Transform gateGroup = Group(puzzles.gameObject, "Z5_FireGate");
        Brazier gateL = MakeBrazier(gateGroup, "GateBrazier_L", new Vector3(-3.5f, 0f, 86f), false, false);
        Brazier gateR = MakeBrazier(gateGroup, "GateBrazier_R", new Vector3(3.5f, 0f, 86f), false, false);
        GameObject gateObj = Box(gateGroup, "Gate", new Vector3(0f, 2f, 88f), new Vector3(4f, 4f, 0.8f), stoneMat, 0);
        PuzzleGate gate = gateObj.AddComponent<PuzzleGate>();
        gate.conditions.Add(arenaGroup);
        gate.conditions.Add(gateL);
        gate.conditions.Add(gateR);
        Label(gateGroup, "LIGHT BOTH FLAMES", new Vector3(0f, 4.8f, 87.4f));

        // ---------- Exit ----------
        GameObject exit = Box(triggers, "LevelExit", new Vector3(0f, 1.5f, 96f), new Vector3(8f, 3f, 2f), null, 0);
        exit.GetComponent<Renderer>().enabled = false;
        exit.GetComponent<Collider>().isTrigger = true;
        LevelExit le = exit.AddComponent<LevelExit>();
        le.requiredCondition = gate;
        le.sceneName = "Level3";

        // ---------- Checkpoints ----------
        CheckpointAt(triggers, "Checkpoint_Bank2", 27.5f, 16f);
        CheckpointAt(triggers, "Checkpoint_Bank3", 51.5f, 16f);
        CheckpointAt(triggers, "Checkpoint_Arena", 69.5f, 22f);

        // ---------- Hints ----------
        Hint(hints, "Hint_Intro", new Vector3(0f, 1.5f, 4.5f), new Vector3(16f, 3f, 2f),
            "LEVEL 2 - THE FROZEN LAKE\nThe water is too deep and cold to swim. Find the Ice Shrine on the right.");
        Hint(hints, "Hint_Shrine", new Vector3(5f, 1.5f, 10.5f), new Vector3(6f, 3f, 3f),
            "An ICE orb is sealed in a block of ice.\nSwitch to FIRE (press 2 or Q) and attack the ice to melt it.");
        Hint(hints, "Hint_Freeze", new Vector3(0f, 1.5f, 18.5f), new Vector3(16f, 3f, 2f),
            "Switch to FROST (press 3) and attack the water to freeze a path.\nFIRE melts it back into water.");
        Hint(hints, "Hint_Pigmen", new Vector3(0f, 1.5f, 29.5f), new Vector3(16f, 3f, 1.5f),
            "Lake Pigmen ahead! Fire and plain attacks don't hurt them - only FROST does.");
        Hint(hints, "Hint_ThinIce", new Vector3(0f, 1.5f, 34.8f), new Vector3(16f, 3f, 1.5f),
            "Thin ice! These tiles thaw after a few seconds.\nWhen they start cracking, refreeze them with FROST.");
        Hint(hints, "Hint_Heat", new Vector3(0f, 1.5f, 53f), new Vector3(16f, 3f, 2f),
            "The brazier's heat keeps melting the ice.\nDouse it with FROST first, then freeze the channel.");
        Hint(hints, "Hint_Arena", new Vector3(0f, 1.5f, 72f), new Vector3(22f, 3f, 2f),
            "Defeat the guardians, then light BOTH braziers with FIRE to open the gate.\nTip: lure a Pigman onto ice and melt it with FIRE to sink it!");

        // ---------- HUD ----------
        BuildHUD(root.transform);

        // ---------- NavMesh ----------
        NavMeshSurface navSurface = env.gameObject.AddComponent<NavMeshSurface>();
        navSurface.collectObjects = CollectObjects.Children;
        navSurface.layerMask = 1 << groundLayer;
        navSurface.BuildNavMesh();
        SaveNavMeshAsset(navSurface);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = root;
        Debug.Log("[Level2] Frozen Lake greybox built. Next: Tools > Level 2 > Configure Selected Player.");
    }

    // ------------------------------------------------------------------ PLAYER
    [MenuItem("Tools/Level 2/Configure Selected Player")]
    public static void ConfigurePlayer()
    {
        GameObject player = Selection.activeGameObject;
        if (player == null || player.GetComponent<InputBroker>() == null)
        {
            InputBroker ib = Object.FindFirstObjectByType<InputBroker>();
            player = ib != null ? ib.gameObject : null;
        }
        if (player == null)
        {
            EditorUtility.DisplayDialog("Level 2", "No player found. Copy the Player (and HUD + Main Camera) from TestScene into this scene first, then select it.", "OK");
            return;
        }

        Undo.RegisterFullObjectHierarchyUndo(player, "Configure Level 2 Player");
        List<string> report = new List<string>();

        Ensure<TagSystem>(player, report);

        HealthComponent hp = Ensure<HealthComponent>(player, report);
        SerializedObject hso = new SerializedObject(hp);
        if (hso.FindProperty("maxHealth").floatValue <= 0f) hso.FindProperty("maxHealth").floatValue = 100f;
        hso.FindProperty("currentHealth").floatValue = hso.FindProperty("maxHealth").floatValue;
        hso.ApplyModifiedProperties();
        report.Add("Health set to full (" + hso.FindProperty("maxHealth").floatValue + ")");

        Ensure<StatusEffectListener>(player, report); // needed so hit-stun from attacking wears off

        WeaponController wc = player.GetComponent<WeaponController>();
        if (wc == null)
        {
            wc = Undo.AddComponent<WeaponController>(player);
            wc.avaliableWeapons = new[] { GameplayTags.Weapon.melee };
            report.Add("Added WeaponController (melee)");
        }

        ElementSystem es = Ensure<ElementSystem>(player, report);
        Undo.RecordObject(es, "Element setup");
        if (es.startingElements == null) es.startingElements = new List<string>();
        foreach (string e in new[] { GameplayTags.Element.none, GameplayTags.Element.fire })
            if (!es.startingElements.Contains(e)) es.startingElements.Add(e);
        es.currentSelectedElement = GameplayTags.Element.fire;
        report.Add("ElementSystem: starts with NONE + FIRE (fire from Level 1), FROST is collected in the level");

        JumpComponent jc = Ensure<JumpComponent>(player, report);
        Undo.RecordObject(jc, "Jump setup");

        MeleeAttackComponent mac = Ensure<MeleeAttackComponent>(player, report);
        Undo.RecordObject(mac, "Melee setup");
        int enemyL = LayerMask.NameToLayer("Enemy");
        int interL = LayerMask.NameToLayer("Interactables");
        if (enemyL >= 0 && interL >= 0)
        {
            mac.enemyLayers = (1 << enemyL) | (1 << interL);
        }
        report.Add("Configured JumpComponent and MeleeAttackComponent (Enemy + Interactables layers)");

        LocomotionController lc = player.GetComponent<LocomotionController>();
        if (lc != null)
        {
            Undo.RecordObject(lc, "Ground layers");
            lc.groundLayer |= (1 << LayerMask.NameToLayer("Ground")) | (1 << LayerMask.NameToLayer("Interactables"));
            report.Add("Ground layers now include Ground + Interactables (so frozen ice counts as ground)");
        }

        PlayerRespawn pr = Ensure<PlayerRespawn>(player, report);
        GameObject root = GameObject.Find(RootName);
        Transform spawn = root != null ? root.transform.Find("PlayerSpawn") : null;
        if (spawn != null)
        {
            Undo.RecordObject(pr, "Spawn");
            pr.startPoint = spawn;
            Undo.RecordObject(player.transform, "Move player");
            player.transform.position = spawn.position;
            report.Add("Player moved to PlayerSpawn");
        }

        foreach (Component c in player.GetComponents<Component>()) if (c != null) EditorUtility.SetDirty(c);
        EditorSceneManager.MarkSceneDirty(player.scene);
        Debug.Log("[Level2] Player configured:\n - " + string.Join("\n - ", report.ToArray()));
        EditorUtility.DisplayDialog("Level 2", "Player configured:\n\n- " + string.Join("\n- ", report.ToArray()), "OK");
    }

    // ------------------------------------------------------------------ HUD ONLY
    [MenuItem("Tools/Level 2/Add Element HUD")]
    public static void AddElementHUD()
    {
        Level2HUD existing = Object.FindFirstObjectByType<Level2HUD>(FindObjectsInactive.Include);
        if (existing != null)
        {
            Selection.activeGameObject = existing.gameObject;
            EditorUtility.DisplayDialog("Level 2", "This scene already has a Level 2 HUD (" + existing.name + ").", "OK");
            return;
        }
        GameObject root = GameObject.Find(RootName);
        BuildHUD(root != null ? root.transform : null);
        Level2HUD hud = Object.FindFirstObjectByType<Level2HUD>(FindObjectsInactive.Include);
        if (hud != null)
        {
            Undo.RegisterCreatedObjectUndo(hud.gameObject, "Add Level 2 HUD");
            Selection.activeGameObject = hud.gameObject;
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[Level2] Element HUD added (bottom-left: current element, top-centre: hint messages).");
    }

    // ------------------------------------------------------------------ PIECES
    static void Bank(Transform parent, string name, float x, float z, float sx, float sz)
    {
        const float depth = 4f;
        GameObject g = Box(parent, name, new Vector3(x, -depth * 0.5f, z), new Vector3(sx, depth, sz), snowMat, groundLayer);
        g.isStatic = true;
    }

    static LakeIceTile Tile(Transform parent, string name, float x, float z, float sx, float sz, LakeIceTile.StartState state, float thaw)
    {
        GameObject g = Box(parent, name, new Vector3(x, -0.15f, z), new Vector3(sx, 0.3f, sz), waterIceMat, interLayer);
        if (TagExists("Ice")) g.tag = "Ice";
        BoxCollider bc = g.GetComponent<BoxCollider>();
        bc.isTrigger = state == LakeIceTile.StartState.Water;

        FreezableWaterBridge fb = g.AddComponent<FreezableWaterBridge>();
        SerializedObject so = new SerializedObject(fb);
        so.FindProperty("bridgeCollider").objectReferenceValue = bc;
        so.FindProperty("icePhysicMaterial").objectReferenceValue = icePhys;
        so.FindProperty("transitionDuration").floatValue = 0.6f;
        so.ApplyModifiedPropertiesWithoutUndo();

        IceSurface ice = g.AddComponent<IceSurface>();
        ice.slipperiness = 0.6f; // slippery but controllable on the thin-ice section
        LakeIceTile t = g.AddComponent<LakeIceTile>();
        t.startState = state;
        t.thawAfterSeconds = thaw;
        return t;
    }

    static Brazier MakeBrazier(Transform parent, string name, Vector3 pos, bool lit, bool heat)
    {
        // Unscaled root holds the logic + flame; the scaled cylinder child is the hittable bowl
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent);
        root.transform.position = pos;
        root.layer = interLayer;

        GameObject bowl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        bowl.name = "Bowl";
        bowl.transform.SetParent(root.transform, false);
        bowl.transform.localPosition = new Vector3(0f, 0.5f, 0f);
        bowl.transform.localScale = new Vector3(0.9f, 0.5f, 0.9f);
        bowl.layer = interLayer;
        bowl.GetComponent<Renderer>().sharedMaterial = stoneMat;

        GameObject flame;
        if (firePrefab != null)
        {
            flame = (GameObject)PrefabUtility.InstantiatePrefab(firePrefab, root.transform);
            flame.transform.localPosition = new Vector3(0f, 1.05f, 0f);
        }
        else
        {
            flame = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(flame.GetComponent<Collider>());
            flame.GetComponent<Renderer>().sharedMaterial = emberMat;
            flame.transform.SetParent(root.transform, false);
            flame.transform.localPosition = new Vector3(0f, 1.3f, 0f);
            flame.transform.localScale = new Vector3(0.6f, 1.2f, 0.6f);
        }
        flame.name = "Flame";

        GameObject lightGo = new GameObject("FlameLight");
        lightGo.transform.SetParent(root.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 1.8f, 0f);
        Light l = lightGo.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.55f, 0.2f);
        l.range = 7f;
        l.intensity = 3f;

        Brazier br = root.AddComponent<Brazier>();
        br.startLit = lit;
        br.radiatesHeat = heat;
        br.flameVisual = flame;
        br.flameLight = l;
        flame.SetActive(lit);
        l.enabled = lit;
        return br;
    }

    static PigmanFSMController PigmanEnemy(Transform parent, string name, Vector3 pos, Vector3[] patrolPoints, float sightRange, float loseRange)
    {
        if (pigmanFsmPrefab == null)
        {
            PigmanFSMTestPrefabBuilder.CreateTestPrefab();
            pigmanFsmPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PigmanFsmPrefabPath);
        }

        GameObject e = pigmanFsmPrefab != null
            ? (GameObject)PrefabUtility.InstantiatePrefab(pigmanFsmPrefab, parent)
            : new GameObject(name);
        e.name = name;
        e.transform.position = pos;
        e.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // face the player coming from -Z
        e.layer = enemyLayer;

        HealthComponent hp = e.GetComponent<HealthComponent>();
        if (hp == null) hp = e.AddComponent<HealthComponent>();
        hp.mustSpecifyElementToDamage = true; // <- weak to ICE only
        hp.specifiedElementToDamage = GameplayTags.Element.frost;
        SerializedObject hso = new SerializedObject(hp);
        hso.FindProperty("maxHealth").floatValue = 60f;
        hso.FindProperty("currentHealth").floatValue = 60f;
        hso.ApplyModifiedPropertiesWithoutUndo();

        LocomotionController lc = e.GetComponent<LocomotionController>();
        if (lc != null)
            lc.groundLayer = (1 << groundLayer) | (1 << interLayer) | 1;

        PigmanFSMController fsm = e.GetComponent<PigmanFSMController>();
        if (fsm == null) fsm = e.AddComponent<PigmanFSMController>();

        Transform wpRoot = e.transform.Find("PatrolWayPoints");
        if (wpRoot == null)
        {
            GameObject wpGo = new GameObject("PatrolWayPoints");
            wpGo.transform.SetParent(e.transform, false);
            wpRoot = wpGo.transform;
        }
        for (int i = wpRoot.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(wpRoot.GetChild(i).gameObject);

        List<Transform> wps = new List<Transform>();
        if (patrolPoints != null)
        {
            for (int i = 0; i < patrolPoints.Length; i++)
            {
                GameObject wp = new GameObject("WP_" + i);
                wp.transform.SetParent(wpRoot, false);
                wp.transform.position = patrolPoints[i];
                wps.Add(wp.transform);
            }
        }

        SerializedObject fso = new SerializedObject(fsm);
        fso.FindProperty("sightRange").floatValue = sightRange;
        fso.FindProperty("sightAngle").floatValue = 180f;
        fso.FindProperty("loseRange").floatValue = loseRange;
        InputBroker ib = Object.FindFirstObjectByType<InputBroker>();
        if (ib != null)
            fso.FindProperty("player").objectReferenceValue = ib.transform;

        SerializedProperty wpProp = fso.FindProperty("waypoints");
        wpProp.arraySize = wps.Count;
        for (int i = 0; i < wps.Count; i++)
            wpProp.GetArrayElementAtIndex(i).objectReferenceValue = wps[i];

        fso.ApplyModifiedPropertiesWithoutUndo();
        return fsm;
    }

    static Level2EnemyAI Enemy(Transform parent, string name, Vector3 pos, float detect, float leash)
    {
        GameObject e = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        e.name = name;
        e.transform.SetParent(parent);
        e.transform.position = pos;
        e.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // face the player coming from -Z
        e.layer = enemyLayer;
        e.GetComponent<Renderer>().sharedMaterial = enemyMat;

        Rigidbody rb = e.AddComponent<Rigidbody>();
        rb.mass = 2f;
        rb.constraints = RigidbodyConstraints.FreezeRotation;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        e.AddComponent<TagSystem>();
        HealthComponent hp = e.AddComponent<HealthComponent>();
        hp.mustSpecifyElementToDamage = true;                      // <- weak to ICE only
        hp.specifiedElementToDamage = GameplayTags.Element.frost;
        SerializedObject hso = new SerializedObject(hp);
        hso.FindProperty("maxHealth").floatValue = 60f;
        hso.FindProperty("currentHealth").floatValue = 60f;       // HealthComponent does not fill itself on Awake
        hso.ApplyModifiedPropertiesWithoutUndo();

        GameObject gc = new GameObject("GroundCheck");
        gc.transform.SetParent(e.transform);
        gc.transform.localPosition = new Vector3(0f, -1f, 0f);

        LocomotionController lc = e.AddComponent<LocomotionController>();
        lc.groundCheck = gc;
        lc.data = enemyLoco;
        lc.groundLayer = (1 << groundLayer) | (1 << interLayer);

        e.AddComponent<StatusEffectListener>();

        // Ice shell shown while frozen
        GameObject shell = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        shell.name = "FrozenShell";
        Object.DestroyImmediate(shell.GetComponent<Collider>());
        shell.transform.SetParent(e.transform);
        shell.transform.localPosition = Vector3.zero;
        shell.transform.localScale = new Vector3(1.6f, 1.25f, 1.6f);
        shell.GetComponent<Renderer>().sharedMaterial = iceBlockMat;
        shell.SetActive(false);

        VFXListener vfx = e.AddComponent<VFXListener>();
        SerializedObject vso = new SerializedObject(vfx);
        vso.FindProperty("frozenIceVFX").objectReferenceValue = shell;
        vso.ApplyModifiedPropertiesWithoutUndo();

        Level2EnemyAI ai = e.AddComponent<Level2EnemyAI>();
        ai.detectRadius = detect;
        ai.leashRadius = leash;
        ai.groundMask = (1 << groundLayer) | (1 << interLayer);

        // Use the team's Pigman model if it is in the project
        if (pigmanModel != null)
        {
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(pigmanModel);
            model.name = "PigmanModel";
            model.transform.SetParent(e.transform, false);
            model.transform.localPosition = new Vector3(0f, -1f, 0f);
            model.transform.localRotation = Quaternion.identity;
            FitHeight(model, 2f, e.transform);
            Animator anim = model.GetComponentInChildren<Animator>();
            if (anim == null) anim = model.AddComponent<Animator>();
            if (pigmanController != null) anim.runtimeAnimatorController = pigmanController;
            anim.applyRootMotion = false;
            ai.animator = anim;
            e.GetComponent<MeshRenderer>().enabled = false;
        }
        return ai;
    }

    static void FitHeight(GameObject model, float targetHeight, Transform owner)
    {
        Renderer[] rs = model.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return;
        Bounds b = rs[0].bounds;
        foreach (Renderer r in rs) b.Encapsulate(r.bounds);
        if (b.size.y < 0.01f) return;
        model.transform.localScale *= targetHeight / b.size.y;
        // drop the feet onto the capsule bottom
        b = rs[0].bounds;
        foreach (Renderer r in rs) b.Encapsulate(r.bounds);
        float bottom = owner.position.y - 1f;
        model.transform.position += Vector3.up * (bottom - b.min.y);
    }

    static void CheckpointAt(Transform parent, string name, float z, float width)
    {
        GameObject c = Box(parent, name, new Vector3(0f, 1.5f, z), new Vector3(width, 3f, 1.5f), null, 0);
        c.GetComponent<Renderer>().enabled = false;
        c.GetComponent<Collider>().isTrigger = true;
        c.AddComponent<Checkpoint>();
    }

    static void Hint(Transform parent, string name, Vector3 pos, Vector3 size, string msg)
    {
        GameObject h = Box(parent, name, pos, size, null, 0);
        h.GetComponent<Renderer>().enabled = false;
        h.GetComponent<Collider>().isTrigger = true;
        HintZone hz = h.AddComponent<HintZone>();
        hz.message = msg;
        hz.duration = 5f;
    }

    static void Label(Transform parent, string text, Vector3 pos)
    {
        GameObject go = new GameObject("Label_" + text, typeof(RectTransform));
        go.transform.SetParent(parent);
        TextMeshPro tmp = go.AddComponent<TextMeshPro>();
        go.transform.position = pos;
        go.transform.rotation = Quaternion.identity; // readable when looking toward +Z
        tmp.text = text;
        tmp.fontSize = 6f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.85f, 0.95f, 1f);
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(12f, 2f);
    }

    static void BuildHUD(Transform root)
    {
        GameObject canvasGo = new GameObject("Level2_HUD");
        canvasGo.transform.SetParent(root);
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Level2HUD hud = canvasGo.AddComponent<Level2HUD>();

        // Element label (bottom-left)
        TextMeshProUGUI el = UIText(canvasGo.transform, "ElementLabel", new Vector2(0f, 0f), new Vector2(0f, 0f),
            new Vector2(150f, 40f), new Vector2(900f, 60f), 34f, TextAlignmentOptions.Left);
        el.text = "Element: NONE";
        hud.elementLabel = el;

        // Element icon (bottom-left, left of the label)
        GameObject iconGo = new GameObject("ElementIcon", typeof(RectTransform));
        iconGo.transform.SetParent(canvasGo.transform, false);
        RectTransform irt = iconGo.GetComponent<RectTransform>();
        irt.anchorMin = irt.anchorMax = irt.pivot = Vector2.zero;
        irt.anchoredPosition = new Vector2(40f, 30f);
        irt.sizeDelta = new Vector2(90f, 90f);
        Image icon = iconGo.AddComponent<Image>();
        icon.preserveAspect = true;
        hud.elementIcon = icon;
        hud.noneIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Elements/element_none.png");
        hud.fireIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Elements/element_fire.png");
        hud.frostIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Elements/element_frost.png");
        hud.thunderIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Elements/element_thunder.png");

        // Toast (top-center)
        TextMeshProUGUI toast = UIText(canvasGo.transform, "Toast", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -140f), new Vector2(1500f, 220f), 38f, TextAlignmentOptions.Center);
        toast.text = "";
        toast.outlineWidth = 0.2f;
        hud.toastLabel = toast;
    }

    static TextMeshProUGUI UIText(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, float fontSize, TextAlignmentOptions align)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.fontSize = fontSize;
        t.alignment = align;
        t.color = Color.white;
        t.raycastTarget = false;
        return t;
    }

    // ------------------------------------------------------------------ HELPERS
    static Transform Group(GameObject parent, string name)
    {
        GameObject g = new GameObject(name);
        g.transform.SetParent(parent.transform);
        return g.transform;
    }

    static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, int layer)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = name;
        g.transform.SetParent(parent);
        g.transform.position = pos;
        g.transform.localScale = scale;
        g.layer = layer;
        if (mat != null) g.GetComponent<Renderer>().sharedMaterial = mat;
        return g;
    }

    static T Ensure<T>(GameObject go, List<string> report) where T : Component
    {
        T c = go.GetComponent<T>();
        if (c == null)
        {
            c = Undo.AddComponent<T>(go);
            report.Add("Added " + typeof(T).Name);
        }
        return c;
    }

    static bool TagExists(string tag)
    {
        foreach (string t in InternalEditorUtility.tags) if (t == tag) return true;
        return false;
    }

    static void LoadAssets()
    {
        EnsureFolder("Assets/Material", "Level2");
        EnsureFolder("Assets/Scripts/Level2", "Data");

        snowMat = LitMat("M_L2_Snow", new Color(0.86f, 0.91f, 0.96f));
        rockMat = LitMat("M_L2_Rock", new Color(0.38f, 0.41f, 0.46f));
        stoneMat = LitMat("M_L2_Stone", new Color(0.26f, 0.27f, 0.32f));
        enemyMat = LitMat("M_L2_Pigman", new Color(0.85f, 0.55f, 0.6f));
        orbMat = LitMat("M_L2_IceOrb", new Color(0.55f, 0.9f, 1f), new Color(0.3f, 0.8f, 1.5f));
        emberMat = LitMat("M_L2_Ember", new Color(1f, 0.45f, 0.1f), new Color(2f, 0.7f, 0.1f));

        waterIceMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Material/Puzzle/M_WaterIceTransition.mat");
        if (waterIceMat == null) { waterIceMat = LitMat("M_L2_WaterFallback", new Color(0.2f, 0.5f, 0.8f)); Debug.LogWarning("[Level2] M_WaterIceTransition not found, using fallback."); }

        string deepPath = MatFolder + "/M_L2_DeepWater.mat";
        deepWaterMat = AssetDatabase.LoadAssetAtPath<Material>(deepPath);
        if (deepWaterMat == null)
        {
            deepWaterMat = new Material(waterIceMat);
            if (deepWaterMat.HasProperty("_FreezeProgress")) deepWaterMat.SetFloat("_FreezeProgress", 0f);
            AssetDatabase.CreateAsset(deepWaterMat, deepPath);
        }

        iceBlockMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Material/VFX/M_IceEncasement.mat");
        if (iceBlockMat == null) iceBlockMat = LitMat("M_L2_IceBlock", new Color(0.6f, 0.85f, 1f));

        icePhys = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>("Assets/Physics/Ice.physicMaterial");
        firePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/VFXPACK_FIRE_WALLCOEUR/Prefab/VFX_Fire.prefab");
        pigmanModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Packs/Pigman/Models/PigmanAnimated.fbx");
        pigmanController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Packs/Pigman/test_scene/controller.controller");
        pigmanFsmPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PigmanFsmPrefabPath);
        if (pigmanFsmPrefab == null)
        {
            PigmanFSMTestPrefabBuilder.CreateTestPrefab();
            pigmanFsmPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PigmanFsmPrefabPath);
        }

        string locoPath = DataFolder + "/L2_EnemyLocomotion.asset";
        enemyLoco = AssetDatabase.LoadAssetAtPath<LocomotionData>(locoPath);
        if (enemyLoco == null)
        {
            LocomotionData playerLoco = AssetDatabase.LoadAssetAtPath<LocomotionData>("Assets/Scripts/Object Data/Locomotion data/Player.asset");
            if (playerLoco != null)
            {
                enemyLoco = Object.Instantiate(playerLoco);
                enemyLoco.maxSpeed = playerLoco.maxSpeed * 0.55f;
            }
            else
            {
                enemyLoco = ScriptableObject.CreateInstance<LocomotionData>();
                enemyLoco.maxSpeed = 3.5f; enemyLoco.acceleration = 10f; enemyLoco.deceleration = 10f;
                enemyLoco.lastGroundBufferTime = 0.1f; enemyLoco.lastJumpBufferTime = 0.2f;
            }
            AssetDatabase.CreateAsset(enemyLoco, locoPath);
        }
        AssetDatabase.SaveAssets();
    }

    static Material LitMat(string name, Color color, Color? emission = null)
    {
        string path = MatFolder + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        Shader s = Shader.Find("Universal Render Pipeline/Lit");
        if (s == null) s = Shader.Find("Standard");
        m = new Material(s);
        m.SetColor("_BaseColor", color);
        m.color = color;
        if (emission.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission.Value);
        }
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static void EnsureFolder(string parent, string child)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + child)) AssetDatabase.CreateFolder(parent, child);
    }

    static void SaveNavMeshAsset(NavMeshSurface navSurface)
    {
        if (navSurface == null || navSurface.navMeshData == null) return;
        string scenePath = navSurface.gameObject.scene.path;
        if (string.IsNullOrEmpty(scenePath)) return;

        string sceneDir = System.IO.Path.GetDirectoryName(scenePath).Replace("\\", "/");
        string sceneName = System.IO.Path.GetFileNameWithoutExtension(scenePath);
        EnsureFolder(sceneDir, sceneName);

        string assetPath = sceneDir + "/" + sceneName + "/NavMesh-" + navSurface.gameObject.name + ".asset";
        if (AssetDatabase.LoadAssetAtPath<NavMeshData>(assetPath) != null)
            AssetDatabase.DeleteAsset(assetPath);

        AssetDatabase.CreateAsset(navSurface.navMeshData, assetPath);
        AssetDatabase.SaveAssets();
        EditorUtility.SetDirty(navSurface);
    }
}
