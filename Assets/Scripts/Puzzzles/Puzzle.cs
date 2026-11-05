using UnityEngine;

public abstract class Puzzle : MonoBehaviour, IDamageable
{
    public abstract void OnDamaged(DamageData data);

    public virtual void TakeDamage(DamageData damage)
    {
        OnDamaged(damage);
    }
}
