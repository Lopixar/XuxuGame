using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Sound settings window, built in code. Values are saved in PlayerPrefs.
public static class SettingsMenu
{
    private static GameObject window;

    public static void Open()
    {
        if (window != null)
        {
            return;
        }

        window = new GameObject("SettingsMenu", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = window.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;
        CanvasScaler scaler = window.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // Also blocks the buttons behind.
        Box("Shade", window.transform, Vector2.zero, Vector2.one, new Color(0f, 0f, 0f, 0.6f));
        RectTransform board = Box("Board", window.transform, new Vector2(0.22f, 0.12f), new Vector2(0.78f, 0.88f), Color.white);
        UiStyle.Skin(board.GetComponent<Image>(), "wood", 1f);

        Label(board, "SOUND SETTINGS", 0.05f, 0.82f, 0.95f, 0.96f, 72f);
        AddSlider(board, "General", 0.66f, GameAudio.Master, v => GameAudio.Master = v);
        AddSlider(board, "Music", 0.50f, GameAudio.Music, v => GameAudio.Music = v);
        AddSlider(board, "Effects", 0.34f, GameAudio.Effects, v =>
        {
            GameAudio.Effects = v;
            GameAudio.Play("coin", 1f, 0f, 0.2f);
        });

        TMP_Text mute = null;
        mute = AddButton(board, MuteLabel(), 0.12f, 0.46f, () =>
        {
            GameAudio.Muted = !GameAudio.Muted;
            mute.text = MuteLabel();
        });
        AddButton(board, "Close", 0.54f, 0.88f, () =>
        {
            PlayerPrefs.Save();
            UnityEngine.Object.Destroy(window);
            window = null;
        });
    }

    private static string MuteLabel()
    {
        return GameAudio.Muted ? "Sound: OFF" : "Sound: ON";
    }

    private static void AddSlider(RectTransform board, string title, float bottom, float value, Action<float> onChange)
    {
        Label(board, title, 0.06f, bottom, 0.28f, bottom + 0.12f, 44f);
        TMP_Text percent = Label(board, Percent(value), 0.8f, bottom, 0.95f, bottom + 0.12f, 40f);

        RectTransform root = Box("Slider", board, new Vector2(0.31f, bottom + 0.02f), new Vector2(0.77f, bottom + 0.1f), Color.clear);
        RectTransform back = Box("Back", root, new Vector2(0f, 0.3f), new Vector2(1f, 0.7f), UiStyle.Brown);
        RectTransform fill = Box("Fill", back, Vector2.zero, Vector2.one, new Color(1f, 0.72f, 0.27f));
        RectTransform area = LevelMenu.NewRect("HandleArea", root, Vector2.zero, Vector2.one);
        RectTransform handle = Box("Handle", area, Vector2.zero, Vector2.one, Color.white);
        handle.sizeDelta = new Vector2(56f, 0f);
        UiStyle.Skin(handle.GetComponent<Image>(), "button", 4f);

        Slider slider = root.gameObject.AddComponent<Slider>();
        slider.fillRect = fill;
        slider.handleRect = handle;
        slider.targetGraphic = handle.GetComponent<Image>();
        slider.value = value;
        slider.onValueChanged.AddListener(v =>
        {
            percent.text = Percent(v);
            onChange(v);
        });
    }

    private static string Percent(float value)
    {
        return Mathf.RoundToInt(value * 100f) + "%";
    }

    private static TMP_Text AddButton(RectTransform board, string label, float left, float right, Action onClick)
    {
        RectTransform rect = Box(label, board, new Vector2(left, 0.08f), new Vector2(right, 0.23f), Color.white);
        UiStyle.Skin(rect.GetComponent<Image>(), "button");
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = rect.GetComponent<Image>();
        button.onClick.AddListener(() => onClick());
        UiSound.Add(button);
        return LevelMenu.CreateLabel(LevelMenu.NewRect("Label", rect, Vector2.zero, Vector2.one), label, 40f);
    }

    private static TMP_Text Label(RectTransform board, string text, float left, float bottom, float right, float top, float size)
    {
        RectTransform rect = LevelMenu.NewRect("Text", board, new Vector2(left, bottom), new Vector2(right, top));
        return LevelMenu.CreateLabel(rect, text, size);
    }

    private static RectTransform Box(string name, Transform parent, Vector2 min, Vector2 max, Color color)
    {
        RectTransform rect = LevelMenu.NewRect(name, parent, min, max);
        rect.gameObject.AddComponent<Image>().color = color;
        return rect;
    }
}
