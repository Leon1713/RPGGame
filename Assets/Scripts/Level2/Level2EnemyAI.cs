using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Simple melee enemy for Level 2 (Lake Pigman).
/// Chases the player inside a leash area, won't walk off ledges into the water,
/// stops while frozen/stunned (movement lock), and gives feedback when hit by an element it is immune to.
/// Pair with HealthComponent (mustSpecifyElementToDamage = true, element.frost) to make it weak to ice only.
/// </summary>
[RequireComponent(typeof(LocomotionController))]
[RequireComponent(typeof(HealthComponent))]
[RequireComponent(typeof(TagSystem))]
public class Level2EnemyAI : MonoBehaviour
{
    [Header("Senses")]
    public float detectRadius = 9f;
    [Tooltip("Gives up the chase if the player is this far from the enemy's spawn point")]
    public float leashRadius = 12f;
    [Tooltip("Ground layers used for the ledge check (Ground + Interactables so frozen ice counts)")]
    public LayerMask groundMask = ~0;
    public float ledgeCheckDistance = 1.0f;

    [Header("Attack")]
    public float attackRange = 1.7f;
    public float attackDamage = 10f;
    public float attackCooldown = 1.6f;
    [Tooltip("Delay between starting the swing and the hit landing (player can dodge)")]
    public float attackWindup = 0.45f;
    public float knockback = 6f;

    [Header("Animation (optional - Pigman controller names)")]
    public Animator animator;
    [Tooltip("Bool set to true on start (Pigman needs 'aggressive' before its walk/attack/hit animations can play). Ignored if the animator doesn't have it")]
    public string stanceBool = "aggressive";
    public string walkBool = "aggressive_walk";
    public string attackTrigger = "attack0";
    public string hitTrigger = "hit0";
    public string deathTrigger = "death0";

    [Header("Feedback")]
    public Color hurtFlash = new Color(0.55f, 0.9f, 1f);
    public Color immuneFlash = new Color(0.45f, 0.45f, 0.45f);
    [TextArea] public string immuneHint = "Immune! Lake Pigmen can only be hurt by FROST (press 3 / Q).";
    public float destroyDelay = 2.5f;

    public UnityEvent onDefeated;

    public bool IsDead { get; private set; }

    LocomotionController motor;
    HealthComponent health;
    TagSystem tags;
    Rigidbody rb;
    Collider[] cols;
    Renderer[] renderers;
    MaterialPropertyBlock mpb;

    Transform player;
    HealthComponent playerHealth;
    Vector3 home;
    float nextAttackTime;
    bool attacking;
    static bool immuneHintShown;

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int ColorId = Shader.PropertyToID("_Color");

    void Awake()
    {
        motor = GetComponent<LocomotionController>();
        health = GetComponent<HealthComponent>();
        tags = GetComponent<TagSystem>();
        rb = GetComponent<Rigidbody>();
        cols = GetComponentsInChildren<Collider>();
        renderers = GetComponentsInChildren<Renderer>();
        mpb = new MaterialPropertyBlock();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        home = transform.position;
        immuneHintShown = false;
    }

    void OnEnable()
    {
        health.onDeath += Die;
        tags.onTagAdded += OnTag;
        tags.onTagIncrement += OnTag;
    }

    void OnDisable()
    {
        health.onDeath -= Die;
        tags.onTagAdded -= OnTag;
        tags.onTagIncrement -= OnTag;
    }

    void Start()
    {
        InputBroker pb = FindFirstObjectByType<InputBroker>();
        if (pb != null)
        {
            player = pb.transform;
            playerHealth = pb.GetComponent<HealthComponent>();
        }
        SetBool(stanceBool, true);
    }

    bool Locked
    {
        get
        {
            return tags.has(GameplayTags.Locked.movementLock) || tags.has(GameplayTags.State.hitStun)
                || tags.has(GameplayTags.StatusEffect.frozen) || tags.has(GameplayTags.StatusEffect.stunned);
        }
    }

    void Update()
    {
        if (IsDead) return;

        Vector3 move = Vector3.zero;
        Vector3 face = Vector3.zero;

        if (!Locked && !attacking)
        {
            bool playerAlive = player != null && (playerHealth == null || playerHealth.CurrentHealth > 0f);
            Vector3 toPlayer = playerAlive ? Flat(player.position - transform.position) : Vector3.zero;
            float dist = toPlayer.magnitude;
            bool inLeash = playerAlive && Flat(player.position - home).magnitude <= leashRadius;

            if (playerAlive && inLeash && dist <= detectRadius)
            {
                face = toPlayer;
                if (dist > attackRange * 0.85f) move = toPlayer.normalized;
                else if (Time.time >= nextAttackTime) StartCoroutine(Attack());
            }
            else
            {
                Vector3 toHome = Flat(home - transform.position);
                if (toHome.magnitude > 0.6f) { move = toHome.normalized; face = toHome; }
            }

            if (move != Vector3.zero && !GroundAhead(move)) move = Vector3.zero;
        }

        motor.setMoveDir(move);

        if (face.sqrMagnitude > 0.001f && !Locked)
        {
            Quaternion target = Quaternion.LookRotation(face.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, 10f * Time.deltaTime);
        }

        SetBool(walkBool, move != Vector3.zero);
    }

    IEnumerator Attack()
    {
        attacking = true;
        nextAttackTime = Time.time + attackCooldown;
        SetTrigger(attackTrigger);
        GameAudioManager.PlayEnemyAttack();

        float t = 0f;
        while (t < attackWindup)
        {
            if (IsDead || Locked) { attacking = false; yield break; } // frozen mid-swing cancels the hit
            t += Time.deltaTime;
            yield return null;
        }

        if (player != null && Flat(player.position - transform.position).magnitude <= attackRange * 1.3f)
        {
            if (playerHealth != null)
                playerHealth.TakeDamage(new DamageData(attackDamage, GameplayTags.Element.none, gameObject));

            TagSystem pt = player.GetComponent<TagSystem>();
            if (pt != null) pt.add(GameplayTags.State.hit);

            LocomotionController pm = player.GetComponent<LocomotionController>();
            if (pm != null)
            {
                Vector3 dir = Flat(player.position - transform.position).normalized;
                pm.setForce(dir * knockback + Vector3.up * 2f, ForceMode.VelocityChange);
            }
        }

        yield return new WaitForSeconds(0.3f);
        attacking = false;
    }

    bool GroundAhead(Vector3 dir)
    {
        Vector3 origin = transform.position + dir.normalized * ledgeCheckDistance + Vector3.up * 0.5f;
        return Physics.Raycast(origin, Vector3.down, 3f, groundMask, QueryTriggerInteraction.Ignore);
    }

    // ---------- Hit feedback ----------
    void OnTag(string tag)
    {
        if (tag == GameplayTags.State.hit && !IsDead)
            StartCoroutine(CheckHit(health.CurrentHealth));
    }

    IEnumerator CheckHit(float healthBefore)
    {
        yield return null; // damage is applied right after the hit tag in the same frame
        if (IsDead) yield break;
        if (health.CurrentHealth < healthBefore)
        {
            SetTrigger(hitTrigger);
            GameAudioManager.PlayEnemyHit();
            StartCoroutine(Flash(hurtFlash));
        }
        else
        {
            StartCoroutine(Flash(immuneFlash));
            if (!immuneHintShown && !string.IsNullOrEmpty(immuneHint))
            {
                immuneHintShown = true;
                Level2HUD.Show(immuneHint, 4f);
            }
        }
    }

    IEnumerator Flash(Color c)
    {
        mpb.Clear();
        mpb.SetColor(BaseColorId, c);
        mpb.SetColor(ColorId, c);
        foreach (Renderer r in renderers) if (r != null && !(r is ParticleSystemRenderer)) r.SetPropertyBlock(mpb);
        yield return new WaitForSeconds(0.12f);
        mpb.Clear();
        foreach (Renderer r in renderers) if (r != null && !(r is ParticleSystemRenderer)) r.SetPropertyBlock(mpb);
    }

    // ---------- Death ----------
    /// <summary>Called by WaterHazard when the enemy falls into the lake (e.g. you melted the ice under it).</summary>
    public void Drown()
    {
        if (IsDead) return;
        Die();
        Level2HUD.Show("A Pigman sank into the freezing lake!", 2.5f);
    }

    void Die()
    {
        if (IsDead) return;
        IsDead = true;
        GameAudioManager.PlayEnemyDeath();
        StopAllCoroutines();
        motor.setMoveDir(Vector3.zero);
        SetBool(walkBool, false);
        SetTrigger(deathTrigger);
        foreach (Collider c in cols) if (c != null) c.enabled = false;
        if (rb != null) { rb.linearVelocity = Vector3.zero; rb.isKinematic = true; }
        onDefeated.Invoke();
        Destroy(gameObject, destroyDelay);
    }

    // ---------- Helpers ----------
    static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

    bool HasParam(string param, AnimatorControllerParameterType type)
    {
        if (animator == null || string.IsNullOrEmpty(param) || animator.runtimeAnimatorController == null) return false;
        foreach (AnimatorControllerParameter p in animator.parameters)
            if (p.name == param && p.type == type) return true;
        return false;
    }

    void SetBool(string param, bool value)
    {
        if (HasParam(param, AnimatorControllerParameterType.Bool)) animator.SetBool(param, value);
    }

    void SetTrigger(string param)
    {
        if (HasParam(param, AnimatorControllerParameterType.Trigger)) animator.SetTrigger(param);
    }

    void OnDrawGizmosSelected()
    {
        Vector3 h = Application.isPlaying ? home : transform.position;
        Gizmos.color = Color.yellow; Gizmos.DrawWireSphere(transform.position, detectRadius);
        Gizmos.color = Color.cyan; Gizmos.DrawWireSphere(h, leashRadius);
        Gizmos.color = Color.red; Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
