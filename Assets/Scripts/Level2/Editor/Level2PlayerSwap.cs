using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Tools > Level 2 > Swap To Player-updated
/// Replaces the old capsule Player with the team's Player-updated prefab (same as Level 1 / Level 3)
/// and re-applies the Level 2 setup: spawn point, camera links, fire-only start, respawn, HUD links.
/// The old player is switched off (not deleted) so it can be restored with Undo or by re-enabling it.
/// </summary>
public static class Level2PlayerSwap
{
    const string PrefabPath = "Assets/prefabs/Player-updated.prefab";

    [MenuItem("Tools/Level 2/Swap To Player-updated")]
    public static void Swap()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null)
        {
            EditorUtility.DisplayDialog("Level 2", "Couldn't find " + PrefabPath, "OK");
            return;
        }

        // Find players already in the scene
        GameObject oldPlayer = null;
        foreach (InputBroker ib in Object.FindObjectsByType<InputBroker>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            GameObject src = PrefabUtility.GetCorrespondingObjectFromSource(ib.gameObject);
            if (src == prefab || ib.gameObject.name.StartsWith("Player-updated"))
            {
                EditorUtility.DisplayDialog("Level 2", "This scene already has Player-updated (" + ib.name + ").", "OK");
                Selection.activeGameObject = ib.gameObject;
                return;
            }
            oldPlayer = ib.gameObject;
        }

        List<string> report = new List<string>();

        // Where to spawn
        Transform spawn = null;
        GameObject levelRoot = GameObject.Find("Level2_FrozenLake");
        if (levelRoot != null) spawn = levelRoot.transform.Find("PlayerSpawn");
        Vector3 pos = spawn != null ? new Vector3(spawn.position.x, 0f, spawn.position.z) : new Vector3(0f, 0f, 3f);

        // Camera: reuse the one the old player used, otherwise the scene's main camera
        Camera cam = null;
        if (oldPlayer != null)
        {
            CameraController oldCc = oldPlayer.GetComponent<CameraController>();
            if (oldCc != null) cam = oldCc.mainCamera;
        }
        if (cam == null) cam = Camera.main;
        if (cam == null) cam = Object.FindFirstObjectByType<Camera>();

        // Create the new player
        GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(prefab, EditorSceneManager.GetActiveScene());
        Undo.RegisterCreatedObjectUndo(player, "Swap to Player-updated");
        player.transform.position = pos;
        player.transform.rotation = Quaternion.identity;
        report.Add("Added Player-updated at " + pos);

        CameraController cc = player.GetComponent<CameraController>();
        if (cc != null) { cc.mainCamera = cam; EditorUtility.SetDirty(cc); }
        AimTargetIK aim = player.GetComponent<AimTargetIK>();
        if (aim != null) { aim.cam = cam; EditorUtility.SetDirty(aim); }
        report.Add(cam != null ? "Camera links -> " + cam.name : "WARNING: no camera found, drag your Main Camera into Camera Controller + Aim Target IK");

        // Level 2: start with fire only, frost comes from the Ice Shrine
        ElementSystem es = player.GetComponent<ElementSystem>();
        if (es != null)
        {
            es.startingElements = new List<string> { GameplayTags.Element.none, GameplayTags.Element.fire };
            es.currentSelectedElement = GameplayTags.Element.fire;
            EditorUtility.SetDirty(es);
            report.Add("Elements: starts with NONE + FIRE (frost removed - collected at the Ice Shrine)");
        }

        // Ground layers must include Interactables so frozen ice counts as ground
        LocomotionController lc = player.GetComponent<LocomotionController>();
        if (lc != null)
        {
            lc.groundLayer |= (1 << LayerMask.NameToLayer("Ground")) | (1 << LayerMask.NameToLayer("Interactables"));
            EditorUtility.SetDirty(lc);
        }

        // Respawn / checkpoints / water
        PlayerRespawn pr = player.GetComponent<PlayerRespawn>();
        if (pr == null) pr = Undo.AddComponent<PlayerRespawn>(player);
        pr.startPoint = spawn;
        EditorUtility.SetDirty(pr);
        report.Add("Added Player Respawn (start point: " + (spawn != null ? spawn.name : "none") + ")");

        // HUD links
        TagSystem tags = player.GetComponent<TagSystem>();
        HealthComponent hp = player.GetComponent<HealthComponent>();
        foreach (PlayerHUDController hud in Object.FindObjectsByType<PlayerHUDController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Undo.RecordObject(hud, "HUD links");
            hud.playerTags = tags;
            hud.playerHealthComponent = hp;
            EditorUtility.SetDirty(hud);
            report.Add("Hearts HUD (" + hud.name + ") now follows the new player");
        }
        foreach (Level2HUD l2 in Object.FindObjectsByType<Level2HUD>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Undo.RecordObject(l2, "HUD links");
            l2.playerElements = es;
            EditorUtility.SetDirty(l2);
            report.Add("Level2 HUD element label now follows the new player");
        }

        // Switch the old player off (kept so nothing is lost)
        if (oldPlayer != null)
        {
            Undo.RecordObject(oldPlayer, "Disable old player");
            oldPlayer.SetActive(false);
            Undo.RecordObject(oldPlayer, "Rename old player");
            oldPlayer.name = "Player_OLD (delete after testing)";
            report.Add("Old player switched off and renamed 'Player_OLD (delete after testing)'");
        }

        EditorSceneManager.MarkSceneDirty(player.scene);
        Selection.activeGameObject = player;
        string msg = string.Join("\n- ", report.ToArray());
        Debug.Log("[Level2] Player swap:\n- " + msg);
        EditorUtility.DisplayDialog("Level 2", "Swapped to Player-updated:\n\n- " + msg, "OK");
    }
}
