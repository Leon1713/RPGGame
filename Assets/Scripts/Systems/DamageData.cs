using UnityEngine;

public struct DamageData
{
    public float amount;
    public string element; // e.g. GameplayTags.Element.fire
    public GameObject source;
    public DamageData(float amount, string element = GameplayTags.Element.none, GameObject source = null)
    {
        this.amount = amount;
        this.element = string.IsNullOrEmpty(element) ? GameplayTags.Element.none : element;
        this.source = source;
    }
}