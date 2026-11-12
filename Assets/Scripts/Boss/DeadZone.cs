using UnityEngine;

public class DeadZone : MonoBehaviour
{
    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            BossGameManager.instance.player.SetActive(false);
            Cursor.lockState = CursorLockMode.None;
            BossGameManager.instance.gameOverPanel.SetActive(true);
        }

    }
}
