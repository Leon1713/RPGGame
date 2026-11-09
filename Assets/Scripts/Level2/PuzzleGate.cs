using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Opens (slides) when every condition is solved. Drag in any component that implements
/// IPuzzleCondition: Brazier, LakeIceTile, MeltableIceBlock, EnemyGroup.
/// </summary>
public class PuzzleGate : MonoBehaviour, IPuzzleCondition
{
    public List<MonoBehaviour> conditions = new List<MonoBehaviour>();
    public bool stayOpenOnceOpened = true;
    public Vector3 openOffset = new Vector3(0f, -4.2f, 0f);
    public float moveDuration = 1.5f;
    [TextArea] public string openMessage = "The gate rumbles open!";

    public UnityEvent onOpened;
    public UnityEvent onClosed;

    public bool IsOpen { get; private set; }
    /// <summary>True once SealShut() was called: the gate stays closed for good.</summary>
    public bool IsSealed { get; private set; }
    public bool IsSolved { get { return IsOpen; } }

    Vector3 closedPos;
    Coroutine routine;

    void Awake() { closedPos = transform.localPosition; }

    void Update()
    {
        if (IsSealed) return;
        bool solved = AllSolved();
        if (solved && !IsOpen) SetOpen(true);
        else if (!solved && IsOpen && !stayOpenOnceOpened) SetOpen(false);
    }

    bool AllSolved()
    {
        int counted = 0;
        foreach (MonoBehaviour c in conditions)
        {
            IPuzzleCondition pc = c as IPuzzleCondition;
            if (pc == null) continue;
            counted++;
            if (!pc.IsSolved) return false;
        }
        return counted > 0;
    }

    void SetOpen(bool open)
    {
        IsOpen = open;
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Move(open ? closedPos + openOffset : closedPos, moveDuration));
        if (open)
        {
            if (!string.IsNullOrEmpty(openMessage)) Level2HUD.Show(openMessage);
            onOpened.Invoke();
        }
        else onClosed.Invoke();
    }

    /// <summary>Closes the gate permanently (used by OneWayGateTrigger once the player is through).</summary>
    public void SealShut(float duration = 0.5f)
    {
        if (IsSealed) return;
        IsSealed = true;
        IsOpen = false;
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Move(closedPos, duration));
        onClosed.Invoke();
    }

    IEnumerator Move(Vector3 target, float duration)
    {
        Vector3 start = transform.localPosition;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, duration);
            transform.localPosition = Vector3.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        routine = null;
    }

    void OnValidate()
    {
        foreach (MonoBehaviour c in conditions)
            if (c != null && !(c is IPuzzleCondition))
                Debug.LogWarning(name + ": " + c.GetType().Name + " is not a puzzle condition and will be ignored.", this);
    }
}
