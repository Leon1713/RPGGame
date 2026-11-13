using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Level 1 flow manager:
///   Phase 1: Kill 2 pigmen → trap door reveals → teleport to cave
///   Phase 2: Burn the vines → vine gate opens → enter next room
///   Phase 3: Kill 2 pigmen AND light 3 braziers → final door opens → load next level
/// </summary>
public class Level1Manager : MonoBehaviour
{
    public enum Phase { Intro, Pigmen1, Vines, PigmenAndBraziers, Complete }
    public Phase currentPhase = Phase.Intro;

    [Header("Phase 1 — First Pigmen")]
    public TrapDoor trapDoor; // reveals after phase 1 pigmen die
    public PigmanFSMController[] pigmans01;
    [Header("Phase 2 — Vines")]
    public BurnableObstacleL1[] vines;     // drag all vines here
    public GameObject vineGateDoor;        // door that opens when all vines burn

    [Header("Phase 3 — Second Pigmen + Braziers")]
    public L1Brazier[] braziers;           // drag all 3 braziers here
    public GameObject finalDoor;           // door that opens when phase 3 is complete
    public PigmanFSMController[] pigmans03;

    [Header("Next Level")]
    public string nextLevelSceneName = "Zone2_Cave";   // or use a teleport point
    public Transform nextLevelSpawnPoint;               // alternative: teleport instead of scene load

    [Header("Optional VFX")]
    public GameObject doorOpenVfx;



    // State tracking
    int phase1Killed;
    int phase3Killed;
    int braziersLit;
    bool phase1Complete, phase2Complete, phase3Complete;

    private int aliveCountPhase1;


    void Start()
    {
        currentPhase = Phase.Pigmen1;
        Zone1HUD.SetObjective("Defeat the enemies ahead");
        Zone1HUD.ShowToast("Hold the flame. Walk the path.", 4f);
    }

    public bool isAllDead(PigmanFSMController[] pigmans)
    {
        foreach(PigmanFSMController pig in  pigmans)
        {
            if(!(pig.FSM.CurrentState is PigmanDeadState))
            {
                return false;
            }
        }
        return true;
    }


    private void Update()
    {
        if(currentPhase == Phase.Pigmen1)
        {
            if(pigmans01.Length - getAlive(pigmans01) == 1)
            {
                Zone1HUD.ShowToast("One down. The path continues.", 3f);
            }
            if(isAllDead(pigmans01) && !phase1Complete)
            {
                phase1Complete = true;
                Zone1HUD.SetObjective("Go through the trap door");
                Zone1HUD.ShowToast("The way down reveals itself...", 4f);
                RevealTrapDoor();
            }
        }
        else if (currentPhase == Phase.PigmenAndBraziers)
        {
            Zone1HUD.ShowToast($"Enemy down ({pigmans03.Length - getAlive(pigmans03)}/{pigmans03.Length})", 2f);
            CheckPhase3Complete();
        }
        else if(currentPhase == Phase.Vines)
        {
            int burnedCount = 0;
            foreach (var vine in vines)
            {
                if (vine != null && !vine.gameObject.activeSelf) burnedCount++;
            }

            if (burnedCount >= vines.Length && !phase2Complete)
            {
                phase2Complete = true;
                StartPhase3();
            }
        }
    }
    // =========================================
    // PHASE 1 — First pigmen
    // =========================================
    int getAlive(PigmanFSMController[] group)
    {
        int alive = group.Length;
        foreach(PigmanFSMController pig in group)
        {
            if(pig.FSM.CurrentState is PigmanDeadState)
            {
                --alive;
            }
        }
        return alive;
    }
    void RevealTrapDoor()
    {
        if (trapDoor != null)
        {
            trapDoor.gameObject.SetActive(true);
            var anim = trapDoor.GetComponent<Animator>();
            if (anim != null) anim.SetTrigger("Reveal");
        }
    }

    // Called by TrapDoor when player interacts with it
    public void OnTrapDoorEntered()
    {
        if (currentPhase == Phase.Pigmen1 && phase1Complete)
        {
            StartPhase2();
        }
    }

    void StartPhase2()
    {
        currentPhase = Phase.Vines;
        Zone1HUD.SetObjective("Burn the vines to proceed");
        Zone1HUD.ShowToast("The cave is damp. Fire might clear the path.", 4f);
    }

    // =========================================
    // PHASE 2 — Vines
    // =========================================

    public void OnVineBurned()
    {
        if (currentPhase != Phase.Vines) return;

        int burnedCount = 0;
        foreach (var vine in vines)
        {
            if (vine != null && !vine.gameObject.activeSelf) burnedCount++;
        }

        if (burnedCount >= vines.Length && !phase2Complete)
        {
            phase2Complete = true;
            StartPhase3();
        }
    }

    void StartPhase3()
    {
        currentPhase = Phase.PigmenAndBraziers;
        Zone1HUD.SetObjective("Defeat the enemies and light the braziers");
        Zone1HUD.ShowToast("The room ahead stirs with movement...", 4f);

        if (vineGateDoor != null)
        {
            vineGateDoor.SetActive(false);   // or play an animation
            SpawnVfx(vineGateDoor.transform.position);
        }
    }

    // =========================================
    // PHASE 3 — Pigmen + Braziers
    // =========================================

    public void OnBrazierLit()
    {
        if (currentPhase != Phase.PigmenAndBraziers) return;

        braziersLit++;
        Zone1HUD.ShowToast($"Brazier lit ({braziersLit}/{braziers.Length})", 2f);
        CheckPhase3Complete();
    }

    void CheckPhase3Complete()
    {
        if (phase3Complete) return;

        bool allPigmenDead = isAllDead(pigmans03);
        bool allBraziersLit = braziersLit >= braziers.Length;

        if (allPigmenDead && allBraziersLit)
        {
            phase3Complete = true;
            currentPhase = Phase.Complete;
            OpenFinalDoor();
        }
        else if (allPigmenDead && !allBraziersLit)
        {
            Zone1HUD.ShowToast("Enemies defeated. Light the braziers!", 3f);
        }
        else if (!allPigmenDead && allBraziersLit)
        {
            Zone1HUD.ShowToast("Braziers lit! Defeat the remaining enemies.", 3f);
        }
    }

    void OpenFinalDoor()
    {
        Zone1HUD.SetObjective("Proceed to the next level");
        Zone1HUD.ShowToast("The seal breaks. The cold awaits...", 5f);

        if (finalDoor != null)
        {
            finalDoor.SetActive(false);   // or play an animation
            SpawnVfx(finalDoor.transform.position);
        }

        // Optional: load next scene after a delay
        Invoke(nameof(LoadNextLevel), 3f);
    }

    void LoadNextLevel()
    {
        if (!string.IsNullOrEmpty(nextLevelSceneName))
        {
            SceneManager.LoadScene(nextLevelSceneName);
        }
        else if (nextLevelSpawnPoint != null)
        {
            // Alternative: teleport the player
            var player = GameObject.FindWithTag("Player");
            if (player != null)
            {
                var rb = player.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.position = nextLevelSpawnPoint.position;
                }
                player.transform.position = nextLevelSpawnPoint.position;
            }
        }
    }

    void SpawnVfx(Vector3 pos)
    {
        if (doorOpenVfx != null)
            Instantiate(doorOpenVfx, pos, Quaternion.identity);
    }
}