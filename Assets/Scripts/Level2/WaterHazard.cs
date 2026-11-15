using UnityEngine;

/// <summary>
/// Trigger volume under the lake. Player: takes damage and respawns at the last checkpoint.
/// Enemies: drown (lets players melt the ice under a Pigman with fire).
/// </summary>
[RequireComponent(typeof(Collider))]
public class WaterHazard : MonoBehaviour
{
    public float playerDamage = 15f;
    public bool drownsEnemies = true;

    void Reset() { GetComponent<Collider>().isTrigger = true; }

    void OnTriggerEnter(Collider other)
    {
        PlayerRespawn respawn = other.GetComponentInParent<PlayerRespawn>();
        if (respawn != null)
        {
            respawn.FellInWater(playerDamage);
            return;
        }

        if (drownsEnemies)
        {
            Level2EnemyAI ai = other.GetComponentInParent<Level2EnemyAI>();
            if (ai != null) ai.Drown();
            PigmanFSMController pigman = other.GetComponentInParent<PigmanFSMController>();
            if (pigman != null) pigman.Drown();
        }
    }
}
