using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public class ShopButton : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [SerializeField] private Tower towerPrefab;
    [SerializeField] private TowerPlacer towerPlacer;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text costText;
    [SerializeField] [Range(0f, 1f)] private float disabledAlpha = 0.4f;

    private CanvasGroup canvasGroup;

    public Tower TowerPrefab => towerPrefab;

    private void Start()
    {
        canvasGroup = GetComponent<CanvasGroup>();

        if (towerPrefab == null)
        {
            Debug.LogError(name + ": drag a tower prefab (Assets/Prefabs) into the Tower Prefab field in the Inspector.");
            return;
        }

        if (towerPlacer == null)
        {
            Debug.LogError(name + ": drag GameManager (with TowerPlacer) into the Tower Placer field in the Inspector.");
        }

        ApplyStyle();
        ShowTowerInfo();
    }

    private void Update()
    {
        if (towerPrefab == null || towerPlacer == null)
        {
            return;
        }

        if (costText != null)
        {
            int stored = towerPlacer.GetStored(towerPrefab);
            if (stored > 0)
            {
                costText.text = "FREE x" + stored + " Lv" + towerPlacer.GetStoredLevel(towerPrefab);
            }
            else
            {
                costText.text = towerPlacer.ReserveOnly ? "-" : towerPrefab.GetCost().ToString();
            }
        }

        if (towerPlacer.CanAfford(towerPrefab))
        {
            canvasGroup.alpha = 1f;
        }
        else
        {
            canvasGroup.alpha = disabledAlpha;
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (towerPrefab == null || towerPlacer == null)
        {
            return;
        }

        towerPlacer.StartPlacing(towerPrefab, eventData.position);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (towerPlacer == null)
        {
            return;
        }

        towerPlacer.MovePreview(eventData.position);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (towerPlacer == null)
        {
            return;
        }

        towerPlacer.FinishPlacing(eventData.position);
    }

    // Cream card with the drawing of the tower instead of a colored square.
    private void ApplyStyle()
    {
        UiStyle.Skin(GetComponent<Image>(), "panel", 2.6f);

        Transform icon = transform.Find("Icon");
        if (icon != null)
        {
            Image image = icon.GetComponent<Image>();
            image.sprite = Portrait(towerPrefab);
            image.color = Color.white;
            image.preserveAspect = true;
            Place(icon, 0.1f, 0.45f, 0.9f, 0.93f);
        }

        if (nameText != null)
        {
            UiStyle.Body(nameText);
            UiStyle.Fit(nameText, 34f);
            Place(nameText.transform, 0f, 0.27f, 1f, 0.45f);
        }

        if (costText != null)
        {
            UiStyle.Title(costText);
            UiStyle.Fit(costText, 36f);
            Place(costText.transform, 0.05f, 0.07f, 0.95f, 0.27f);
        }
    }

    public static Sprite Portrait(Tower tower)
    {
        return UiStyle.Load("portrait_" + tower.GetComponent<CharacterAnimator>().Character);
    }

    private static void Place(Transform target, float left, float bottom, float right, float top)
    {
        RectTransform rect = (RectTransform)target;
        rect.anchorMin = new Vector2(left, bottom);
        rect.anchorMax = new Vector2(right, top);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private void ShowTowerInfo()
    {
        if (nameText != null)
        {
            nameText.text = towerPrefab.GetDisplayName();
        }

        if (costText == null)
        {
            Debug.LogError(name + ": drag the cost text (TextMeshPro) into the Cost Text field in the Inspector.");
            return;
        }

        costText.text = towerPrefab.GetCost().ToString();
    }
}
