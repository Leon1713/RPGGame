using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Loads the next level when the player walks in (optionally only once a condition is solved).</summary>
[RequireComponent(typeof(Collider))]
public class LevelExit : MonoBehaviour
{
    [Tooltip("Scene to load. Empty = next scene in Build Settings")]
    public string sceneName = "Level3";
    [Tooltip("Optional: Brazier / PuzzleGate / EnemyGroup that must be solved first")]
    public MonoBehaviour requiredCondition;
    public string lockedMessage = "Something still blocks the way...";
    public string exitMessage = "Level 2 complete!";
    public float delay = 1.5f;
    bool leaving;

    void Reset() { GetComponent<Collider>().isTrigger = true; }

    void OnTriggerEnter(Collider other)
    {
        if (leaving || other.GetComponentInParent<PlayerRespawn>() == null && other.GetComponentInParent<InputBroker>() == null) return;

        IPuzzleCondition c = requiredCondition as IPuzzleCondition;
        if (c != null && !c.IsSolved)
        {
            Level2HUD.Show(lockedMessage, 2f);
            return;
        }
        leaving = true;
        Level2HUD.Show(exitMessage, delay);
        StartCoroutine(Load());
    }

    IEnumerator Load()
    {
        yield return new WaitForSeconds(delay);
        if (!string.IsNullOrEmpty(sceneName)) SceneManager.LoadScene(sceneName);
        else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
    }
}
