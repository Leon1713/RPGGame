using System;
using UnityEngine;

public class HealthComponent : MonoBehaviour
{
    public event Action<float, float> OnHealthChanged;
    public float maxHealth = 100f;
    [SerializeField]
    private float currentHealth;

    public float CurrentHealth
    {
        get { return currentHealth; }
        set
        {
            OnHealthChanged?.Invoke(currentHealth, value);
            currentHealth = Mathf.Clamp(value, 0, maxHealth);
        }
    }

    void Start()
    {
        CurrentHealth = maxHealth;
    }
}
