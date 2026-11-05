using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// A solid block/wall of ice. FIRE melts it into a flat puddle (walk-through).
/// If canRefreeze is on, hitting the puddle with FROST grows the block back.
/// Braziers (heat) also melt it. Assumes a unit cube mesh with an unscaled parent (e.g. a primitive Cube).
/// Must be on the "Interactables" layer so melee attacks reach it.
/// </summary>
public class MeltableIceBlock : Puzzle, IPuzzleCondition
{
    public float meltDuration = 1.2f;
    [Tooltip("Frost on the puddle regrows the block")]
    public bool canRefreeze = true;
    [Tooltip("Heat from a lit Brazier melts this block")]
    public bool meltsFromHeat = true;
    [Tooltip("Puzzle condition is solved when melted (true) or when solid (false)")]
    public bool solvedWhenMelted = true;

    public UnityEvent onMelted;
    public UnityEvent onRefrozen;

    public bool IsMelted { get; private set; }
    public bool IsSolved { get { return solvedWhenMelted ? IsMelted : !IsMelted; } }

    Vector3 solidScale;
    Vector3 solidPos;
    Collider col;
    Coroutine routine;

    void Awake()
    {
        col = GetComponent<Collider>();
        solidScale = transform.localScale;
        solidPos = transform.localPosition;
    }

    public override void OnDamaged(DamageData damage)
    {
        if (damage.element == GameplayTags.Element.fire) Melt();
        else if (damage.element == GameplayTags.Element.frost && canRefreeze) Refreeze();
    }

    public void Melt()
    {
        if (IsMelted) return;
        IsMelted = true;
        StartAnim(PuddleScale(), true);
        onMelted.Invoke();
    }

    public void Refreeze()
    {
        if (!IsMelted) return;
        IsMelted = false;
        if (col != null) col.isTrigger = false;
        StartAnim(solidScale, false);
        onRefrozen.Invoke();
    }

    Vector3 PuddleScale()
    {
        return new Vector3(solidScale.x * 1.15f, Mathf.Max(0.04f, solidScale.y * 0.03f), solidScale.z * 1.15f);
    }

    void StartAnim(Vector3 target, bool melting)
    {
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Animate(target, melting));
    }

    IEnumerator Animate(Vector3 targetScale, bool melting)
    {
        float bottom = solidPos.y - solidScale.y * 0.5f; // keep the bottom resting on the ground
        Vector3 startScale = transform.localScale;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, meltDuration);
            Vector3 s = Vector3.Lerp(startScale, targetScale, Mathf.SmoothStep(0f, 1f, t));
            transform.localScale = s;
            transform.localPosition = new Vector3(solidPos.x, bottom + s.y * 0.5f, solidPos.z);
            // let the player through once it's mostly melted (still hittable as a trigger for refreezing)
            if (melting && t > 0.6f && col != null) col.isTrigger = true;
            yield return null;
        }
        routine = null;
    }
}
