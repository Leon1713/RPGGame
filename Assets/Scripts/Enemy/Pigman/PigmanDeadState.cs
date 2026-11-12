using UnityEngine;

public class PigmanDeadState : PigmanState
{
    protected override string StateAnimBool => pigman.IsDeadParam;

    public PigmanDeadState(string name, GameObject entity, PigmanFSMController controller)
        : base(name, entity, controller)
    {
    }

    public override void Enter()
    {
        base.Enter();

        pigman.PauseNavMeshAgent();
        if (Agent != null)
            Agent.enabled = false;

        Orientation.setLockOnTarget(null);
        Orientation.setMovementDirection(Vector3.zero);

        pigman.DisableColliders();

        if (pigman.Rb != null)
        {
            pigman.Rb.linearVelocity = Vector3.zero;
            pigman.Rb.isKinematic = true;
        }

        if (Anim != null)
            Anim.speed = 1f;

        SetAnimFloat(pigman.SpeedParam, 0f);
        SetAnimTrigger(pigman.DieTriggerParam);

        pigman.TriggerDestroyAfterDelay();
    }
}
