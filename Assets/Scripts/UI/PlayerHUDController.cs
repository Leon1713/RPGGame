using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Controls the high-resolution Player HUD:
/// - Smooth lerping health bar with damage-ghost lag effect.
/// - Active element badge (None, Fire, Frost, Thunder).
/// - Current weapon mode badge (Melee vs Ranged).
/// </summary>
public class PlayerHUDController : MonoBehaviour
{
    public enum ElementType { None, Fire, Frost, Thunder }
    public enum WeaponMode { Melee, Range };

    public GameObject[] hearts;
    public TagSystem playerTags;
    public HealthComponent playerHealthComponent;

    public float lerpAmt;

    public void UpdateHealthFill()
    {
        float maxPerHeartFill = playerHealthComponent.MaxHealth / hearts.Length;
        // outer heart should go
       for(int i = 0; i < hearts.Length; ++i)
       {
            float heartsFill = (playerHealthComponent.CurrentHealth - maxPerHeartFill * i)/ maxPerHeartFill;
            hearts[i].transform.GetChild(3).GetComponent<Image>().fillAmount = heartsFill;
            hearts[i].transform.GetChild(2).GetComponent<Image>().fillAmount = Mathf.Lerp(hearts[i].transform.GetChild(2).GetComponent<Image>().fillAmount, heartsFill, lerpAmt * Time.deltaTime);

       }

    }

    private void Update()
    {
        UpdateHealthFill();
    }
}
