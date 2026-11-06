using UnityEditorInternal;
using UnityEngine;

public class MovePlatform : State
{
    MovingPlatform MovingPlatform;
    public MovePlatform(string Name, GameObject entity) : base(Name, entity)
    {
    }

    public override void Enter()
    {
        base.Enter();
        MovingPlatform = m_Entity.GetComponent<MovingPlatform>();
    }

    
    public override void Exit()
    {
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

    public override string ToString()
    {
        return base.ToString();
    }
}
