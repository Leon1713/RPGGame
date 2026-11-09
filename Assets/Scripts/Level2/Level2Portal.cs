using System.Collections;
using UnityEngine;

/// <summary>
/// Portal to the next level. Hidden (surface, light, particles and trigger off) until
/// 'activateWhen' is solved (e.g. the Gate's PuzzleGate), then grows in, swirls and pulses.
/// Pair with LevelExit on the same object to load the next scene when the player steps in.
/// </summary>
[RequireComponent(typeof(Collider))]
public class Level2Portal : MonoBehaviour, IPuzzleCondition
{
    [Tooltip("Portal appears when this is solved (drag in the Gate). Empty = open from the start")]
    public MonoBehaviour activateWhen;

    [Header("Visuals")]
    [Tooltip("Everything that should only show while the portal is open (surface, swirl, light, particles)")]
    public GameObject visualRoot;
    [Tooltip("Spins in the portal's plane")]
    public Transform swirl;
    public float swirlSpeed = 120f;
    public float growDuration = 1.2f;
    public float pulseAmount = 0.04f;
    public float pulseSpeed = 3f;

    [TextArea] public string appearMessage = "A portal has opened beyond the gate!\nStep into it to continue.";

    bool active;
    bool growing;

    /// <summary>Solved once the portal has opened (LevelExit uses this, so it keeps working after the gate seals behind the player).</summary>
    public bool IsSolved { get { return active; } }
    Collider col;
    Vector3 visualScale = Vector3.one;

    void Awake()
    {
        col = GetComponent<Collider>();
        if (visualRoot != null) visualScale = visualRoot.transform.localScale;
        SetOpen(false);
    }

    void Update()
    {
        if (!active)
        {
            IPuzzleCondition c = activateWhen as IPuzzleCondition;
            if (c == null || c.IsSolved) StartCoroutine(Appear());
            return;
        }

        if (swirl != null) swirl.Rotate(Vector3.forward, swirlSpeed * Time.deltaTime, Space.Self);

        if (!growing && visualRoot != null)
            visualRoot.transform.localScale = visualScale * (1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount);
    }

    void SetOpen(bool open)
    {
        if (visualRoot != null) visualRoot.SetActive(open);
        if (col != null) col.enabled = open; // can't be entered until it's open
    }

    IEnumerator Appear()
    {
        active = true;
        growing = true;
        SetOpen(true);
        if (!string.IsNullOrEmpty(appearMessage)) Level2HUD.Show(appearMessage, 4f);

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, growDuration);
            if (visualRoot != null)
                visualRoot.transform.localScale = visualScale * Mathf.SmoothStep(0.01f, 1f, t);
            yield return null;
        }
        growing = false;
    }

    void OnValidate()
    {
        if (activateWhen != null && !(activateWhen is IPuzzleCondition))
            Debug.LogWarning(name + ": 'Activate When' must be a Gate / Brazier / EnemyGroup (puzzle condition).", this);
    }
}
