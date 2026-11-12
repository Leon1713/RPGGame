using UnityEngine;

public class PigmanReturnState : PigmanState
{
    private const float HomeStoppingDistance = 0.2f;
    private const float HomeArrivalThreshold = 0.5f;

    protected override string StateAnimBool => pigman.IsReturningParam;

    public PigmanReturnState(string name, GameObject entity, PigmanFSMController controller)
        : base(name, entity, controller)
    {
    }

    public override void Enter()
    {
        base.Enter();
        Orientation.setLockOnTarget(null);
        pigman.SetSpeedMultiplier(pigman.PatrolSpeedMultiplier);

        if (Agent != null && Agent.enabled && Agent.isOnNavMesh)
        {
            Agent.stoppingDistance = HomeStoppingDistance;
            Agent.isStopped = false;
            Agent.SetDestination(pigman.HomePosition);
        }
    }

    public override void LogicUpdate()
    {
        if (pigman.CanSeePlayer())
        {
            fsm.ChangeState(PigmanFSMController.States.Chase);
            return;
        }

        Vector3 flatToHome = pigman.HomePosition - m_Entity.transform.position;
        flatToHome.y = 0f;
        if (flatToHome.magnitude <= HomeArrivalThreshold)
        {
            fsm.ChangeState(PigmanFSMController.States.Patrol);
            return;
        }

        if (Agent != null && Agent.enabled && Agent.isOnNavMesh)
        {
            if (!Agent.pathPending && (!Agent.hasPath || Agent.remainingDistance <= HomeArrivalThreshold))
            {
                fsm.ChangeState(PigmanFSMController.States.Patrol);
                return;
            }

            pigman.SteerWithNavMesh(pigman.PatrolSpeedMultiplier);
        }
        else
        {
            pigman.StopMovementIntent();
        }
    }
}
