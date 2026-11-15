using UnityEngine;

public class RangeEnemyDeadState : RangeEnemyState
{
    public RangeEnemyDeadState(string name, GameObject entity, RangeEnemyFSMController controller)
        : base(name, entity, controller)
    {
    }

    public override void Enter()
    {
        base.Enter();

        controller.PauseNavMeshAgent();
        if (Agent != null)
            Agent.enabled = false;

        Orientation.setLockOnTarget(null);
        Orientation.setMovementDirection(Vector3.zero);

        controller.DisableColliders();

        if (controller.Rb != null)
        {
            controller.Rb.linearVelocity = Vector3.zero;
            controller.Rb.isKinematic = true;
        }

        if (Anim != null)
            Anim.speed = 1f;

        SetAnimFloat(controller.SpeedParam, 0f);
        SetAnimTrigger(controller.DieTriggerParam);

        controller.TriggerDestroyAfterDelay();
    }

    public override void LogicUpdate()
    {
        base.LogicUpdate();
    }

    public override void Exit()
    {
        base.Exit();
    }
}
