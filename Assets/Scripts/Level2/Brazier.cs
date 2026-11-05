using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Fire + ice combination piece.
/// - FIRE attack lights it, FROST attack douses it.
/// - While lit it radiates heat that melts nearby LakeIceTiles / MeltableIceBlocks every few seconds.
/// - Can be used as a PuzzleGate condition (lit or unlit).
/// Put the collider on the "Interactables" layer.
/// </summary>
public class Brazier : Puzzle, IPuzzleCondition
{
    public enum SolvedWhen { Lit, Unlit }

    [Header("State")]
    public bool startLit = true;
    public SolvedWhen solvedWhen = SolvedWhen.Lit;
    public bool frostDouses = true;
    public bool fireLights = true;
    [Tooltip("Relights by itself after this many seconds of being doused. 0 = stays out")]
    public float relightAfterSeconds = 0f;

    [Header("Heat")]
    public bool radiatesHeat = true;
    public float heatRadius = 8f;
    [Tooltip("Seconds between heat pulses that melt nearby ice")]
    public float meltInterval = 3f;

    [Header("Visuals")]
    public GameObject flameVisual;
    public Light flameLight;

    [Header("Events")]
    public UnityEvent onLit;
    public UnityEvent onDoused;

    public bool IsLit { get; private set; }
    public bool IsSolved { get { return solvedWhen == SolvedWhen.Lit ? IsLit : !IsLit; } }

    float heatTimer;
    float relightTimer;

    void Start()
    {
        SetLit(startLit, true);
    }

    public override void OnDamaged(DamageData damage)
    {
        if (damage.element == GameplayTags.Element.fire && fireLights) Ignite();
        else if (damage.element == GameplayTags.Element.frost && frostDouses) Douse();
    }

    public void Ignite() { SetLit(true, false); }
    public void Douse() { SetLit(false, false); }

    void SetLit(bool lit, bool silent)
    {
        bool changed = lit != IsLit;
        IsLit = lit;
        if (flameVisual != null) flameVisual.SetActive(lit);
        if (flameLight != null) flameLight.enabled = lit;
        heatTimer = meltInterval;
        relightTimer = relightAfterSeconds;

        if (silent || !changed) return;
        if (lit)
        {
            onLit.Invoke();
            if (radiatesHeat) RadiateHeat(); // instant melt when lit
        }
        else onDoused.Invoke();
    }

    void Update()
    {
        if (IsLit)
        {
            if (!radiatesHeat) return;
            heatTimer -= Time.deltaTime;
            if (heatTimer <= 0f)
            {
                heatTimer = meltInterval;
                RadiateHeat();
            }
        }
        else if (relightAfterSeconds > 0f)
        {
            relightTimer -= Time.deltaTime;
            if (relightTimer <= 0f) Ignite();
        }
    }

    public void RadiateHeat()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, heatRadius, ~0, QueryTriggerInteraction.Collide);
        HashSet<Object> done = new HashSet<Object>();
        foreach (Collider h in hits)
        {
            LakeIceTile tile = h.GetComponentInParent<LakeIceTile>();
            if (tile != null && done.Add(tile) && tile.IsFrozen) tile.Melt();

            MeltableIceBlock block = h.GetComponentInParent<MeltableIceBlock>();
            if (block != null && done.Add(block) && block.meltsFromHeat) block.Melt();
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0.1f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, heatRadius);
    }
}
