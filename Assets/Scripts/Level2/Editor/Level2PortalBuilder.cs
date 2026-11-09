using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Tools > Level 2 > Add Portal To Level 3      - archway + portal that opens with the gate and loads Level3
/// Tools > Level 2 > Make Portal Glow           - emissive portal materials + Bloom so it glows
/// Tools > Level 2 > Make Portal Path One-Way   - walled corridor gate->portal, gate seals behind the player
/// </summary>
public static class Level2PortalBuilder
{
    const string MatFolder = "Assets/Material/Level2";
    static readonly Vector3 PortalPos = new Vector3(0f, 0f, 95f);
    static readonly Color PortalColor = new Color(0.45f, 0.2f, 1f);
    static readonly Color CoreColor = new Color(0.8f, 0.7f, 1f);
    const float PortalGlow = 4f;   // HDR emission strength (above 1 = glows with Bloom)
    const float CoreGlow = 6f;

    [MenuItem("Tools/Level 2/Add Portal To Level 3")]
    public static void AddPortal()
    {
        if (GameObject.Find("Portal_ToLevel3") != null)
        {
            EditorUtility.DisplayDialog("Level 2", "The scene already has Portal_ToLevel3. Delete it first if you want to rebuild it.", "OK");
            return;
        }

        PuzzleGate gate = Object.FindFirstObjectByType<PuzzleGate>(FindObjectsInactive.Include);
        if (gate == null)
            Debug.LogWarning("[Level2] No PuzzleGate found - the portal will be open from the start. Drag your Gate into 'Activate When' later.");

        // The portal replaces the old invisible exit box
        foreach (LevelExit oldExit in Object.FindObjectsByType<LevelExit>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            Undo.RecordObject(oldExit.gameObject, "Disable old LevelExit");
            oldExit.gameObject.SetActive(false);
            Debug.Log("[Level2] Disabled the old exit box '" + oldExit.name + "' (the portal is the exit now).");
        }

        if (!AssetDatabase.IsValidFolder(MatFolder)) AssetDatabase.CreateFolder("Assets/Material", "Level2");
        Material stone = LoadOrMake("M_L2_Rock", "Universal Render Pipeline/Lit", new Color(0.38f, 0.41f, 0.46f));
        Material portalMat = LoadOrMake("M_L2_Portal", "Universal Render Pipeline/Lit", PortalColor);
        Material coreMat = LoadOrMake("M_L2_PortalCore", "Universal Render Pipeline/Lit", CoreColor);
        MakeEmissive(portalMat, PortalColor, PortalColor * PortalGlow);
        MakeEmissive(coreMat, CoreColor, CoreColor * CoreGlow);

        Transform parent = null;
        GameObject levelRoot = GameObject.Find("Level2_FrozenLake");
        if (levelRoot != null)
        {
            Transform triggers = levelRoot.transform.Find("Triggers");
            parent = triggers != null ? triggers : levelRoot.transform;
        }

        // ---- Root: trigger + exit logic ----
        GameObject root = new GameObject("Portal_ToLevel3");
        Undo.RegisterCreatedObjectUndo(root, "Add Portal");
        root.transform.SetParent(parent);
        root.transform.position = PortalPos;

        BoxCollider trigger = root.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, 1.9f, 0f);
        trigger.size = new Vector3(2.4f, 3.4f, 1f);

        LevelExit exit = root.AddComponent<LevelExit>();
        exit.sceneName = "Level3";
        exit.requiredCondition = null; // set to the portal below
        exit.exitMessage = "Entering the portal...";
        exit.delay = 1f;

        Level2Portal portal = root.AddComponent<Level2Portal>();
        portal.activateWhen = gate;
        exit.requiredCondition = portal; // portal stays usable after the gate seals behind the player

        // ---- Stone archway (always visible) ----
        Box(root.transform, "Pillar_L", new Vector3(-1.6f, 2f, 0f), new Vector3(0.5f, 4f, 0.7f), stone, true);
        Box(root.transform, "Pillar_R", new Vector3(1.6f, 2f, 0f), new Vector3(0.5f, 4f, 0.7f), stone, true);
        Box(root.transform, "Lintel", new Vector3(0f, 4.25f, 0f), new Vector3(3.9f, 0.5f, 0.8f), stone, true);

        // ---- Portal surface (only while open) ----
        GameObject visual = new GameObject("PortalVisual");
        visual.transform.SetParent(root.transform, false);
        visual.transform.localPosition = new Vector3(0f, 1.9f, 0f);
        portal.visualRoot = visual;

        Disc(visual.transform, "Surface", new Vector3(2.6f, 0.04f, 3.6f), 0f, portalMat);
        Disc(visual.transform, "Core", new Vector3(1.6f, 0.05f, 2.4f), -0.03f, coreMat);

        GameObject swirl = new GameObject("Swirl");
        swirl.transform.SetParent(visual.transform, false);
        swirl.transform.localPosition = new Vector3(0f, 0f, -0.1f);
        portal.swirl = swirl.transform;
        for (int i = 0; i < 4; i++)
        {
            GameObject arm = GameObject.CreatePrimitive(PrimitiveType.Cube);
            arm.name = "SwirlArm_" + i;
            Object.DestroyImmediate(arm.GetComponent<Collider>());
            arm.transform.SetParent(swirl.transform, false);
            arm.transform.localRotation = Quaternion.Euler(0f, 0f, i * 45f);
            arm.transform.localScale = new Vector3(2.2f, 0.07f, 0.02f);
            arm.GetComponent<Renderer>().sharedMaterial = coreMat;
        }

        GameObject lightGo = new GameObject("PortalLight");
        lightGo.transform.SetParent(visual.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 0f, -0.8f);
        Light l = lightGo.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(0.6f, 0.4f, 1f);
        l.range = 7f;
        l.intensity = 3f;

        AddSparkles(visual.transform);

        visual.SetActive(false); // the script also hides it at runtime until the gate opens

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = root;
        Debug.Log("[Level2] Portal_ToLevel3 added at " + PortalPos + ". It opens when the gate opens and loads Level3.");
    }

    // ------------------------------------------------------------------ GLOW
    [MenuItem("Tools/Level 2/Make Portal Glow")]
    public static void MakePortalGlow()
    {
        Material portalMat = LoadOrMake("M_L2_Portal", "Universal Render Pipeline/Lit", PortalColor);
        Material coreMat = LoadOrMake("M_L2_PortalCore", "Universal Render Pipeline/Lit", CoreColor);
        MakeEmissive(portalMat, PortalColor, PortalColor * PortalGlow);
        MakeEmissive(coreMat, CoreColor, CoreColor * CoreGlow);

        // Bloom makes bright (emissive) things glow on screen
        string profilePath = MatFolder + "/L2_PostFX.asset";
        VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, profilePath);
        }
        Bloom bloom;
        if (!profile.TryGet(out bloom))
        {
            bloom = profile.Add<Bloom>(true);
            AssetDatabase.AddObjectToAsset(bloom, profile);
        }
        bloom.threshold.overrideState = true;
        bloom.threshold.value = 1f;      // only things brighter than normal (the emissive portal, flames) glow
        bloom.intensity.overrideState = true;
        bloom.intensity.value = 1.5f;
        bloom.scatter.overrideState = true;
        bloom.scatter.value = 0.7f;
        EditorUtility.SetDirty(bloom);
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();

        Volume volume = Object.FindFirstObjectByType<Volume>(FindObjectsInactive.Include);
        if (volume == null)
        {
            GameObject v = new GameObject("Level2_PostFX");
            Undo.RegisterCreatedObjectUndo(v, "Add Bloom");
            volume = v.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }
        else if (volume.sharedProfile == null)
        {
            Undo.RecordObject(volume, "Bloom profile");
            volume.sharedProfile = profile;
        }
        else
        {
            Debug.Log("[Level2] Scene already has a Volume (" + volume.name + "). Add a Bloom override to its profile if it has none.");
        }

        // Post-processing must be switched on for the camera, or Bloom does nothing
        int camCount = 0;
        foreach (Camera cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            UniversalAdditionalCameraData data = cam.GetComponent<UniversalAdditionalCameraData>();
            if (data == null) continue;
            Undo.RecordObject(data, "Enable post-processing");
            data.renderPostProcessing = true;
            EditorUtility.SetDirty(data);
            camCount++;
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[Level2] Portal glow on: emissive portal materials, Bloom volume, post-processing enabled on " + camCount + " camera(s).");
    }

    static void MakeEmissive(Material m, Color baseColor, Color emission)
    {
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit != null && m.shader != lit) m.shader = lit;
        m.SetColor("_BaseColor", baseColor);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", emission);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(m);
    }

    // ------------------------------------------------------------------ ONE-WAY PATH
    [MenuItem("Tools/Level 2/Make Portal Path One-Way")]
    public static void MakeOneWay()
    {
        GameObject portalGo = GameObject.Find("Portal_ToLevel3");
        PuzzleGate gate = Object.FindFirstObjectByType<PuzzleGate>(FindObjectsInactive.Include);
        if (portalGo == null || gate == null)
        {
            EditorUtility.DisplayDialog("Level 2", "Needs both the Gate (PuzzleGate) and Portal_ToLevel3 in the scene. Add the portal first.", "OK");
            return;
        }
        if (GameObject.Find("OneWayCorridor") != null)
        {
            EditorUtility.DisplayDialog("Level 2", "OneWayCorridor already exists. Delete it first to rebuild.", "OK");
            return;
        }

        // The exit must check the portal, not the gate (the gate closes again behind the player)
        Level2Portal portal = portalGo.GetComponent<Level2Portal>();
        LevelExit exit = portalGo.GetComponent<LevelExit>();
        if (exit != null && portal != null)
        {
            Undo.RecordObject(exit, "Exit condition");
            exit.requiredCondition = portal;
            EditorUtility.SetDirty(exit);
        }

        Material stone = LoadOrMake("M_L2_Rock", "Universal Render Pipeline/Lit", new Color(0.38f, 0.41f, 0.46f));

        Vector3 g = gate.transform.position;
        Vector3 p = portalGo.transform.position;
        const float halfWidth = 2.75f;   // corridor is 5.5 m wide (gate opening is 4 m)
        const float wallHeight = 4f;     // higher than the player can jump
        float zStart = g.z + 0.5f;       // just behind the gate wall
        float zEnd = p.z + 1.75f;        // just behind the portal

        GameObject corridor = new GameObject("OneWayCorridor");
        Undo.RegisterCreatedObjectUndo(corridor, "One-way corridor");
        corridor.transform.SetParent(portalGo.transform.parent);

        float midZ = (zStart + zEnd) * 0.5f;
        float len = zEnd - zStart;
        Wall(corridor.transform, "CorridorWall_L", new Vector3(g.x - halfWidth - 0.25f, wallHeight * 0.5f, midZ), new Vector3(0.5f, wallHeight, len), stone);
        Wall(corridor.transform, "CorridorWall_R", new Vector3(g.x + halfWidth + 0.25f, wallHeight * 0.5f, midZ), new Vector3(0.5f, wallHeight, len), stone);
        Wall(corridor.transform, "CorridorWall_Back", new Vector3(g.x, wallHeight * 0.5f, zEnd + 0.25f), new Vector3(halfWidth * 2f + 1f, wallHeight, 0.5f), stone);

        GameObject trig = GameObject.CreatePrimitive(PrimitiveType.Cube);
        trig.name = "GateClosesBehind";
        trig.transform.SetParent(corridor.transform);
        trig.transform.position = new Vector3(g.x, 1.5f, g.z + 2.5f);
        trig.transform.localScale = new Vector3(halfWidth * 2f, 3f, 1.5f);
        trig.GetComponent<Renderer>().enabled = false;
        trig.GetComponent<Collider>().isTrigger = true;
        OneWayGateTrigger owt = trig.AddComponent<OneWayGateTrigger>();
        owt.gate = gate;

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = corridor;
        Debug.Log("[Level2] One-way corridor added: walls from the gate to the portal, gate seals once the player is through.");
    }

    static void Wall(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject w = GameObject.CreatePrimitive(PrimitiveType.Cube);
        w.name = name;
        w.transform.SetParent(parent);
        w.transform.position = pos;
        w.transform.localScale = scale;
        w.GetComponent<Renderer>().sharedMaterial = mat;
    }

    // A cylinder turned to face the player (flat side toward -Z): scale x = width, z = height, y = thickness
    static void Disc(Transform parent, string name, Vector3 scale, float zOffset, Material mat)
    {
        GameObject d = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        d.name = name;
        Object.DestroyImmediate(d.GetComponent<Collider>());
        d.transform.SetParent(parent, false);
        d.transform.localPosition = new Vector3(0f, 0f, zOffset);
        d.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        d.transform.localScale = scale;
        d.GetComponent<Renderer>().sharedMaterial = mat;
    }

    static void Box(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat, bool solid)
    {
        GameObject b = GameObject.CreatePrimitive(PrimitiveType.Cube);
        b.name = name;
        b.transform.SetParent(parent, false);
        b.transform.localPosition = localPos;
        b.transform.localScale = scale;
        b.GetComponent<Renderer>().sharedMaterial = mat;
        if (!solid) Object.DestroyImmediate(b.GetComponent<Collider>());
    }

    static void AddSparkles(Transform parent)
    {
        GameObject go = new GameObject("Sparkles");
        go.transform.SetParent(parent, false);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();

        ParticleSystem.MainModule main = ps.main;
        main.startLifetime = 1.6f;
        main.startSpeed = 0f;
        main.startSize = 0.12f;
        main.startColor = new Color(0.8f, 0.65f, 1f);
        main.maxParticles = 300;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;

        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = 60f;

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 1.2f;
        shape.scale = new Vector3(1f, 1.4f, 0.1f); // flat oval in the portal's plane

        ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.Local;
        vel.orbitalZ = new ParticleSystem.MinMaxCurve(2.5f); // swirl around the portal
        vel.radial = new ParticleSystem.MinMaxCurve(-0.3f);   // drift toward the centre

        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        Material pm = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/ParticlesUnlit.mat");
        if (pm != null) r.sharedMaterial = pm;
    }

    static Material LoadOrMake(string name, string shaderName, Color color)
    {
        string path = MatFolder + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        Shader s = Shader.Find(shaderName);
        if (s == null) s = Shader.Find("Universal Render Pipeline/Lit");
        m = new Material(s);
        m.SetColor("_BaseColor", color);
        m.color = color;
        AssetDatabase.CreateAsset(m, path);
        AssetDatabase.SaveAssets();
        return m;
    }
}
