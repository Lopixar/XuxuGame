using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [SerializeField] private string gameSceneName = "GameScene";
    [SerializeField] private GameObject quitButton;

    private void Start()
    {
        // iOS apps are not supposed to close themselves, so the button is hidden there.
        if (quitButton != null && Application.platform == RuntimePlatform.IPhonePlayer)
        {
            quitButton.SetActive(false);
        }
    }

    public void Play()
    {
        SceneManager.LoadScene(gameSceneName);
    }

    public void Quit()
    {
#if UNITY_EDITOR
        // Application.Quit does nothing inside the editor, so stop Play mode instead.
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}