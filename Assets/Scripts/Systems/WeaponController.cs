using System.Linq;
using UnityEngine;

public class WeaponController : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is create
    public string[] avaliableWeapons;
    public int currentWeaponIndex = 0;

    public GameObject[] weaponRef;
    TagSystem tags;

    public void addWeapon(string weaponTags)
    {
        avaliableWeapons.Append(weaponTags);
    }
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
                weaponRef[i].SetActive(false);
            }
            else
            {
                weaponRef[i].SetActive(true);
            }
        }
    }

    private void Awake()
    {
        tags = GetComponent<TagSystem>();
        if (!tags.has(avaliableWeapons[currentWeaponIndex]))
        {
            tags.add(avaliableWeapons[currentWeaponIndex]);
            setWeaponInactive();
            weaponRef[currentWeaponIndex].SetActive(true);
        }
    }

    private void Update()
    { 
    }

    void setWeaponInactive()
    {
        foreach(GameObject go in weaponRef)
        {
            go.SetActive(false);
        }
    }
    
}
