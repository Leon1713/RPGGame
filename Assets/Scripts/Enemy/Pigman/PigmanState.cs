using UnityEngine;
using UnityEngine.AI;

public abstract class PigmanState : State
{
    protected readonly PigmanFSMController pigman;
    protected readonly StateMachine fsm;

    protected NavMeshAgent Agent => pigman.Agent;
    protected LocomotionController Motor => pigman.Motor;
    protected OrientationController Orientation => pigman.Orientation;
    protected TagSystem Tags => pigman.Tags;
    protected Animator Anim => pigman.Anim;
    protected Transform Player => pigman.Player;

    protected virtual string StateAnimBool => null;

    protected PigmanState(string name, GameObject entity, PigmanFSMController controller)
        : base(name, entity)
    {
        pigman = controller;
        fsm = controller.FSM;
    }

    public override void Enter()
    {
        base.Enter();
        if (!string.IsNullOrEmpty(StateAnimBool))
            SetAnimBool(StateAnimBool, true);

        if (pigman.DebugLogs)
            Debug.Log($"[PigmanFSM:{m_Entity.name}] -> {m_StateName}");
    }

    public override void Exit()
    {
        if (!string.IsNullOrEmpty(StateAnimBool))
            SetAnimBool(StateAnimBool, false);

        base.Exit();
    }

    protected void SetAnimBool(string paramName, bool value) => pigman.SetAnimBool(paramName, value);
    protected void SetAnimFloat(string paramName, float value, float dampTime = 0f, float deltaTime = 0f) =>
        pigman.SetAnimFloat(paramName, value, dampTime, deltaTime);
    protected void SetAnimTrigger(string paramName) => pigman.SetAnimTrigger(paramName);
    protected void ResetAnimTrigger(string paramName) => pigman.ResetAnimTrigger(paramName);
}
