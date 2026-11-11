using UnityEngine;
using UnityEngine.UI;

public class DragonBoss : MonoBehaviour
{
    public float totalHealth = 100f;

    public Slider healthBar;

    public float baseDamage = 1;
    public float meleeDamageModifier = 3;
    public float rangedDamageModifier = 1;
    public float elementDamageModifier = 10;

    public SkinnedMeshRenderer meshRenderer;

    public Material[] phaseMaterials;

    public GameObject[] pillarLights;

    private float currentHealth;
    private int currentPhase = 0;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        currentHealth = totalHealth;
        healthBar.maxValue = totalHealth;
        healthBar.value = currentHealth;

        currentPhase = 0;
        meshRenderer.material = phaseMaterials[currentPhase];
        pillarLights[currentPhase].SetActive(true);
    }

    public void ApplyDamage(string element, bool isMelee)
    {
        Debug.Log(">> "+element);
        float appliedDamage = baseDamage;
        if(isMelee)
        {
            appliedDamage += meleeDamageModifier;
        }
        else
        {
            appliedDamage *= rangedDamageModifier;
        }


        if (element.Contains("fire") && currentPhase == 0)
        {
            appliedDamage += elementDamageModifier;
        }
        else if (element.Contains("frost") && currentPhase == 1)
        {
            appliedDamage += elementDamageModifier;
        }
        else if (element.Contains("thunder") && currentPhase == 2)
        {
            appliedDamage += elementDamageModifier;
        }
        
        currentHealth -= appliedDamage;
        healthBar.value = currentHealth;
    }
}
