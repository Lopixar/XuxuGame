using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Click a tower that shows the arrow to open its upgrade panel.
public class TowerUpgrader : MonoBehaviour
{
    private CoinWallet wallet;
    private Tower selected;
    private GameObject panel;
    private Button upgradeButton;
    private TMP_Text upgradeLabel;

    private void Start()
    {
        wallet = GetComponent<CoinWallet>();

        panel = new GameObject("UpgradePanel", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = panel.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        CanvasScaler scaler = panel.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        upgradeButton = CreateButton(0.3f, 0.6f, "button", out upgradeLabel);
        upgradeButton.onClick.AddListener(() =>
        {
            if (selected != null && selected.Upgrade(wallet))
            {
                Select(null);
            }
        });

        Button close = CreateButton(0.62f, 0.7f, "wood", out TMP_Text closeLabel);
        closeLabel.text = "Close";
        close.onClick.AddListener(() => Select(null));
        panel.SetActive(false);
    }

    private void Update()
    {
        if (Pointer.current != null && Pointer.current.press.wasPressedThisFrame
            && (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
        {
            Select(TowerAt(Camera.main.ScreenToWorldPoint(Pointer.current.position.ReadValue())));
        }

        // The tower may have been stored, destroyed or turned into an enemy.
        if (selected == null || !selected.CanUpgrade())
        {
            Select(null);
            return;
        }

        upgradeLabel.text = "Upgrade to Lv" + (selected.Level + 1) + " - " + selected.UpgradeCost
            + " coins\n<size=60%>Empties its fullness: refill it before the wave ends";
        upgradeButton.interactable = wallet.CanAfford(selected.UpgradeCost);
    }

    private static Tower TowerAt(Vector3 point)
    {
        foreach (Tower tower in Tower.Placed)
        {
            Vector3 offset = point - tower.transform.position;
            float half = tower.GetSize() * 0.5f;

            // The clickable area includes the arrow above the tower.
            if (tower.CanUpgrade() && Mathf.Abs(offset.x) <= half && offset.y >= -half && offset.y <= half + 0.6f)
            {
                return tower;
            }
        }

        return null;
    }

    private void Select(Tower tower)
    {
        if (selected != null && selected.IsPlaced())
        {
            selected.SetRangeVisible(false);
        }

        if (tower != null && tower != selected)
        {
            GameAudio.Play("ui_open");
        }

        selected = tower;
        panel.SetActive(tower != null);

        if (tower != null)
        {
            tower.SetRangeVisible(true);
        }
    }

    private Button CreateButton(float left, float right, string skin, out TMP_Text label)
    {
        RectTransform rect = LevelMenu.NewRect("Button", panel.transform, new Vector2(left, 0.22f), new Vector2(right, 0.34f));
        Image image = rect.gameObject.AddComponent<Image>();
        UiStyle.Skin(image, skin, 2f);
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        UiSound.Add(button);

        RectTransform labelRect = LevelMenu.NewRect("Label", rect, Vector2.zero, Vector2.one);
        LevelMenu.CreateLabel(labelRect, "", 36f);
        label = labelRect.GetComponent<TMP_Text>();
        return button;
    }
}
