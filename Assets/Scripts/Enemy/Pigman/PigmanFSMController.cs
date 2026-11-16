using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(LocomotionController))]
[RequireComponent(typeof(OrientationController))]
[RequireComponent(typeof(TagSystem))]
[RequireComponent(typeof(HealthComponent))]
[RequireComponent(typeof(StatusEffectListener))]
[RequireComponent(typeof(VFXListener))]
[RequireComponent(typeof(Rigidbody))]
public class PigmanFSMController : MonoBehaviour
{
    public static class States
    {
        public const string Patrol = "Patrol";
        public const string Chase = "Chase";
        public const string Attack = "Attack";
        public const string Return = "Return";
        public const string Stunned = "Stunned";
        public const string Dead = "Dead";
    }

    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private Animator animator;

    [Header("Sight")]
    [SerializeField] private float sightRange = 10f;
    [SerializeField] private float sightAngle = 100f;
    [SerializeField] private float loseRange = 16f;
    [SerializeField] private LayerMask sightObstructionMask = ~0;

    [Header("Attack")]
    [SerializeField] private float attackRange = 2.0f;
    [SerializeField] private float attackCooldown = 1.2f;
    [SerializeField] private float attackDamage = 10f;
    [SerializeField] private float attackKnockback = 4f;
    [SerializeField] private float attackTurnSpeed = 10f;

    [Header("Movement & Speed Multipliers")]
    [SerializeField] [Range(0f, 2f)] private float patrolSpeedMultiplier = 0.45f;
    [SerializeField] [Range(0f, 2f)] private float chaseSpeedMultiplier = 1.0f;
    [SerializeField] private float agentStoppingDistance = 1.5f;
    [SerializeField] private float maxNavDriftDistance = 1.5f;

    [Header("Waypoints (Optional)")]
    [SerializeField] private Transform[] waypoints;

    [Header("Animator Parameters")]
    [SerializeField] private string speedParam = "Speed";
    [SerializeField] private string isPatrollingParam = "IsPatrolling";
    [SerializeField] private string isChasingParam = "IsChasing";
    [SerializeField] private string isAttackingParam = "IsAttacking";
    [SerializeField] private string isReturningParam = "IsReturning";
    [SerializeField] private string isStunnedParam = "IsStunned";
    [SerializeField] private string isDeadParam = "IsDead";
    [SerializeField] private string attackTriggerParam = "Attack";
    [SerializeField] private string hitTriggerParam = "Hit";
    [SerializeField] private string dieTriggerParam = "Die";

    [Header("Death")]
    [SerializeField] private float destroyDelay = 2.0f;
    public UnityEvent onDefeated;

    [Header("Level 2 / Elemental Feedback")]
    [SerializeField] private Color hurtFlash = new Color(0.55f, 0.9f, 1f);
    [SerializeField] private Color immuneFlash = new Color(0.45f, 0.45f, 0.45f);
    [SerializeField, TextArea] private string immuneHint = "Immune! Lake Pigmen can only be hurt by FROST (press 3 / Q).";

    [Header("Debug")]
    [SerializeField] private bool debugLogs = false;

    private NavMeshAgent agent;
    private LocomotionController motor;
    private OrientationController orientation;
    private TagSystem tags;
    private HealthComponent health;
    private Rigidbody rb;
    private Collider[] colliders;
    private Renderer[] renderers;
    private MaterialPropertyBlock mpb;

    private LocomotionData runtimeLocomotionData;
    private float baseMaxSpeed = 4.4f;
    private Vector3 homePosition;
    private bool initialisedFromSpawner;
    private float nextAttackTime;
    private int waypointIndex;
    private string resumeStateName = States.Patrol;
    private static bool immuneHintShown;
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private readonly Dictionary<string, AnimatorControllerParameterType> animatorParamTypes =
        new Dictionary<string, AnimatorControllerParameterType>();

    public StateMachine FSM { get; private set; }
    public NavMeshAgent Agent => agent;
    public LocomotionController Motor => motor;
    public OrientationController Orientation => orientation;
    public TagSystem Tags => tags;
    public HealthComponent Health => health;
    public Rigidbody Rb => rb;
    public Animator Anim => animator;
    public Transform Player => player;
    public Transform[] Waypoints => waypoints;
    public Vector3 HomePosition => homePosition;

    public float SightRange => sightRange;
    public float SightAngle => sightAngle;
    public float LoseRange => loseRange;
    public float AttackRange => attackRange;
    public float AttackCooldown => attackCooldown;
    public float AttackTurnSpeed => attackTurnSpeed;
    public float PatrolSpeedMultiplier => patrolSpeedMultiplier;
    public float ChaseSpeedMultiplier => chaseSpeedMultiplier;
    public float AgentStoppingDistance => agentStoppingDistance;
    public float DestroyDelay => destroyDelay;
    public bool DebugLogs => debugLogs;

    public string SpeedParam => speedParam;
    public string IsPatrollingParam => isPatrollingParam;
    public string IsChasingParam => isChasingParam;
    public string IsAttackingParam => isAttackingParam;
    public string IsReturningParam => isReturningParam;
    public string IsStunnedParam => isStunnedParam;
    public string IsDeadParam => isDeadParam;
    public string AttackTriggerParam => attackTriggerParam;
    public string HitTriggerParam => hitTriggerParam;
    public string DieTriggerParam => dieTriggerParam;

    public int WaypointIndex
    {
        get => waypointIndex;
        set => waypointIndex = value;
    }

    public float NextAttackTime
    {
        get => nextAttackTime;
        set => nextAttackTime = value;
    }

    public string ResumeStateName
    {
        get => resumeStateName;
        set => resumeStateName = value;
    }

    public bool IsDead { get; private set; }

    public bool HasMovementLockTag =>
        tags != null && (
            tags.has(GameplayTags.Locked.movementLock) ||
            tags.has(GameplayTags.State.hitStun) ||
            tags.has(GameplayTags.StatusEffect.frozen) ||
            tags.has(GameplayTags.StatusEffect.stunned)
        );

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        motor = GetComponent<LocomotionController>();
        orientation = GetComponent<OrientationController>();
        tags = GetComponent<TagSystem>();
        health = GetComponent<HealthComponent>();
        rb = GetComponent<Rigidbody>();
        colliders = GetComponentsInChildren<Collider>(true);
        renderers = GetComponentsInChildren<Renderer>(true);
        mpb = new MaterialPropertyBlock();
        immuneHintShown = false;

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        CacheAnimatorParameters();

        homePosition = transform.position;

        if (player == null)
        {
            GameObject playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null)
                player = playerObj.transform;
            else
            {
                InputBroker ib = FindFirstObjectByType<InputBroker>();
                if (ib != null)
                    player = ib.transform;
            }
        }

        if (waypoints != null)
        {
            foreach (Transform t in Waypoints)
            {
                t.parent = null;
            }
        }

        // Decouple NavMeshAgent from Transform: NavMeshAgent computes paths only,
        // while LocomotionController moves the Rigidbody and OrientationController rotates it.
        agent.updatePosition = false;
        agent.updateRotation = false;
        agent.stoppingDistance = agentStoppingDistance;

        orientation.isRotateWithAim = false;

        if (motor.data != null)
        {
            runtimeLocomotionData = Instantiate(motor.data);
            motor.data = runtimeLocomotionData;
            baseMaxSpeed = runtimeLocomotionData.maxSpeed;
        }

        FSM = new StateMachine();
        InitStateMachine();
    }

    private void OnEnable()
    {
        if (health != null)
            health.onDeath += HandleDeath;

        if (tags != null)
        {
            tags.onTagAdded += HandleTagAdded;
            tags.onTagIncrement += HandleTagAdded;
        }
    }

    private void OnDisable()
    {
        if (health != null)
            health.onDeath -= HandleDeath;

        if (tags != null)
        {
            tags.onTagAdded -= HandleTagAdded;
            tags.onTagIncrement -= HandleTagAdded;
        }
    }

    private void OnDestroy()
    {
        if (runtimeLocomotionData != null)
            Destroy(runtimeLocomotionData);
    }

    private void Start()
    {
        if (!initialisedFromSpawner && FSM.CurrentState == null)
        {
            FSM.Init(States.Patrol);
        }
    }

    public void Init(Transform playerRef, Transform[] points)
    {
        player = playerRef;
        waypoints = points;
        initialisedFromSpawner = true;
        FSM.ChangeState(States.Chase);
    }

    private void InitStateMachine()
    {
        FSM.AddState(States.Patrol, new PigmanPatrolState(States.Patrol, gameObject, this));
        FSM.AddState(States.Chase, new PigmanChaseState(States.Chase, gameObject, this));
        FSM.AddState(States.Attack, new PigmanAttackState(States.Attack, gameObject, this));
        FSM.AddState(States.Return, new PigmanReturnState(States.Return, gameObject, this));
        FSM.AddState(States.Stunned, new PigmanStunnedState(States.Stunned, gameObject, this));
        FSM.AddState(States.Dead, new PigmanDeadState(States.Dead, gameObject, this));
    }

    private void Update()
    {
        if (IsDead)
            return;

        if (health != null && health.CurrentHealth <= 0f)
        {
            HandleDeath();
            return;
        }

        if (HasMovementLockTag && FSM.CurrentState != null && FSM.CurrentState.m_StateName != States.Stunned)
        {
            resumeStateName = FSM.CurrentState.m_StateName == States.Attack ? States.Chase : FSM.CurrentState.m_StateName;
            FSM.ChangeState(States.Stunned);
        }

        FSM.LogicUpdate();

        if (rb != null)
        {
            Vector3 horizontalVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            SetAnimFloat(speedParam, horizontalVel.magnitude, 0.1f, Time.deltaTime);
        }
    }

    private void FixedUpdate()
    {
        if (IsDead)
            return;

        FSM.PhysicsUpdate();
    }

    private void LateUpdate()
    {
        if (IsDead)
            return;

        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.nextPosition = transform.position;
        }
    }

    private void CacheAnimatorParameters()
    {
        animatorParamTypes.Clear();
        if (animator == null || animator.runtimeAnimatorController == null)
            return;

        foreach (AnimatorControllerParameter param in animator.parameters)
        {
            animatorParamTypes[param.name] = param.type;
        }
    }

    public bool HasAnimParam(string paramName, AnimatorControllerParameterType expectedType)
    {
        return animator != null
            && !string.IsNullOrEmpty(paramName)
            && animatorParamTypes.TryGetValue(paramName, out AnimatorControllerParameterType actualType)
            && actualType == expectedType;
    }

    public void SetAnimFloat(string paramName, float value, float dampTime = 0f, float deltaTime = 0f)
    {
        if (!HasAnimParam(paramName, AnimatorControllerParameterType.Float))
            return;

        if (dampTime > 0f)
            animator.SetFloat(paramName, value, dampTime, deltaTime);
        else
            animator.SetFloat(paramName, value);
    }

    public void SetAnimBool(string paramName, bool value)
    {
        if (!HasAnimParam(paramName, AnimatorControllerParameterType.Bool))
            return;

        animator.SetBool(paramName, value);
    }

    public void SetAnimTrigger(string paramName)
    {
        if (!HasAnimParam(paramName, AnimatorControllerParameterType.Trigger))
            return;

        animator.SetTrigger(paramName);
    }

    public void ResetAnimTrigger(string paramName)
    {
        if (!HasAnimParam(paramName, AnimatorControllerParameterType.Trigger))
            return;

        animator.ResetTrigger(paramName);
    }

    private void HandleTagAdded(string tag)
    {
        if (tag == GameplayTags.State.hit && !IsDead)
        {
            SetAnimTrigger(hitTriggerParam);
            GameAudioManager.PlayEnemyHit();

            resumeStateName = States.Chase;
            if (FSM.CurrentState != null &&
                (FSM.CurrentState.m_StateName == States.Patrol || FSM.CurrentState.m_StateName == States.Return))
            {
                FSM.ChangeState(States.Chase);
            }

            if (health != null)
                StartCoroutine(CheckHitFeedback(health.CurrentHealth));
        }
    }

    private IEnumerator CheckHitFeedback(float healthBefore)
    {
        yield return null; // damage is applied right after the hit tag in the same frame
        if (IsDead || health == null) yield break;

        if (health.CurrentHealth < healthBefore)
        {
            StartCoroutine(FlashRenderers(hurtFlash));
        }
        else if (health.mustSpecifyElementToDamage)
        {
            StartCoroutine(FlashRenderers(immuneFlash));
            if (!immuneHintShown && !string.IsNullOrEmpty(immuneHint))
            {
                immuneHintShown = true;
                Level2HUD.Show(immuneHint, 4f);
            }
        }
    }

    private IEnumerator FlashRenderers(Color c)
    {
        if (renderers == null || mpb == null) yield break;

        mpb.Clear();
        mpb.SetColor(BaseColorId, c);
        mpb.SetColor(ColorId, c);
        ApplyFlashPropertyBlock(mpb);

        yield return new WaitForSeconds(0.12f);

        mpb.Clear();
        ApplyFlashPropertyBlock(mpb);
    }

    private void ApplyFlashPropertyBlock(MaterialPropertyBlock block)
    {
        foreach (Renderer r in renderers)
        {
            if (r == null || r is ParticleSystemRenderer)
                continue;
            if (!(r is SkinnedMeshRenderer) && !(r is MeshRenderer))
                continue;
            if (r.gameObject.name.IndexOf("Shell", StringComparison.OrdinalIgnoreCase) >= 0)
                continue;

            r.SetPropertyBlock(block);
        }
    }

    public void SetSpeedMultiplier(float multiplier)
    {
        float clamped = Mathf.Max(0f, multiplier);

        if (runtimeLocomotionData != null)
            runtimeLocomotionData.maxSpeed = baseMaxSpeed * clamped;

        if (agent != null)
            agent.speed = baseMaxSpeed * clamped;
    }

    public void SteerWithNavMesh(float speedMultiplier)
    {
        SetSpeedMultiplier(speedMultiplier);

        if (agent == null || !agent.enabled || !agent.isOnNavMesh)
        {
            StopMovementIntent();
            return;
        }

        Vector3 offset = agent.nextPosition - transform.position;
        offset.y = 0f;
        if (offset.sqrMagnitude > maxNavDriftDistance * maxNavDriftDistance)
        {
            agent.nextPosition = transform.position;
        }

        agent.isStopped = false;

        Vector3 desired = agent.desiredVelocity;
        desired.y = 0f;

        bool shouldMove = !agent.pathPending && desired.sqrMagnitude > 0.01f && agent.remainingDistance > agent.stoppingDistance;
        if (shouldMove)
        {
            Vector3 moveDir = desired.normalized;
            motor.setMoveDir(moveDir);
            orientation.setMovementDirection(moveDir);
        }
        else
        {
            StopMovementIntent();
        }
    }

    public void StopMovementIntent()
    {
        motor.setMoveDir(Vector3.zero);
        orientation.setMovementDirection(Vector3.zero);
    }

    public void PauseNavMeshAgent()
    {
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
        }
        StopMovementIntent();
    }

    public bool CanSeePlayer()
    {
        if (player == null)
            return false;

        HealthComponent playerHealth = player.GetComponent<HealthComponent>();
        if (playerHealth != null && playerHealth.CurrentHealth <= 0f)
            return false;

        Vector3 eye = transform.position + Vector3.up * 1f;
        Vector3 toPlayer = (player.position + Vector3.up * 1f) - eye;
        float distance = toPlayer.magnitude;

        if (distance > sightRange)
            return false;

        if (Vector3.Angle(transform.forward, toPlayer) > sightAngle * 0.5f)
            return false;

        int mask = sightObstructionMask & ~(1 << gameObject.layer);
        if (Physics.Raycast(eye, toPlayer.normalized, out RaycastHit hit, sightRange, mask, QueryTriggerInteraction.Ignore))
        {
            return hit.transform == player || hit.transform.IsChildOf(player);
        }

        return false;
    }

    public void DealDamageToPlayer()
    {
        if (IsDead || player == null)
            return;

        float dist = Vector3.Distance(transform.position, player.position);
        if (dist > attackRange + 0.5f)
        {
            if (debugLogs)
                Debug.Log("[PigmanFSM] Attack missed - player out of range");
            return;
        }

        HealthComponent playerHealth = player.GetComponent<HealthComponent>();
        if (playerHealth == null)
            return;

        playerHealth.TakeDamage(new DamageData(attackDamage, GameplayTags.Element.none, gameObject));

        TagSystem playerTags = player.GetComponent<TagSystem>();
        if (playerTags != null)
        {
            playerTags.add(GameplayTags.State.hit);
            playerTags.add(GameplayTags.State.hit_anim);
        }

        IKnockbackable knockbackable = player.GetComponent<IKnockbackable>();
        if (knockbackable != null)
        {
            Vector3 dir = player.position - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
                knockbackable.ApplyKnockback(dir.normalized * attackKnockback + Vector3.up * 1.5f);
        }
    }

    public void DisableColliders()
    {
        if (colliders == null)
            return;

        foreach (Collider col in colliders)
        {
            if (col != null)
                col.enabled = false;
        }
    }

    public void TriggerDestroyAfterDelay()
    {
        Destroy(gameObject, destroyDelay);
    }

    /// <summary>Called by WaterHazard when the Pigman falls into the lake.</summary>
    public void Drown()
    {
        if (IsDead) return;
        HandleDeath();
        Level2HUD.Show("A Pigman sank into the freezing lake!", 2.5f);
    }

    private void HandleDeath()
    {
        if (IsDead)
            return;

        IsDead = true;
        GameAudioManager.PlayEnemyDeath();
        onDefeated?.Invoke();
        FSM.ChangeState(States.Dead);
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 home = Application.isPlaying ? homePosition : transform.position;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, sightRange);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(home, loseRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
