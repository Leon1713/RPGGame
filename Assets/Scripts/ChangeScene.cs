using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ChangeScene : MonoBehaviour
{
    public int scene;
    private void OnTriggerEnter(Collider other)
    {
        if(other.TryGetComponent<InputHandler>(out InputHandler input))
        {
            SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
        }
    }
}
