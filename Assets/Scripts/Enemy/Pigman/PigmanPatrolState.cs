using UnityEngine;

public class PigmanPatrolState : PigmanState
{
    private const float WaypointStoppingDistance = 0.2f;
    private const float WaypointArrivalThreshold = 0.5f;

    protected override string StateAnimBool => pigman.IsPatrollingParam;

    public PigmanPatrolState(string name, GameObject entity, PigmanFSMController controller)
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
            Agent.stoppingDistance = WaypointStoppingDistance;
            Agent.isStopped = false;
            SetCurrentWaypointDestination();
        }
    }

    public override void LogicUpdate()
    {
        if (pigman.CanSeePlayer())
        {
            fsm.ChangeState(PigmanFSMController.States.Chase);
            return;
        }

        if (pigman.Waypoints == null || pigman.Waypoints.Length == 0)
        {
            pigman.StopMovementIntent();
            return;
        }

        if (Agent != null && Agent.enabled && Agent.isOnNavMesh)
        {
            if (!Agent.pathPending && (!Agent.hasPath || Agent.remainingDistance <= WaypointArrivalThreshold))
            {
                pigman.WaypointIndex = (pigman.WaypointIndex + 1) % pigman.Waypoints.Length;
                SetCurrentWaypointDestination();
            }

            pigman.SteerWithNavMesh(pigman.PatrolSpeedMultiplier);
        }
        else
        {
            pigman.StopMovementIntent();
        }
    }

    private void SetCurrentWaypointDestination()
    {
        if (pigman.Waypoints == null || pigman.Waypoints.Length == 0)
            return;

        Transform wp = pigman.Waypoints[pigman.WaypointIndex];
        if (wp != null)
            Agent.SetDestination(wp.position);
    }
}
