using UnityEngine;

public class RangeEnemyPatrolState : RangeEnemyState
{
    private const float WaypointStoppingDistance = 0.2f;
    private const float WaypointArrivalThreshold = 0.5f;

    protected override string StateAnimBool => controller.IsPatrollingParam;

    public RangeEnemyPatrolState(string name, GameObject entity, RangeEnemyFSMController controller)
        : base(name, entity, controller)
    {
    }

    public override void Enter()
    {
        base.Enter();

        if (Orientation != null)
            Orientation.setLockOnTarget(null);

        controller.SetSpeedMultiplier(controller.PatrolSpeedMultiplier);

        if (Agent != null && Agent.enabled && Agent.isOnNavMesh)
        {
            Agent.stoppingDistance = WaypointStoppingDistance;
            Agent.isStopped = false;
            SetCurrentWaypointDestination();
        }
    }

    public override void LogicUpdate()
    {
        base.LogicUpdate();

        if (controller.IsHealthDepleted())
        {
            fsm.ChangeState(RangeEnemyFSMController.States.Dead);
            return;
        }

        if (controller.IsPlayerInDetectionRange())
        {
            if (controller.IsPlayerInShootRange())
                fsm.ChangeState(RangeEnemyFSMController.States.Shoot);
            else
                fsm.ChangeState(RangeEnemyFSMController.States.MoveTowards);
            return;
        }

        if (controller.Waypoints == null || controller.Waypoints.Length == 0)
        {
            fsm.ChangeState(RangeEnemyFSMController.States.Idle);
            return;
        }

        if (Agent != null && Agent.enabled && Agent.isOnNavMesh)
        {
            if (!Agent.pathPending && (!Agent.hasPath || Agent.remainingDistance <= WaypointArrivalThreshold))
            {
                controller.WaypointIndex = (controller.WaypointIndex + 1) % controller.Waypoints.Length;

                if (controller.IdleDuration > 0f)
                {
                    fsm.ChangeState(RangeEnemyFSMController.States.Idle);
                    return;
                }

                SetCurrentWaypointDestination();
            }

            controller.SteerWithNavMesh(controller.PatrolSpeedMultiplier);
        }
        else
        {
            controller.StopMovementIntent();
        }
    }

    private void SetCurrentWaypointDestination()
    {
        if (controller.Waypoints == null || controller.Waypoints.Length == 0)
            return;

        Transform wp = controller.Waypoints[controller.WaypointIndex];
        if (wp != null)
            Agent.SetDestination(wp.position);
    }

    public override void Exit()
    {
        base.Exit();
    }
}
