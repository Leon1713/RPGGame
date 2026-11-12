using UnityEngine;
using UnityEngine.SceneManagement;

public class BossGameManager : MonoBehaviour
{
    public static BossGameManager instance;

    public GameObject gameOverPanel;
    public GameObject winPanel;

    public GameObject player;
    HealthComponent playerHealth;

    bool isGameOver;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        instance = this;
        playerHealth = player.GetComponent<HealthComponent>();
    }

    void Update()
    {
        if (playerHealth.CurrentHealth <= 0 && !isGameOver)
        {
            GameOver();
        }

    }

    public void GameWin()
    {
        isGameOver = true;
        player.SetActive(false);
        Cursor.lockState = CursorLockMode.None;
        winPanel.SetActive(true);
    }

    public void GameOver()
    {
        isGameOver = true;
        player.SetActive(false);
        Cursor.lockState = CursorLockMode.None;
        gameOverPanel.SetActive(true);
    }

    public void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
