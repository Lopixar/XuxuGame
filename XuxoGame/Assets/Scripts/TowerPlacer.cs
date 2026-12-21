using UnityEngine;

public class TowerPlacer : MonoBehaviour
{
    [SerializeField] private MapGrid mapGrid;
    [SerializeField] private CoinWallet coinWallet;
    [SerializeField] private Camera worldCamera;
    [SerializeField] private PlayerMessage playerMessage;
    [SerializeField] private Transform placedTowersParent;
    [SerializeField] private Color validRangeColor = new Color(1f, 1f, 1f, 0.25f);
    [SerializeField] private Color invalidRangeColor = new Color(1f, 0f, 0f, 0.35f);
    [SerializeField] private string invalidPlaceMessage = "Towers can only be placed on free grass";
    [SerializeField] private string notEnoughCoinsMessage = "Not enough coins";

    private Tower previewTower;
    private Vector3Int previewStartCell;
    private bool previewIsValid;

    private void Start()
    {
        if (mapGrid == null)
        {
            Debug.LogError("TowerPlacer: drag the Grid object (with MapGrid) into the Map Grid field in the Inspector.");
        }

        if (coinWallet == null)
        {
            Debug.LogError("TowerPlacer: drag GameManager (with CoinWallet) into the Coin Wallet field in the Inspector.");
        }

        if (worldCamera == null)
        {
            Debug.LogError("TowerPlacer: drag Main Camera into the World Camera field in the Inspector.");
        }

        if (playerMessage == null)
        {
            Debug.LogError("TowerPlacer: drag the object with PlayerMessage into the Player Message field in the Inspector.");
        }
    }

    public bool CanAfford(Tower towerPrefab)
    {
        return coinWallet != null && coinWallet.CanAfford(towerPrefab.GetCost());
    }

    public bool IsPlacing()
    {
        return previewTower != null;
    }

    public void StartPlacing(Tower towerPrefab, Vector2 screenPosition)
    {
        if (IsPlacing() || mapGrid == null || worldCamera == null)
        {
            return;
        }

        if (!CanAfford(towerPrefab))
        {
            ShowMessage(notEnoughCoinsMessage);
            return;
        }

        previewTower = Instantiate(towerPrefab, placedTowersParent);
        previewTower.name = towerPrefab.name;
        previewTower.SetRangeVisible(true);
        MovePreview(screenPosition);
    }

    public void MovePreview(Vector2 screenPosition)
    {
        if (!IsPlacing())
        {
            return;
        }

        int size = previewTower.GetSize();
        Vector3 pointerWorld = ScreenToWorld(screenPosition);

        previewStartCell = mapGrid.GetAreaStartCell(pointerWorld, size, size);
        previewTower.transform.position = mapGrid.GetAreaCenter(previewStartCell, size, size);
        previewIsValid = mapGrid.IsAreaFreeGrass(previewStartCell, size, size);

        if (previewIsValid)
        {
            previewTower.SetRangeColor(validRangeColor);
        }
        else
        {
            previewTower.SetRangeColor(invalidRangeColor);
        }
    }

    public void FinishPlacing(Vector2 screenPosition)
    {
        if (!IsPlacing())
        {
            return;
        }

        MovePreview(screenPosition);

        if (!previewIsValid)
        {
            ShowMessage(invalidPlaceMessage);
            CancelPlacing();
            return;
        }

        if (!coinWallet.Spend(previewTower.GetCost()))
        {
            ShowMessage(notEnoughCoinsMessage);
            CancelPlacing();
            return;
        }

        int size = previewTower.GetSize();
        mapGrid.OccupyArea(previewStartCell, size, size);
        previewTower.MarkAsPlaced();
        previewTower = null;
    }

    public void CancelPlacing()
    {
        if (!IsPlacing())
        {
            return;
        }

        Destroy(previewTower.gameObject);
        previewTower = null;
    }

    private Vector3 ScreenToWorld(Vector2 screenPosition)
    {
        Vector3 worldPosition = worldCamera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, 0f));
        worldPosition.z = 0f;
        return worldPosition;
    }

    private void ShowMessage(string message)
    {
        if (playerMessage != null)
        {
            playerMessage.Show(message);
        }
    }
}
