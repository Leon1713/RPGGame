using UnityEngine;

public class LavaGiveBurning : MonoBehaviour
{
    public float damage;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private void OnCollisionEnter(Collision collision)
    {
        if(collision.gameObject.TryGetComponent<TagSystem>(out var tags))
        {
            HealthComponent healthComp = tags.gameObject.GetComponent<HealthComponent>();
            if (!tags.has(GameplayTags.StatusEffect.burning))
            {
                tags.add(GameplayTags.StatusEffect.burning);
                healthComp.TakeDamage(new DamageData(damage));
            }
        }
    }
    private void OnCollisionStay(Collision collision)
    {

        if (collision.gameObject.TryGetComponent<TagSystem>(out var tags))
        {
            HealthComponent healthComp = tags.gameObject.GetComponent<HealthComponent>();
            if (!tags.has(GameplayTags.StatusEffect.burning))
            {
                tags.add(GameplayTags.StatusEffect.burning);
                healthComp.TakeDamage(new DamageData(damage));
            }
        }
    }
}
