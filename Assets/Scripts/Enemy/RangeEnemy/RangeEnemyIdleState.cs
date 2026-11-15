using UnityEngine;

public class RangeEnemyIdleState : RangeEnemyState
{
    private float idleTimer;

    protected override string StateAnimBool => controller.IsIdleParam;

    public RangeEnemyIdleState(string name, GameObject entity, RangeEnemyFSMController controller)
        : base(name, entity, controller)
    {
    }

    public override void Enter()
    {
        base.Enter();
        idleTimer = controller.IdleDuration;

        if (Orientation != null)
            Orientation.setLockOnTarget(null);

        controller.PauseNavMeshAgent();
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

        // If patrol waypoints are assigned, transition to Patrol after idleDuration
        if (controller.Waypoints != null && controller.Waypoints.Length > 0)
        {
            idleTimer -= Time.deltaTime;
            if (idleTimer <= 0f)
            {
                fsm.ChangeState(RangeEnemyFSMController.States.Patrol);
            }
        }
    }

    public override void Exit()
    {
        base.Exit();
    }
}
