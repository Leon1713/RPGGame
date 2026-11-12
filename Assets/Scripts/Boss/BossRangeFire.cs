using UnityEngine;

public class BossRangeFire : MonoBehaviour
{
    public DragonBoss dragonBoss;

    void OnTriggerEnter(Collider other)
    {
        if(other.CompareTag("Player"))
        {
            dragonBoss.TryRangeDamage();
        }
    }
}
