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
public class RangeEnemyFSMController : MonoBehaviour
{
    public static class States
    {
        public const string Idle = "Idle";
        public const string Patrol = "Patrol";
        public const string MoveTowards = "MoveTowards";
        public const string Shoot = "Shoot";
        public const string Dead = "Dead";
    }

    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private Transform firePoint;
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private Animator animator;

    [Header("Ranges & Sight")]
    [SerializeField] private float detectionRange = 12f;
    [SerializeField] private float sightAngle = 120f;
    [SerializeField] private LayerMask sightObstructionMask = ~0;
    [SerializeField] private float shootRange = 6f;
    [SerializeField] private float shootCooldown = 1.5f;

    [Header("Damage and Element")]
    [SerializeField] public float damage;
    [SerializeField] public string element_tag;
    [SerializeField] public float projectileSpeed;
    [SerializeField] public float heightOffset;
    private DamageData damageData;

    [Header("Movement & Speed Multipliers")]
    [SerializeField] [Range(0f, 2f)] private float patrolSpeedMultiplier = 0.45f;
    [SerializeField] [Range(0f, 2f)] private float moveSpeedMultiplier = 1.0f;
    [SerializeField] private float agentStoppingDistance = 1.5f;
    [SerializeField] private float maxNavDriftDistance = 1.5f;

    [Header("Patrol & Idle (Optional)")]
    [SerializeField] private Transform[] waypoints;
    [SerializeField] private float idleDuration = 2.0f;

    [Header("Animator Parameters")]
    [SerializeField] private string speedParam = "Speed";
    [SerializeField] private string isIdleParam = "IsIdle";
    [SerializeField] private string isPatrollingParam = "IsPatrolling";
    [SerializeField] private string isMovingParam = "IsMoving";
    [SerializeField] private string isShootingParam = "IsShooting";
    [SerializeField] private string isDeadParam = "IsDead";
    [SerializeField] private string shootTriggerParam = "Shoot";
    [SerializeField] private string hitTriggerParam = "Hit";
    [SerializeField] private string dieTriggerParam = "Die";

    [Header("Death")]
    [SerializeField] private float destroyDelay = 2.0f;
    public UnityEvent onDefeated;

    [Header("Debug")]
    [SerializeField] private bool debugLogs = false;

    private NavMeshAgent agent;
    private LocomotionController motor;
    private OrientationController orientation;
    private TagSystem tags;
    private HealthComponent health;
    private Rigidbody rb;
    private Collider[] colliders;

    private LocomotionData runtimeLocomotionData;
    private float baseMaxSpeed = 4.4f;
    private Vector3 homePosition;
    private float nextShootTime;
    private int waypointIndex;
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
    public Transform FirePoint => firePoint;
    public GameObject ProjectilePrefab => projectilePrefab;
    public Transform[] Waypoints => waypoints;
    public Vector3 HomePosition => homePosition;

    public float DetectionRange => detectionRange;
    public float SightAngle => sightAngle;
    public float ShootRange => shootRange;
    public float ShootCooldown => shootCooldown;
    public float PatrolSpeedMultiplier => patrolSpeedMultiplier;
    public float MoveSpeedMultiplier => moveSpeedMultiplier;
    public float AgentStoppingDistance => agentStoppingDistance;
    public float IdleDuration => idleDuration;
    public float DestroyDelay => destroyDelay;
    public bool DebugLogs => debugLogs;

    public string SpeedParam => speedParam;
    public string IsIdleParam => isIdleParam;
    public string IsPatrollingParam => isPatrollingParam;
    public string IsMovingParam => isMovingParam;
    public string IsShootingParam => isShootingParam;
    public string IsDeadParam => isDeadParam;
    public string ShootTriggerParam => shootTriggerParam;
    public string HitTriggerParam => hitTriggerParam;
    public string DieTriggerParam => dieTriggerParam;

    public bool IsDead { get; private set; }

    public int WaypointIndex
    {
        get => waypointIndex;
        set => waypointIndex = value;
    }

    public float NextShootTime
    {
        get => nextShootTime;
        set => nextShootTime = value;
    }

    public bool HasMovementLockTag =>
        tags != null && (
            tags.has(GameplayTags.Locked.movementLock) ||
            tags.has(GameplayTags.StatusEffect.stunned) ||
            tags.has(GameplayTags.State.hitStun)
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

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        CacheAnimatorParameters();

        homePosition = transform.position;

        if (player == null)
        {
            GameObject playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null)
                player = playerObj.transform;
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
            tags.onTagAdded += HandleTagAdded;
    }

    private void OnDisable()
    {
        if (health != null)
            health.onDeath -= HandleDeath;

        if (tags != null)
            tags.onTagAdded -= HandleTagAdded;
    }

    private void OnDestroy()
    {
        if (runtimeLocomotionData != null)
            Destroy(runtimeLocomotionData);
    }

    private void InitStateMachine()
    {
        FSM.AddState(States.Idle, new RangeEnemyIdleState(States.Idle, gameObject, this));
        FSM.AddState(States.Patrol, new RangeEnemyPatrolState(States.Patrol, gameObject, this));
        FSM.AddState(States.MoveTowards, new RangeEnemyMoveTowardsState(States.MoveTowards, gameObject, this));
        FSM.AddState(States.Shoot, new RangeEnemyShootState(States.Shoot, gameObject, this));
        FSM.AddState(States.Dead, new RangeEnemyDeadState(States.Dead, gameObject, this));
    }

    private void Start()
    {
        if (FSM.CurrentState == null)
        {
            FSM.Init(States.Idle);
        }
        damageData = new DamageData(damage, element_tag);
    }

    private void Update()
    {
        if (IsDead)
            return;

        if (IsHealthDepleted())
        {
            HandleDeath();
            return;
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

    // --- Animator Helpers ---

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
        }
    }

    // --- Movement & NavMesh Steering Helpers ---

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
        if (motor != null)
            motor.setMoveDir(Vector3.zero);
        if (orientation != null)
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

    // --- Detection, Range & Combat Helpers ---

    public bool IsHealthDepleted()
    {
        return health != null && health.CurrentHealth <= 0f;
    }

    public float DistanceToPlayer()
    {
        if (player == null)
            return float.MaxValue;
        return Vector3.Distance(transform.position, player.position);
    }

    public bool IsPlayerInDetectionRange()
    {
        if (player == null)
            return false;

        HealthComponent playerHealth = player.GetComponent<HealthComponent>();
        if (playerHealth != null && playerHealth.CurrentHealth <= 0f)
            return false;

        return DistanceToPlayer() <= detectionRange;
    }

    public bool IsPlayerInShootRange()
    {
        if (player == null)
            return false;

        HealthComponent playerHealth = player.GetComponent<HealthComponent>();
        if (playerHealth != null && playerHealth.CurrentHealth <= 0f)
            return false;

        return DistanceToPlayer() <= shootRange;
    }

    public bool CanSeePlayer()
    {
        if (!IsPlayerInDetectionRange())
            return false;

        Vector3 eye = transform.position + Vector3.up * 1f;
        Vector3 toPlayer = (player.position + Vector3.up * 1f) - eye;
        float distance = toPlayer.magnitude;

        if (Vector3.Angle(transform.forward, toPlayer) > sightAngle * 0.5f)
            return false;

        if (Physics.Raycast(eye, toPlayer.normalized, out RaycastHit hit, distance, sightObstructionMask, QueryTriggerInteraction.Ignore))
        {
            return hit.transform == player || hit.transform.IsChildOf(player);
        }

        return false;
    }

    public void ShootProjectile()
    {
        GameAudioManager.PlayEnemyAttack();
        // TODO: Spawn/fire projectile from firePoint towards player
        GameObject proj = GameObject.Instantiate(projectilePrefab);
        if(proj.TryGetComponent<RangeProjectiles>(out RangeProjectiles projectile))
        {
            Vector3 shootDir = ((player.transform.position + Vector3.up * heightOffset) - firePoint.position).normalized;
            projectile.origin = this.gameObject.layer;
            projectile.transform.position = firePoint.position;
            projectile.transform.forward = this.transform.forward;
            projectile.data = damageData;
            projectile.rb.linearVelocity = (shootDir * projectileSpeed)/projectile.rb.mass;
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
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, shootRange);
    }
}
