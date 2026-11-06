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
        CurrentState = StateMap[StateName];
        CurrentState.Enter();
    }

    public void ChangeState(string name) // updates state machine
    {
        State NewState = null;

        if (StateMap.TryGetValue(name, out NewState))
        {
            Debug.Log("State Found!");
        }
        else
        {
            Debug.LogWarning("State not found, did you forgot to call AddState(..)?");
        }

        if (CurrentState.isExit)
            return;
        CurrentState.Exit();
        CurrentState = NewState;
        if (NewState == null)
            Debug.Log(NewState.m_StateName);

        CurrentState.Enter();
    }
}
