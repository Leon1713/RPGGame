using UnityEngine;
using UnityEngine.AI;

public class PigmanSpawner : MonoBehaviour
{
    [SerializeField] GameObject pigmanPrefab;
    [SerializeField] Transform spawnPoint;   // empty object placed on the path
    [SerializeField] Transform player;
    [SerializeField] Transform[] waypoints;  // points along the path

    void Start()
    {
        if (!NavMesh.SamplePosition(spawnPoint.position, out var hit, 3f, NavMesh.AllAreas))
        {
            Debug.LogWarning("Spawn point is not near the NavMesh. Rebake or move it.");
            return;
        }
        var pig = Instantiate(pigmanPrefab, hit.position, spawnPoint.rotation);
        pig.GetComponent<PigmanAI>().Init(player, waypoints);
    }
}