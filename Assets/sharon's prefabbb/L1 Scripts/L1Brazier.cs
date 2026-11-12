using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Standalone Fire-only Brazier.
/// - FIRE attack lights it.
/// - Triggers UnityEvents (like SlidingDoor.Open) when lit.
/// Put the collider on the "Interactables" layer.
/// </summary>
public class L1Brazier : Puzzle
{
    [Header("State")]
    public bool startLit = false;
    public bool fireLights = true;
    [Tooltip("Relights by itself after this many seconds of being put out. 0 = stays out")]
    public float relightAfterSeconds = 0f;

    [Header("Visuals")]
    public GameObject flameVisual;
    public Light flameLight;

    [Header("Events")]
    public UnityEvent onLit;
    public UnityEvent onDoused;

    public bool IsLit { get; private set; }

    float relightTimer;

    void Start()
    {
        SetLit(startLit, true);
    }

    public override void OnDamaged(DamageData damage)
    {
        if (damage.element == GameplayTags.Element.fire && fireLights) 
        {
            Ignite();
        }
    }

    public void Ignite() { SetLit(true, false); }
    public void Douse() { SetLit(false, false); }

    void SetLit(bool lit, bool silent)
    {
        bool changed = lit != IsLit;
        IsLit = lit;
        
        if (flameVisual != null) flameVisual.SetActive(lit);
        if (flameLight != null) flameLight.enabled = lit;
        
        relightTimer = relightAfterSeconds;

        if (silent || !changed) return;
        
        if (lit)
        {
            onLit.Invoke();
        }
        else
        {
            onDoused.Invoke();
        }
    }

    void Update()
    {
        if (!IsLit && relightAfterSeconds > 0f)
        {
            relightTimer -= Time.deltaTime;
            if (relightTimer <= 0f) 
            {
                Ignite();
            }
        }
    }
}