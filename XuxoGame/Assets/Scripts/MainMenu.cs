using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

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

        foreach (Button button in FindObjectsByType<Button>(FindObjectsSortMode.None))
        {
            UiSound.Add(button);
        }

        AddSettingsButton();
    }

    // Between Play and Quit, with the same size and look as the other menus.
    private void AddSettingsButton()
    {
        if (quitButton == null)
        {
            Debug.LogError("MainMenu: drag QuitButton into the Quit Button field in the Inspector.");
            return;
        }

        RectTransform quit = (RectTransform)quitButton.transform;
        RectTransform rect = LevelMenu.NewRect("SettingsButton", quit.parent, quit.anchorMin, quit.anchorMax);
        rect.sizeDelta = quit.sizeDelta;
        rect.anchoredPosition = new Vector2(0f, quit.anchoredPosition.y);

        Image image = rect.gameObject.AddComponent<Image>();
        UiStyle.Skin(image, "button");
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(SettingsMenu.Open);
        UiSound.Add(button);
        LevelMenu.CreateLabel(LevelMenu.NewRect("Label", rect, Vector2.zero, Vector2.one), "Settings", 54f);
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