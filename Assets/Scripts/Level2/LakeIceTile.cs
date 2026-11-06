using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Level 2 lake tile. Frost freezes it into walkable ice, fire melts it back to water.
/// Optional thaw timer: frozen ice cracks (flashes) and melts back after a few seconds,
/// so the player has to keep refreezing it.
/// Uses the team's FreezableWaterBridge (shader + collider) and IceSurface (slippery movement).
/// Put the object on the "Interactables" layer so melee attacks can hit it.
/// </summary>
[RequireComponent(typeof(FreezableWaterBridge))]
[RequireComponent(typeof(IceSurface))]
public class LakeIceTile : Puzzle, IPuzzleCondition
{
    public enum StartState { Water, Ice }

    [Header("State")]
    public StartState startState = StartState.Water;
    [Tooltip("Fire attacks melt this tile")]
    public bool fireMelts = true;
    [Tooltip("Frost attacks freeze this tile")]
    public bool frostFreezes = true;

    [Header("Thawing (melt + refreeze loop)")]
    [Tooltip("Seconds the ice lasts before melting by itself. 0 = stays frozen forever")]
    public float thawAfterSeconds = 0f;
    [Tooltip("How many seconds before thawing the ice starts cracking/flashing as a warning")]
    public float warningSeconds = 2f;
    public float warningFlashSpeed = 8f;

    [Header("Enemy trapping")]
    [Tooltip("Enemies standing on/in the tile get the frozen status when it freezes")]
    public bool freezeTrapsEnemies = true;

    [Header("Events")]
    public UnityEvent onFrozen;
    public UnityEvent onMelted;

    FreezableWaterBridge bridge;
    Renderer rend;
    Collider col;
    MaterialPropertyBlock mpb;
    bool wantsFrozen;
    float thawTimer;
    float baseCrack = 1.3f;
    bool warningActive;

    static readonly int CrackIntensityId = Shader.PropertyToID("_CrackIntensity");

    public bool IsFrozen { get { return bridge != null && bridge.IsFrozen; } }
    public bool IsSolved { get { return IsFrozen; } }
    /// <summary>0..1 how much ice time is left (1 = fresh). Always 1 for permanent ice.</summary>
    public float ThawRemaining01 { get { return (thawAfterSeconds <= 0f || !wantsFrozen) ? 1f : Mathf.Clamp01(thawTimer / thawAfterSeconds); } }

    void Awake()
    {
        bridge = GetComponent<FreezableWaterBridge>();
        rend = GetComponent<Renderer>();
        col = GetComponent<Collider>();
        mpb = new MaterialPropertyBlock();
        if (rend != null && rend.sharedMaterial != null && rend.sharedMaterial.HasProperty(CrackIntensityId))
            baseCrack = rend.sharedMaterial.GetFloat(CrackIntensityId);
    }

    void Start()
    {
        // Snap to the starting state (the bridge lerps from currentProgress to target)
        if (startState == StartState.Ice)
        {
            bridge.currentProgress = 1f;
            wantsFrozen = true;
            thawTimer = thawAfterSeconds;
            bridge.Freeze();
        }
        else
        {
            bridge.currentProgress = 0f;
            wantsFrozen = false;
            bridge.Melt();
        }
    }

    public override void OnDamaged(DamageData damage)
    {
        if (damage.element == GameplayTags.Element.frost && frostFreezes)
            Freeze();
        else if (damage.element == GameplayTags.Element.fire && fireMelts)
            Melt();
    }

    /// <summary>Freeze (or refreeze, which resets the thaw timer).</summary>
    public void Freeze()
    {
        bool wasFrozen = wantsFrozen;
        wantsFrozen = true;
        thawTimer = thawAfterSeconds;
        SetCrack(baseCrack);
        bridge.Freeze();
        if (freezeTrapsEnemies) TrapEnemies();
        if (!wasFrozen) onFrozen.Invoke();
    }

    public void Melt()
    {
        bool wasFrozen = wantsFrozen;
        wantsFrozen = false;
        SetCrack(baseCrack);
        bridge.Melt();
        if (wasFrozen) onMelted.Invoke();
    }

    void Update()
    {
        if (!wantsFrozen || thawAfterSeconds <= 0f) return;

        thawTimer -= Time.deltaTime;

        if (thawTimer <= warningSeconds)
        {
            float pulse = (Mathf.Sin(Time.time * warningFlashSpeed) + 1f) * 0.5f;
            SetCrack(Mathf.Lerp(baseCrack, 3f, pulse));
        }

        if (thawTimer <= 0f)
            Melt();
    }

    void SetCrack(float value)
    {
        if (rend == null || !rend.sharedMaterial || !rend.sharedMaterial.HasProperty(CrackIntensityId)) return;
        rend.GetPropertyBlock(mpb);
        mpb.SetFloat(CrackIntensityId, value);
        rend.SetPropertyBlock(mpb);
    }

    void TrapEnemies()
    {
        if (col == null) return;
        int enemyMask = LayerMask.GetMask("Enemy");
        Bounds b = col.bounds;
        Vector3 center = b.center + Vector3.up * 1f;
        Vector3 half = new Vector3(b.extents.x, 1.2f, b.extents.z);
        Collider[] hits = Physics.OverlapBox(center, half, Quaternion.identity, enemyMask, QueryTriggerInteraction.Collide);
        foreach (Collider h in hits)
        {
            TagSystem t = h.GetComponentInParent<TagSystem>();
            if (t != null && h.GetComponentInParent<HealthComponent>() != null)
                t.add(GameplayTags.StatusEffect.frozen);
        }
    }
}
