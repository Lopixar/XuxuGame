using System.Collections.Generic;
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

    // Full towers saved at the end of a wave: their levels, by prefab name.
    private readonly Dictionary<string, List<int>> stored = new Dictionary<string, List<int>>();
    private bool previewFromReserve;

    // Set by WaveSpawner: between waves only stored towers can be placed, anywhere on the map.
    public bool ReserveOnly { get; set; }

    // Tutorial: when RequiredTower is not null, only that tower can go, and only on RequiredCell.
    public string RequiredTower { get; set; }
    public Vector3Int RequiredCell { get; set; }

    public void Store(Tower tower)
    {
        if (!stored.ContainsKey(tower.name))
        {
            stored[tower.name] = new List<int>();
        }

        stored[tower.name].Add(tower.Level);
        stored[tower.name].Sort();
    }

    public int GetStored(Tower tower)
    {
        return stored.TryGetValue(tower.name, out List<int> levels) ? levels.Count : 0;
    }

    // The highest level is placed first.
    public int GetStoredLevel(Tower tower)
    {
        return GetStored(tower) > 0 ? stored[tower.name][GetStored(tower) - 1] : 1;
    }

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
        if (GetStored(towerPrefab) > 0)
        {
            return true;
        }

        return !ReserveOnly && coinWallet != null && coinWallet.CanAfford(towerPrefab.GetCost());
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
            GameAudio.Play("invalid");
            ShowMessage(ReserveOnly ? "Only full towers can be placed now" : notEnoughCoinsMessage);
            return;
        }

        previewTower = Instantiate(towerPrefab, placedTowersParent);
        previewTower.name = towerPrefab.name;
        previewFromReserve = GetStored(towerPrefab) > 0;
        if (previewFromReserve)
        {
            previewTower.RestoreLevel(GetStoredLevel(towerPrefab));
        }
        previewTower.SetRangeVisible(true);
        GameAudio.Play("pick");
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
        previewIsValid = ReserveOnly
            ? mapGrid.IsAreaFree(previewStartCell, size, size)
            : mapGrid.IsAreaFreeGrass(previewStartCell, size, size);

        if (RequiredTower != null)
        {
            previewIsValid &= previewTower.name == RequiredTower && previewStartCell == RequiredCell;
        }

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
            GameAudio.Play("invalid");
            ShowMessage(RequiredTower != null ? "Sigue las instrucciones del tutorial"
                : ReserveOnly ? "That space is already taken" : invalidPlaceMessage);
            CancelPlacing();
            return;
        }

        // Stored towers are free and used first.
        if (previewFromReserve)
        {
            stored[previewTower.name].RemoveAt(stored[previewTower.name].Count - 1);
        }
        else if (ReserveOnly || !coinWallet.Spend(previewTower.GetCost()))
        {
            GameAudio.Play("invalid");
            ShowMessage(notEnoughCoinsMessage);
            CancelPlacing();
            return;
        }

        int size = previewTower.GetSize();
        mapGrid.OccupyArea(previewStartCell, size, size);
        previewTower.MarkAsPlaced(previewStartCell);
        GameAudio.Play("place");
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
