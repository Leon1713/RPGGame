using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public  class State
{
    public float m_StartTime;
    public string m_StateName;
    public GameObject m_Entity;
    public bool isExit;
    public State(string Name, GameObject entity)
    {
        m_Entity = entity;
        m_StateName = Name;
    }
    public virtual void Enter()
    {
        isExit = false ;
        m_StartTime = Time.time;
    }

    public virtual void LogicUpdate()
    {
        //This Updates every frame
    }

    public virtual void PhysicsUpdate()
    {
        // This Updates every fixed intervals
    }
    public virtual void Exit()
    {
        isExit = true;
        Debug.LogWarning(m_StateName + " Time exited: " + (Time.time - m_StartTime));
    }
}
