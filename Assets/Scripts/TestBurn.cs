using UnityEngine;

public class TestBurn : MonoBehaviour
{
    public TagSystem tagSystem;
    private void Start()
    {
        tagSystem.add(GameplayTags.StatusEffect.burning);
    }
}
