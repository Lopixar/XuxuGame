using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Builds its own canvas at the top of the screen, so nothing has to be wired in the Inspector.
public class WaveHud : MonoBehaviour
{
    private TMP_Text waveText;
    private TMP_Text waveTimeText;
    private TMP_Text breakText;
    private TMP_Text scoreText;

    private void Awake()
    {
        GameObject canvasObject = new GameObject("WaveHud", typeof(Canvas), typeof(CanvasScaler));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        CreatePlaque(canvas.transform, 0.01f, 0.26f);
        CreatePlaque(canvas.transform, 0.34f, 0.66f);
        CreatePlaque(canvas.transform, 0.76f, 0.99f);
        waveText = CreateText(canvas.transform, 0.02f, 0.25f);
        waveTimeText = CreateText(canvas.transform, 0.3f, 0.7f);
        breakText = CreateText(canvas.transform, 0.3f, 0.7f);
        scoreText = CreateText(canvas.transform, 0.75f, 0.98f);
    }

    public void Show(string wave, string waveTime, string breakTime)
    {
        waveText.text = wave;
        waveTimeText.text = waveTime;
        breakText.text = breakTime;
    }

    public void ShowScore(int score)
    {
        scoreText.text = "Score: " + score;
    }

    private static void CreatePlaque(Transform parent, float left, float right)
    {
        RectTransform rect = LevelMenu.NewRect("Plaque", parent, new Vector2(left, 0.915f), new Vector2(right, 0.995f));
        Image image = rect.gameObject.AddComponent<Image>();
        UiStyle.Skin(image, "wood", 2.4f);
        image.raycastTarget = false;
    }

    private static TMP_Text CreateText(Transform parent, float left, float right)
    {
        GameObject go = new GameObject("Text", typeof(RectTransform));
        go.transform.SetParent(parent, false);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(left, 0.92f);
        rect.anchorMax = new Vector2(right, 0.99f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
        text.fontSize = 42f;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        UiStyle.Title(text);
        UiStyle.Fit(text, 42f);
        return text;
    }
}
