using UnityEngine;

public class RangeEnemyMoveTowardsState : RangeEnemyState
{
    public RangeEnemyMoveTowardsState(string name, GameObject entity, RangeEnemyFSMController controller)
        : base(name, entity, controller)
    {
    }

    public override void Enter()
    {
        base.Enter();
        if (Agent != null && Agent.enabled && Agent.isOnNavMesh)
        {
            Agent.stoppingDistance = controller.AgentStoppingDistance;
            Agent.isStopped = false;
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
        else if (controller.IsPlayerInShootRange())
        {
            fsm.ChangeState(RangeEnemyFSMController.States.Shoot);
            return;

        }
        else if (!controller.IsPlayerInDetectionRange())
        {
            fsm.ChangeState(RangeEnemyFSMController.States.Idle);
            return;
        }
        else
        {
            controller.Agent.SetDestination(controller.Player.transform.position);
            controller.SteerWithNavMesh(controller.MoveSpeedMultiplier);
        }
       
    }

    public override void Exit()
    {
        base.Exit();
    }
}
