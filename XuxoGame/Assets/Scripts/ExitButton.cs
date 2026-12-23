using System;
using UnityEngine;
using UnityEngine.UI;

// "Exit" button shown during a level (and the tutorial). Pauses and asks before leaving.
public class ExitButton : MonoBehaviour
{
    private Transform canvas;
    private GameObject dialog;
    private float previousTimeScale = 1f;

    private void Awake()
    {
        GameObject go = new GameObject("ExitUi", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas root = go.GetComponent<Canvas>();
        root.renderMode = RenderMode.ScreenSpaceOverlay;
        // Above the tutorial, below the end-of-level screen.
        root.sortingOrder = 40;
        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvas = go.transform;

        // In the gap between the wave sign and the score sign.
        AddButton(canvas, "Exit", new Vector2(0.675f, 0.918f), new Vector2(0.748f, 0.992f), "button", Ask);
    }

    private void Ask()
    {
        if (dialog != null)
        {
            return;
        }

        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;

        RectTransform shade = LevelMenu.NewRect("Dialog", canvas, Vector2.zero, Vector2.one);
        shade.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);
        dialog = shade.gameObject;

        RectTransform board = LevelMenu.NewRect("Board", shade, new Vector2(0.3f, 0.34f), new Vector2(0.7f, 0.66f));
        UiStyle.Skin(board.gameObject.AddComponent<Image>(), "wood", 1f);
        LevelMenu.CreateLabel(LevelMenu.NewRect("Text", board, new Vector2(0.05f, 0.45f), new Vector2(0.95f, 0.92f)),
            "Exit to main menu?\n<size=60%>This level's progress will be lost", 54f);

        AddButton(board, "Keep playing", new Vector2(0.08f, 0.12f), new Vector2(0.48f, 0.4f), "button", () =>
        {
            Time.timeScale = previousTimeScale;
            Destroy(dialog);
            dialog = null;
        });
        AddButton(board, "Exit", new Vector2(0.52f, 0.12f), new Vector2(0.92f, 0.4f), "button", LevelMenu.ExitToMainMenu);
    }

    private static void AddButton(Transform parent, string label, Vector2 min, Vector2 max, string skin, Action onClick)
    {
        RectTransform rect = LevelMenu.NewRect(label, parent, min, max);
        Image image = rect.gameObject.AddComponent<Image>();
        UiStyle.Skin(image, skin, 2.4f);
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() => onClick());
        UiSound.Add(button);
        LevelMenu.CreateLabel(LevelMenu.NewRect("Label", rect, Vector2.zero, Vector2.one), label, 36f);
    }
}
