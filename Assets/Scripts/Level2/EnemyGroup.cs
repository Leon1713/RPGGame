using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Solved when every enemy in the list is defeated. Leave the list empty to use all
/// Level2EnemyAI children of this object.
/// </summary>
public class EnemyGroup : MonoBehaviour, IPuzzleCondition
{
    public List<Level2EnemyAI> enemies = new List<Level2EnemyAI>();
    [TextArea] public string clearedMessage = "";
    public UnityEvent onCleared;

    bool cleared;
    public bool IsSolved { get { return cleared; } }

    void Awake()
    {
        if (enemies.Count == 0) enemies.AddRange(GetComponentsInChildren<Level2EnemyAI>(true));
    }

    void Update()
    {
        if (cleared) return;
        foreach (Level2EnemyAI e in enemies)
            if (e != null && !e.IsDead) return;
        cleared = true;
        if (!string.IsNullOrEmpty(clearedMessage)) Level2HUD.Show(clearedMessage);
        onCleared.Invoke();
    }
}
