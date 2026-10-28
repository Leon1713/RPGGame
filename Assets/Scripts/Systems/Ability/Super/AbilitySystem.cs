using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Manages lifecycle of Abilities or action i.e things an entity (players and  mobs) are able to do.
/// Responsible for calling abilities and managing them
/// </summary>
public class AbilitySystem : MonoBehaviour
{
    /// <summary>
    /// class to track state of abilities
    /// cooldown, active etc
    /// </summary>
    public class AbilityRuntime
    {
        public AbilitySO data;
        public bool isActive = false;
        public float coolDownTimer = 0; // <= 0 means cooldown finished > 0 still cooling
        public float durationTimer = 0; // <= 0 means ability is done, > 0 ability is still undergoing

        public void updateTimers()
        {
            if(isActive)
            durationTimer -= Time.deltaTime;

            coolDownTimer -= Time.deltaTime;
        }

        public bool isCooldownDone()
        {
            return coolDownTimer <= 0;
        }
        public bool isDurationDone()
        {
            return durationTimer <= 0;
        }

        public AbilityRuntime(AbilitySO data)
        {
            this.data = data;
        }

    }
    public GameObject rootEntity;
    public List<AbilitySO> abilities;
    public Dictionary<string, AbilityRuntime> runtimes = new Dictionary<string, AbilityRuntime>();
    abilityPayload payload = null;

    TagSystem tags; // strings that are used to manage state.

    public void init()
    {
        payload = new abilityPayload(rootEntity, rootEntity.GetComponent<LocomotionController>(), tags);

        if (abilities.Count > 0)
        {
            foreach (AbilitySO ability in abilities)
            {
                runtimes.Add(ability.abilityName, new AbilityRuntime(ability));
            }
        }
    }

    private void Update()
    {
        foreach(AbilityRuntime runtime in runtimes.Values)
        {
            if(runtime.isActive)
            {
                runtime.data.onTick(payload, Time.deltaTime);
                // check for interrupt
                if(runtime.data.canInterupt(tags))
                {
                    tryDeactivate(runtime.data.name);
                }
                // deactivate when ability finished
                if(runtime.durationTimer <= 0 && runtime.isActive)
                {
                    tryDeactivate(runtime.data.name);
                }
            }

            runtime.updateTimers();
        }
    }

    public bool tryActivate(string abilityName)
    {
        if (payload == null) return false;
        if (!runtimes.TryGetValue(abilityName, out var runtime)) return false;
        if (runtime.isActive || !runtime.isCooldownDone()) return false;
        
        runtime.isActive = true;
        
        runtime.durationTimer = runtime.data.m_Duration;
        runtime.coolDownTimer = runtime.data.m_CoolDown;

        runtime.isActive = true;

        runtime.data.onActivate(payload);
        return true;

    }
    public bool tryDeactivate(string abilityName) {
        if (!runtimes.TryGetValue(abilityName, out var runtime)) return false;
        if (!runtime.isActive) return false;
        if(payload == null) return false;

        runtime.data.onDeactivate(payload);

        runtime.isActive = false;
        runtime.durationTimer = 0;

        return true;
    }
}
