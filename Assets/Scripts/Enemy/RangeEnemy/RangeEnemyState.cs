using UnityEngine;
using UnityEngine.AI;

public abstract class RangeEnemyState : State
{
    protected readonly RangeEnemyFSMController controller;
    protected readonly StateMachine fsm;

    protected NavMeshAgent Agent => controller.Agent;
    protected LocomotionController Motor => controller.Motor;
    protected OrientationController Orientation => controller.Orientation;
    protected TagSystem Tags => controller.Tags;
    protected HealthComponent Health => controller.Health;
    protected Animator Anim => controller.Anim;
    protected Transform Player => controller.Player;

    protected virtual string StateAnimBool => null;

    protected RangeEnemyState(string name, GameObject entity, RangeEnemyFSMController controller)
        : base(name, entity)
    {
        this.controller = controller;
        this.fsm = controller.FSM;
    }

    public override void Enter()
    {
        base.Enter();
        if (!string.IsNullOrEmpty(StateAnimBool))
            SetAnimBool(StateAnimBool, true);

        if (controller.DebugLogs)
            Debug.Log($"[RangeEnemyFSM:{m_Entity.name}] -> {m_StateName}");
    }

    public override void Exit()
    {
        if (!string.IsNullOrEmpty(StateAnimBool))
            SetAnimBool(StateAnimBool, false);

        base.Exit();
    }

    public override void LogicUpdate()
    {
        base.LogicUpdate();
    }

    public override void PhysicsUpdate()
    {
        base.PhysicsUpdate();
    }

    protected void SetAnimBool(string paramName, bool value) => controller.SetAnimBool(paramName, value);
    protected void SetAnimFloat(string paramName, float value, float dampTime = 0f, float deltaTime = 0f) =>
        controller.SetAnimFloat(paramName, value, dampTime, deltaTime);
    protected void SetAnimTrigger(string paramName) => controller.SetAnimTrigger(paramName);
    protected void ResetAnimTrigger(string paramName) => controller.ResetAnimTrigger(paramName);
}
