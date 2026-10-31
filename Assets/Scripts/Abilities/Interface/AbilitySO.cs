using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// Base class for all abilities
/// Provide basic method to manage an ability lifecycle
/// </summary>
[CreateAssetMenu(fileName = "AbilitySO", menuName = "Scriptable Objects/AbilitySO")]
public class AbilitySO : ScriptableObject
{
    [Header("Ability Name")]
    public string abilityName;

    [Header("Ability Tag Configuration")]
    public List<string> tagsAddedOnActivate; // tags that will be added on ability activation
    public List<string> requiredTags; // tags that must be present for ability to activate
    public List<string> interuptIfPresentTags; // tags that will cancel the ability if added
    public List<string> blockingTags; // tags that must not be present to activate ability

    [Header("Ability Time Configuration")]
    public float m_CoolDown;
    public float m_Duration;

    [Header("Input Configuration")]
    public AbilityInput input;
    public float inputBufferTime;
    public int inputPriority;

    public virtual void onActivate(AbilityPayload payload) { } // when the ability just start
    public virtual void onTick(AbilityPayload payload, float dt)
    {

    } // runs every frame
    public virtual void onPhysicsTick(AbilityPayload payload, float fixedDt) { } // runs in fixedUpdate
    public virtual void onDeactivate(AbilityPayload payload) { } // run everytime ability ends or cancelled

    public bool canActivate(TagSystem tags)
    {
        if (!tags.hasAll(requiredTags) || tags.hasAny(blockingTags) || tags.hasAny(interuptIfPresentTags))
        {
            return false;
        }
        return true;
    }
    public bool canInterupt(TagSystem tags)
    {
        if (interuptIfPresentTags.Count > 0)
            return tags.hasAll(interuptIfPresentTags);
        else
            return false;
    }
}
