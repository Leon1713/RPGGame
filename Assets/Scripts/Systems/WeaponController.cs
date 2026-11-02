using UnityEngine;

public class WeaponController : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is create
    public string[] avaliableWeapons;
    public int currentWeaponIndex = 0;
    TagSystem tags;
    public void nextWeapon()
    {
        currentWeaponIndex++;
        if (currentWeaponIndex >= avaliableWeapons.Length)
        {
            currentWeaponIndex = 0;
        }

        if(!tags.has(avaliableWeapons[currentWeaponIndex]))
        {
            tags.add(avaliableWeapons[currentWeaponIndex]);
        }

        for(int i = 0; i < avaliableWeapons.Length; ++i)
        {
            if (i != currentWeaponIndex)
            {
                tags.removeStack(avaliableWeapons[i]);
            }
        }
    }

    private void Awake()
    {
        tags = GetComponent<TagSystem>();
        if (!tags.has(avaliableWeapons[currentWeaponIndex]))
        {
            tags.add(avaliableWeapons[currentWeaponIndex]);
        }
    }
}
