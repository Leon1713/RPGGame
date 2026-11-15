using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Solved when every enemy in the list is defeated. Leave the lists empty to use all
/// Level2EnemyAI / PigmanFSMController children of this object.
/// </summary>
public class EnemyGroup : MonoBehaviour, IPuzzleCondition
{
    public List<Level2EnemyAI> enemies = new List<Level2EnemyAI>();
    public List<PigmanFSMController> fsmEnemies = new List<PigmanFSMController>();
    [TextArea] public string clearedMessage = "";
    public UnityEvent onCleared;

    bool cleared;
    public bool IsSolved { get { return cleared; } }

    void Awake()
    {
        if (enemies.Count == 0) enemies.AddRange(GetComponentsInChildren<Level2EnemyAI>(true));
        if (fsmEnemies.Count == 0) fsmEnemies.AddRange(GetComponentsInChildren<PigmanFSMController>(true));
    }

    void Update()
    {
        if (cleared) return;
        if (enemies.Count == 0 && fsmEnemies.Count == 0) return;
        foreach (Level2EnemyAI e in enemies)
            if (e != null && !e.IsDead) return;
        foreach (PigmanFSMController p in fsmEnemies)
            if (p != null && !p.IsDead) return;
        cleared = true;
        if (!string.IsNullOrEmpty(clearedMessage)) Level2HUD.Show(clearedMessage);
        onCleared.Invoke();
    }
}
