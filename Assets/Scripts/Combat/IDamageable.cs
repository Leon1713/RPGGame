/// <summary>
/// Interface for gameplay objects (entities with HealthComponent, interactive Puzzles, etc.)
/// that can receive damage and elemental hits.
/// </summary>
public interface IDamageable
{
    void TakeDamage(DamageData damage);
}
