using UnityEngine;

public class PigmanChaseState : PigmanState
{
    protected override string StateAnimBool => pigman.IsChasingParam;

    public PigmanChaseState(string name, GameObject entity, PigmanFSMController controller)
        : base(name, entity, controller)
    {
    }

    public override void Enter()
    {
        base.Enter();
        Orientation.setLockOnTarget(null);
        pigman.SetSpeedMultiplier(pigman.ChaseSpeedMultiplier);

        if (Agent != null && Agent.enabled && Agent.isOnNavMesh)
        {
            Agent.stoppingDistance = pigman.AgentStoppingDistance;
            Agent.isStopped = false;
        }
    }

    public override void LogicUpdate()
    {
        if (Player == null)
        {
            fsm.ChangeState(PigmanFSMController.States.Return);
            return;
        }

        HealthComponent playerHealth = Player.GetComponent<HealthComponent>();
        if (playerHealth != null && playerHealth.CurrentHealth <= 0f)
        {
            fsm.ChangeState(PigmanFSMController.States.Return);
            return;
        }

        float dist = Vector3.Distance(m_Entity.transform.position, Player.position);
        if (dist <= pigman.AttackRange)
        {
            fsm.ChangeState(PigmanFSMController.States.Attack);
            return;
        }

        if (dist > pigman.LoseRange)
        {
            fsm.ChangeState(PigmanFSMController.States.Return);
            return;
        }

        if (Agent != null && Agent.enabled && Agent.isOnNavMesh)
        {
            Agent.SetDestination(Player.position);
        }

        pigman.SteerWithNavMesh(pigman.ChaseSpeedMultiplier);
    }
}
