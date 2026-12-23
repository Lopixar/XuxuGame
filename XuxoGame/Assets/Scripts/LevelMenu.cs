using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Level selector and end-of-level screen, built in code. Progress is saved in PlayerPrefs.
public class LevelMenu : MonoBehaviour
{
    private const string UnlockedKey = "UnlockedLevel";
    private const string BestKey = "BestScore_";

    // Kept while the scene reloads. -1 means "show the selector".
    private static int selectedLevel = -1;

    private List<WaveConfig> levels;
    private Action<WaveConfig, int> startLevel;
    private Transform panel;
    private Action startTutorial;
    private const int TutorialSelection = -2;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSelection()
    {
        selectedLevel = -1;
    }

    public void Open(WaveConfig firstLevel, Action<WaveConfig, int> onStart, Action onTutorial)
    {
        startLevel = onStart;
        startTutorial = onTutorial;

        // Level 1 is the spawner's config; the rest are in Assets/Resources/Levels.
        levels = new List<WaveConfig> { firstLevel };
        WaveConfig[] extra = Resources.LoadAll<WaveConfig>("Levels");
        Array.Sort(extra, (a, b) => string.CompareOrdinal(a.name, b.name));
        levels.AddRange(extra);

        if (selectedLevel == TutorialSelection)
        {
            startTutorial();
        }
        else if (selectedLevel >= 0 && selectedLevel < levels.Count)
        {
            Play(selectedLevel);
        }
        else
        {
            ShowSelector();
        }
    }

    public void ShowResult(bool won, int coins, int kills, int livesLost, int score)
    {
        int level = selectedLevel;

        if (won)
        {
            PlayerPrefs.SetInt(UnlockedKey, Mathf.Max(PlayerPrefs.GetInt(UnlockedKey, 0), level + 1));
            PlayerPrefs.SetInt(BestKey + level, Mathf.Max(PlayerPrefs.GetInt(BestKey + level, 0), score));
            PlayerPrefs.Save();
        }

        NewPanel();
        AddText(won ? "LEVEL " + (level + 1) + " COMPLETE" : "DEFEAT", 0.82f, 110f);

        RectTransform card = NewRect("Card", panel, new Vector2(0.31f, 0.37f), new Vector2(0.69f, 0.73f));
        UiStyle.Skin(card.gameObject.AddComponent<Image>(), "panel");
        TMP_Text stats = AddText("Coins earned: " + coins + "\nEnemies eliminated: " + kills
            + "\nLives lost: " + livesLost + "\n\nSCORE: " + score, 0.55f, 42f);
        UiStyle.Body(stats);

        // All in one row. Without a next level, the other two stay centered.
        bool hasNext = won && level + 1 < levels.Count;
        AddButton("Retry", hasNext ? 0.22f : 0.35f, 0.21f, true, () => Reload(level));
        AddButton("Levels", hasNext ? 0.5f : 0.65f, 0.21f, true, () => Reload(-1));
        if (hasNext)
        {
            AddButton("Next level", 0.78f, 0.21f, true, () => Reload(level + 1));
        }
    }

    private void ShowSelector()
    {
        GameAudio.PlayMusic("music_menu");
        NewPanel();
        AddText("SELECT LEVEL", 0.85f, 110f);
        int unlocked = PlayerPrefs.GetInt(UnlockedKey, 0);

        for (int i = 0; i < levels.Count; i++)
        {
            int level = i;
            bool open = i <= unlocked;
            string label = "Level " + (i + 1) + "\n<size=60%>"
                + (open ? levels[i].waves.Count + " waves - Best: " + PlayerPrefs.GetInt(BestKey + i, 0) : "Locked");
            float x = 0.2f + 0.3f * (i % 3);
            float y = 0.62f - 0.22f * (i / 3);
            AddButton(label, x, y, open, () => Play(level));
        }

        AddButton("TUTORIAL", 0.2f, 0.17f, true, () =>
        {
            selectedLevel = TutorialSelection;
            Destroy(panel.gameObject);
            startTutorial();
        });
        AddButton("Main menu", 0.5f, 0.17f, true, () => SceneManager.LoadScene("MainMenu"));
        AddButton("Reset progress", 0.8f, 0.17f, true, () =>
        {
            PlayerPrefs.DeleteKey(UnlockedKey);
            for (int i = 0; i < levels.Count; i++)
            {
                PlayerPrefs.DeleteKey(BestKey + i);
            }
            ShowSelector();
        });
    }

    private void Play(int level)
    {
        selectedLevel = level;
        if (panel != null)
        {
            Destroy(panel.gameObject);
        }
        startLevel(levels[level], level);
    }

    // Forgets the level, so that Play shows the selector again.
    public static void ExitToMainMenu()
    {
        selectedLevel = -1;
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    public static void Reload(int level)
    {
        selectedLevel = level;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // A full-screen canvas that also blocks the shop behind it.
    private void NewPanel()
    {
        if (panel != null)
        {
            Destroy(panel.gameObject);
        }

        GameObject go = new GameObject("LevelMenu", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        panel = go.transform;

        RectTransform back = NewRect("Background", panel, Vector2.zero, Vector2.one);
        Image picture = back.gameObject.AddComponent<Image>();
        picture.sprite = UiStyle.Load("menu_bg");
        AspectRatioFitter fitter = back.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio = 16f / 9f;

        // Darkens the picture so the texts and buttons stand out.
        RectTransform shade = NewRect("Shade", panel, Vector2.zero, Vector2.one);
        shade.gameObject.AddComponent<Image>().color = new Color(0.16f, 0.06f, 0.02f, 0.4f);

        // Wooden board that holds the texts and buttons.
        RectTransform board = NewRect("Board", panel, new Vector2(0.05f, 0.04f), new Vector2(0.95f, 0.96f));
        Image wood = board.gameObject.AddComponent<Image>();
        UiStyle.Skin(wood, "wood", 1f);
        wood.color = new Color(1f, 1f, 1f, 0.95f);
    }

    private TMP_Text AddText(string content, float y, float fontSize)
    {
        RectTransform rect = NewRect("Text", panel, new Vector2(0.1f, y - 0.15f), new Vector2(0.9f, y + 0.15f));
        return CreateLabel(rect, content, fontSize);
    }

    private void AddButton(string label, float x, float y, bool interactable, Action onClick)
    {
        RectTransform rect = NewRect("Button", panel, new Vector2(x - 0.12f, y - 0.07f), new Vector2(x + 0.12f, y + 0.07f));
        Image image = rect.gameObject.AddComponent<Image>();
        UiStyle.Skin(image, interactable ? "button" : "disabled");

        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.interactable = interactable;
        // The "disabled" picture is already grey.
        ColorBlock colors = button.colors;
        colors.disabledColor = Color.white;
        button.colors = colors;
        button.onClick.AddListener(() => onClick());
        UiSound.Add(button);

        CreateLabel(NewRect("Label", rect, Vector2.zero, Vector2.one), label, 40f);
    }

    public static TMP_Text CreateLabel(RectTransform rect, string content, float fontSize)
    {
        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.text = content;
        text.fontSize = fontSize;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        UiStyle.Title(text);
        return text;
    }

    public static RectTransform NewRect(string name, Transform parent, Vector2 min, Vector2 max)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return rect;
    }
}
