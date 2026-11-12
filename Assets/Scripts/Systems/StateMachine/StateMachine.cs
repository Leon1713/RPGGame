using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StateMachine
{
    public State CurrentState;
    private Dictionary<string, State> StateMap;

    public StateMachine(State newState = null)
    {
        CurrentState = newState;
        StateMap = new Dictionary<string, State>();
    }

    public void AddState(string name, State state)
    {
        StateMap.Add(name, state);
    }

    public void Init(string StateName)
    {
        if (!StateMap.TryGetValue(StateName, out State initialState) || initialState == null)
        {
            Debug.LogWarning($"Initial state '{StateName}' not found, did you forget to call AddState(..)?");
            return;
        }

        CurrentState = initialState;
        CurrentState.Enter();
    }

    public void ChangeState(string name)
    {
        if (!StateMap.TryGetValue(name, out State newState) || newState == null)
        {
            Debug.LogWarning($"State '{name}' not found, did you forget to call AddState(..)?");
            return;
        }

        if (CurrentState == newState)
            return;

        if (CurrentState != null && !CurrentState.isExit)
        {
            CurrentState.Exit();
        }

        CurrentState = newState;
        CurrentState.Enter();
    }

    public void LogicUpdate()
    {
        CurrentState?.LogicUpdate();
    }

    public void PhysicsUpdate()
    {
        CurrentState?.PhysicsUpdate();
    }
}
