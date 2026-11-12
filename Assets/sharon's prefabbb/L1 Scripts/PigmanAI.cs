using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class PigmanAI : MonoBehaviour
{
    enum State { Patrol, Chase, Attack, Return }

    [Header("References")]
    [SerializeField] Transform player;

    [Header("Sight")]
    [SerializeField] float sightRange = 10f;
    [SerializeField] float sightAngle = 100f;
    [SerializeField] float loseRange = 16f;

    [Header("Attack")]
    [SerializeField] float attackRange = 2.0f;          // ↑ bumped from 1.8
    [SerializeField] float attackCooldown = 1.2f;
    [SerializeField] float attackDamage = 10f;

    [Header("Movement")]
    [SerializeField] float patrolSpeed = 1.5f;
    [SerializeField] float chaseSpeed = 3.5f;
    [SerializeField] float agentStoppingDistance = 1.5f; // ← key fix

    [Header("Waypoints (optional)")]
    [SerializeField] Transform[] waypoints;

    [Header("Debug")]
    [SerializeField] bool debugLogs = true;

    NavMeshAgent agent;
    Animator anim;
    State state;
    int wpIndex;
    float nextAttackTime;
    Vector3 home;

    bool initialised;
    bool isDead;

    void Start()
    {
        if (!initialised) EnterState(State.Patrol);
    }

    public void Init(Transform playerRef, Transform[] points)
    {
        player = playerRef;
        waypoints = points;
        initialised = true;
        EnterState(State.Chase);
    }

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        anim = GetComponentInChildren<Animator>();
        home = transform.position;

        // Auto-find player if not assigned
        if (player == null)
        {
            var p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;
        }

        // Configure agent for combat
        agent.stoppingDistance = agentStoppingDistance;
        agent.updateRotation = false;  // we handle rotation manually in Attack

        var health = GetComponent<HealthComponent>();
        if(health != null)
            health.onDeath += HandleDeath;
    }

    void Update()
    {
        var health = GetComponent<HealthComponent>();
        if (health != null && health.CurrentHealth <= 0f && !isDead)
        {
            HandleDeath();
            return;
        }

        if (isDead) return;

        switch (state)
        {
            case State.Patrol: UpdatePatrol(); break;
            case State.Chase:  UpdateChase();  break;
            case State.Attack: UpdateAttack(); break;
            case State.Return: UpdateReturn(); break;
        }

        if (anim) anim.SetFloat("Speed", agent.velocity.magnitude, 0.1f, Time.deltaTime);

        if (debugLogs && player != null)
        {
            float d = Vector3.Distance(transform.position, player.position);
            if (Time.frameCount % 30 == 0)   // log every 30 frames
                Debug.Log($"[PigmanAI] state={state} dist={d:F2} attackRange={attackRange} agentStopped={agent.isStopped} agentRemaining={agent.remainingDistance:F2}");
        }
    }

    void EnterState(State next)
    {
        state = next;
        agent.isStopped = false;
        switch (next)
        {
            case State.Patrol:
                agent.speed = patrolSpeed;
                if (waypoints != null && waypoints.Length > 0)
                    agent.SetDestination(waypoints[wpIndex].position);
                break;

            case State.Chase:
                agent.speed = chaseSpeed;
                break;

            case State.Attack:
                agent.isStopped = true;
                agent.velocity = Vector3.zero;
                break;

            case State.Return:
                agent.speed = patrolSpeed;
                agent.SetDestination(home);
                break;
        }
        if (debugLogs) Debug.Log($"[PigmanAI] → {next}");
    }

    void UpdatePatrol()
    {
        if (CanSeePlayer()) { EnterState(State.Chase); return; }
        if (waypoints == null || waypoints.Length == 0) return;
        if (!agent.pathPending && agent.remainingDistance < 0.4f)
        {
            wpIndex = (wpIndex + 1) % waypoints.Length;
            agent.SetDestination(waypoints[wpIndex].position);
        }
    }

    void UpdateChase()
    {
        if (player == null) return;
        float d = Vector3.Distance(transform.position, player.position);

        if (d <= attackRange) { EnterState(State.Attack); return; }
        if (d > loseRange)    { EnterState(State.Return); return; }

        agent.SetDestination(player.position);
    }

    void UpdateAttack()
    {
        if (player == null) return;
        float d = Vector3.Distance(transform.position, player.position);

        // Player ran away — go back to chase
        if (d > attackRange + 1.0f)
        {
            EnterState(State.Chase);
            return;
        }

        // Keep the agent stopped so it doesn't push the player
        agent.isStopped = true;
        agent.velocity = Vector3.zero;

        // Face the player
        Vector3 dir = player.position - transform.position;
        dir.y = 0;
        if (dir != Vector3.zero)
            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.LookRotation(dir), 10f * Time.deltaTime);

        // Attack on cooldown
        if (Time.time >= nextAttackTime)
        {
            nextAttackTime = Time.time + attackCooldown;
            if (anim) anim.SetTrigger("Attack");
            DealDamageToPlayer();
            if (debugLogs) Debug.Log($"[PigmanAI] ATTACK! dist={d:F2}");
        }
    }

    void UpdateReturn()
    {
        if (CanSeePlayer()) { EnterState(State.Chase); return; }
        if (!agent.pathPending && agent.remainingDistance < 0.4f)
            EnterState(State.Patrol);
    }

    bool CanSeePlayer()
    {
        if (player == null) return false;
        Vector3 eye = transform.position + Vector3.up * 1f;
        Vector3 toPlayer = (player.position + Vector3.up * 1f) - eye;

        if (toPlayer.magnitude > sightRange) return false;
        if (Vector3.Angle(transform.forward, toPlayer) > sightAngle * 0.5f) return false;

        return Physics.Raycast(eye, toPlayer.normalized, out var hit, sightRange)
               && hit.transform == player;
    }

    void DealDamageToPlayer()
    {
        if (isDead) return;
        if (player == null) return;

        // Re-check range — player might have moved
        float d = Vector3.Distance(transform.position, player.position);
        if (d > attackRange + 0.5f)
        {
            if (debugLogs) Debug.Log("[PigmanAI] Attack missed — player out of range");
            return;
        }

        var health = player.GetComponent<HealthComponent>();
        if (health == null)
        {
            Debug.LogWarning("[PigmanAI] Player has no HealthComponent!");
            return;
        }

        var damage = new DamageData
        {
            amount  = attackDamage,
            element = GameplayTags.Element.none,
            source  = gameObject
        };

        health.TakeDamage(damage);
        if (debugLogs) Debug.Log($"[PigmanAI] Damaged player for {attackDamage}. Player HP: {health.CurrentHealth}");
    }

    void HandleDeath()
    {
        if(isDead) return;
        isDead = true;

        Debug.Log($"[PigmanAI:{gameObject.name}] HandleDeath fired!");

        if (agent != null)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }

        var col = GetComponent<Collider>();
        if (col != null) col.enabled = false;

        if (anim != null) anim.SetTrigger("Die");

        var mgr = FindFirstObjectByType<Level1Manager>();
        //if (mgr != null) mgr.OnPigmanDied(this);

        Destroy(gameObject, 2f);
    }

}