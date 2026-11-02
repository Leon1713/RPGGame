using UnityEngine;

public class AbilityPayload
{
    public GameObject Entity { get; }
    public Transform Transform => Entity.transform;
    // Direct access to core systems
    public TagSystem Tags { get; }
    // Cached lookups so you only GetComponent once when an ability asks for it
    private LocomotionController _motor;
    public LocomotionController Motor => _motor ??= Entity.GetComponent<LocomotionController>();
    private Animator _animator;
    public Animator Animator => _animator ??= Entity.GetComponentInChildren<Animator>();
    private CombatAnimationRelay _animRelay;
    public CombatAnimationRelay AnimRelay => _animRelay ??= Entity.GetComponentInChildren<CombatAnimationRelay>();
    private HealthComponent _health;
    public HealthComponent Health => _health ??= Entity.GetComponent<HealthComponent>();
    // Generic fallback for any special or future components
    public T GetComponent<T>() where T : Component => Entity.GetComponent<T>();
    public bool TryGetComponent<T>(out T component) where T : Component => Entity.TryGetComponent(out component);
    public AbilityPayload(GameObject entity, TagSystem tags = null)
    {
        Entity = entity;
        Tags = tags != null ? tags : entity.GetComponent<TagSystem>();
    }
}
