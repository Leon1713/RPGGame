using UnityEngine;

public class RangeEnemyShootState : RangeEnemyState
{
    public RangeEnemyShootState(string name, GameObject entity, RangeEnemyFSMController controller)
        : base(name, entity, controller)
    {
    }

    public override void Enter()
    {
        base.Enter();
        controller.PauseNavMeshAgent();
        Orientation.setLockOnTarget(Player);

        Anim.SetTrigger(controller.ShootTriggerParam);
    }

    public override void LogicUpdate()
    {
        base.LogicUpdate();
        if (controller.IsHealthDepleted())
        {
            fsm.ChangeState(RangeEnemyFSMController.States.Dead);
            return;
        }
            
        if(Player == null)
        {
            fsm.ChangeState(RangeEnemyFSMController.States.Idle);
            return;
        }

        if(!controller.IsPlayerInShootRange() && controller.IsPlayerInDetectionRange())
        {
            fsm.ChangeState(RangeEnemyFSMController.States.MoveTowards);
            return;
        }
        else if(!controller.IsPlayerInDetectionRange())
        {
            fsm.ChangeState(RangeEnemyFSMController.States.Idle);
        }
        else
        {
            if(controller.gameObject.TryGetComponent<RangeComponent>(out RangeComponent range))
            {
                if(range.tryActivate())
                {
                    SetAnimTrigger(controller.ShootTriggerParam);
                }
            }
            //if(Time.time >= controller.NextShootTime)
            //{
            //    controller.NextShootTime = Time.time + controller.ShootCooldown;
            //    SetAnimTrigger(controller.ShootTriggerParam);
            //    controller.ShootProjectile();
            //}
        }

        // TODO:
        // - If health is 0 -> fsm.ChangeState(RangeEnemyFSMController.States.Dead)
        // - If player is outside shoot range:
        //     - If still inside detection range -> fsm.ChangeState(RangeEnemyFSMController.States.MoveTowards)
        //     - Else (outside detection range) -> fsm.ChangeState(RangeEnemyFSMController.States.Idle)
        // - Else (within shoot range) -> face player and shoot on cooldown
    }

    public override void Exit()
    {
        base.Exit();

        if (Orientation != null)
            Orientation.setLockOnTarget(null);
        Agent.isStopped = false;
    }
}
