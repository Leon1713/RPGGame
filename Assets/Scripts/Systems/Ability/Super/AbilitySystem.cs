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
        public float durationTimer = 0; // <= 0 means ability is done, > 0 ability is still undergoing,  -1 means inf

        public void updateTimers()
        {
            if(isActive && durationTimer > -1) // countdown duration only when duration not inf
            durationTimer -= Time.deltaTime;

            coolDownTimer -= Time.deltaTime;
            
        }

        public bool isCooldownDone()
        {
            return coolDownTimer <= 0;
        }
        public bool isDurationDone()
        {
            return durationTimer <= 0 && durationTimer > -1;
        }
        public AbilityRuntime(AbilitySO data)
        {
            this.data = data;
        }
    }
    public GameObject rootEntity;
    public List<AbilitySO> abilities;
    public Dictionary<string, AbilityRuntime> runtimes = new Dictionary<string, AbilityRuntime>();
    AbilityPayload payload = null;

    // centralize buffer system
    public AbilityInput bufferedInput = AbilityInput.none;
    public float inputBufferTimer = 0;

    public int bufferedPriority = -1;

    public float inputBufferTime = 0.2f;

    TagSystem tags; // strings that are used to manage state.

    public void init()
    {
        tags = rootEntity.GetComponent<TagSystem>();
        payload = new AbilityPayload(rootEntity,tags);

        if (abilities.Count > 0)
        {
            foreach (AbilitySO ability in abilities)
            {
                runtimes.Add(ability.abilityName, new AbilityRuntime(ability));
            }
        }
    }

    public void registerAbility(AbilitySO ability)
    {
        abilities.Add(ability);
        runtimes.Add(ability.abilityName, new AbilityRuntime(ability));
    }

    public void lostAbility(AbilitySO ability)
    {
        abilities.Remove(ability);
        runtimes.Remove(ability.abilityName);
    }
    private void Start()
    {
        init();
    }
    private void Update()
    {
        foreach(AbilityRuntime runtime in runtimes.Values)
        {
            if(runtime.isActive)
            {
                // deactivate if timer is not inf and is up
                if (runtime.durationTimer <= 0 && runtime.data.m_Duration > -1)
                {
                    tryDeactivate(runtime.data.abilityName);
                }
                else if (runtime.data.canInterupt(tags)) // deactivate if interupting tags present
                {
                    tryDeactivate(runtime.data.abilityName);
                }
                else
                {
                    runtime.data.onTick(payload, Time.deltaTime);
                }
                // check for interrupt
                // deactivate when ability finished
            }
            else if(!runtime.isActive)
            {
                if(runtime.data.input == bufferedInput && inputBufferTimer > 0)
                {
                    tryActivate(runtime.data.abilityName);
                }
            }
            runtime.updateTimers();
        }
            inputBufferTimer -= Time.deltaTime;
    }

    /// <summary>
    ///  Method to activate all abilities.
    ///  All ability activation needs to be route to this method
    ///  call to activate an given ability
    /// </summary>
    /// <param name="abilityName"></param>
    /// <returns>
    /// the outcome of the activation
    /// </returns>
    public bool tryActivate(string abilityName)
    {
        if (payload == null) return false;
        if (!runtimes.TryGetValue(abilityName, out var runtime)) return false;
        if (runtime.isActive || !runtime.isCooldownDone()) return false;
        if (!runtime.data.canActivate(tags)) return false;
        
        runtime.isActive = true;
        
        runtime.durationTimer = runtime.data.m_Duration;
        runtime.coolDownTimer = runtime.data.m_CoolDown;
        tags.addAll(runtime.data.tagsAddedOnActivate);
        // clean buffer on successful activation
        if (runtime.data.input == bufferedInput && runtime.data.input != AbilityInput.none)
        {
            bufferedInput = AbilityInput.none;
            bufferedPriority = -1;
            inputBufferTimer = 0;
        }

        runtime.data.onActivate(payload);

        return true;

    }

    /// <summary>
    /// Handles ability activation when an ability input is pressed.
    /// Iterates through the registered abilities and attempts to activate
    /// any ability assigned to the pressed input.
    /// </summary>
    /// <param name="input">The ability input that was pressed.</param>
    public void onInputPressed(AbilityInput input)
    {
        foreach (var ability in abilities)
        {
            if (ability.input == input && input != AbilityInput.none)
            {
                if(!tryActivate(ability.abilityName))
                {
                    if(ability.inputPriority >= bufferedPriority)
                    {
                        bufferedPriority = ability.inputPriority;
                        bufferedInput = input;
                        inputBufferTimer = inputBufferTime;
                    }
                }
            }
        }
    }
    /// <summary>
    /// Handles ability deactivation when an ability input is released.
    /// Iterates through the registered abilities and attempts to deactivate
    /// any ability assigned to the pressed input.
    /// </summary>
    /// <param name="input">The ability input that was released.</param>
    public void onInputReleased(AbilityInput input)
    {
        foreach (var ability in abilities)
        {
            if (ability.m_Duration == -1 && ability.input == input && input != AbilityInput.none)
            {
                tryDeactivate(ability.abilityName);
            }
        }
    }
    /// <summary>
    /// Method to deactivate all abilities specified in parameter
    /// call to deactivate an ability
    /// </summary>
    /// <param name="abilityName"></param>
    /// <returns>
    /// the outcome of the deactivation
    /// </returns>
    public bool tryDeactivate(string abilityName) {
        if (!runtimes.TryGetValue(abilityName, out var runtime)) return false;
        if (!runtime.isActive) return false;
        if(payload == null) return false;

        tags.removeAll(runtime.data.tagsAddedOnActivate);
        
        runtime.data.onDeactivate(payload);
        runtime.isActive = false;

        if(runtime.durationTimer > -1)
        runtime.durationTimer = 0;
        
        return true;
    }
}
