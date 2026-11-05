using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class PigmanAI : MonoBehaviour
{
    enum State { Patrol, Chase, Attack, Return }

    [SerializeField] Transform player;
    [SerializeField] Transform[] waypoints;
    [SerializeField] float sightRange = 10f;
    [SerializeField] float sightAngle = 100f;
    [SerializeField] float loseRange = 16f;
    [SerializeField] float attackRange = 1.8f;
    [SerializeField] float attackCooldown = 1.2f;
    [SerializeField] float patrolSpeed = 1.5f;
    [SerializeField] float chaseSpeed = 3.5f;

    NavMeshAgent agent;
    Animator anim;
    State state;
    int wpIndex;
    float nextAttackTime;
    Vector3 home;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        anim = GetComponentInChildren<Animator>();
        home = transform.position;
    }

    void Start() => EnterState(State.Patrol);

    void Update()
    {
        switch (state)
        {
            case State.Patrol: UpdatePatrol(); break;
            case State.Chase:  UpdateChase();  break;
            case State.Attack: UpdateAttack(); break;
            case State.Return: UpdateReturn(); break;
        }
        if (anim) anim.SetFloat("Speed", agent.velocity.magnitude);
    }

    void EnterState(State next)
    {
        state = next;
        agent.isStopped = false;
        switch (next)
        {
            case State.Patrol:
                agent.speed = patrolSpeed;
                if (waypoints.Length > 0) agent.SetDestination(waypoints[wpIndex].position);
                break;
            case State.Chase:
                agent.speed = chaseSpeed;
                break;
            case State.Attack:
                agent.isStopped = true;
                break;
            case State.Return:
                agent.speed = patrolSpeed;
                agent.SetDestination(home);
                break;
        }
    }

    void UpdatePatrol()
    {
        if (CanSeePlayer()) { EnterState(State.Chase); return; }
        if (waypoints.Length == 0) return;
        if (!agent.pathPending && agent.remainingDistance < 0.4f)
        {
            wpIndex = (wpIndex + 1) % waypoints.Length;
            agent.SetDestination(waypoints[wpIndex].position);
        }
    }

    void UpdateChase()
    {
        float d = Vector3.Distance(transform.position, player.position);
        if (d <= attackRange) { EnterState(State.Attack); return; }
        if (d > loseRange)    { EnterState(State.Return); return; }
        agent.SetDestination(player.position);
    }

    void UpdateAttack()
    {
        float d = Vector3.Distance(transform.position, player.position);
        if (d > attackRange + 0.5f) { EnterState(State.Chase); return; }

        Vector3 dir = player.position - transform.position;
        dir.y = 0;
        if (dir != Vector3.zero)
            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.LookRotation(dir), 10f * Time.deltaTime);

        if (Time.time >= nextAttackTime)
        {
            nextAttackTime = Time.time + attackCooldown;
            if (anim) anim.SetTrigger("Attack");
            // call your player's TakeDamage here, or from an Animation Event
        }
    }

    void UpdateReturn()
    {
        if (CanSeePlayer()) { EnterState(State.Chase); return; }
        if (!agent.pathPending && agent.remainingDistance < 0.4f) EnterState(State.Patrol);
    }

    bool CanSeePlayer()
    {
        Vector3 eye = transform.position + Vector3.up * 1f;
        Vector3 toPlayer = (player.position + Vector3.up * 1f) - eye;
        if (toPlayer.magnitude > sightRange) return false;
        if (Vector3.Angle(transform.forward, toPlayer) > sightAngle * 0.5f) return false;
        // line of sight check so walls block vision
        return Physics.Raycast(eye, toPlayer.normalized, out var hit, sightRange)
               && hit.transform == player;
    }

    public void Init(Transform playerRef, Transform[] points)
    {
        player = playerRef;
        waypoints = points;
    }
}