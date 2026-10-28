using UnityEngine;

public class abilityPayload
{
    GameObject entity;
    LocomotionController motor;
    TagSystem tags;
    public abilityPayload(GameObject entity, LocomotionController motor, TagSystem tags)
    {
        this.entity = entity;
        this.motor = motor;
        this.tags = tags;
    }
}