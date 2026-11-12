using UnityEngine;

public class PigmanStunnedState : PigmanState
{
    protected override string StateAnimBool => pigman.IsStunnedParam;

    public PigmanStunnedState(string name, GameObject entity, PigmanFSMController controller)
        : base(name, entity, controller)
    {
    }

    public override void Enter()
    {
        base.Enter();
        pigman.PauseNavMeshAgent();
        Orientation.setLockOnTarget(null);
        Orientation.setMovementDirection(Vector3.zero);
        SetAnimFloat(pigman.SpeedParam, 0f);
        UpdateFreezeAnimationSpeed();
    }

    public override void LogicUpdate()
    {
        pigman.PauseNavMeshAgent();
        UpdateFreezeAnimationSpeed();

        if (!pigman.HasMovementLockTag)
        {
            string targetState = string.IsNullOrEmpty(pigman.ResumeStateName)
                ? PigmanFSMController.States.Patrol
                : pigman.ResumeStateName;

            fsm.ChangeState(targetState);
        }
    }

    public override void Exit()
    {
        if (Anim != null)
            Anim.speed = 1f;

        base.Exit();
    }

    private void UpdateFreezeAnimationSpeed()
    {
        if (Anim != null)
        {
            bool isFrozen = Tags != null && Tags.has(GameplayTags.StatusEffect.frozen);
            Anim.speed = isFrozen ? 0f : 1f;
        }
    }
}
