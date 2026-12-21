using UnityEngine;
using UnityEngine.Tilemaps;

public class MapGrid : MonoBehaviour
{
    [SerializeField] private Tilemap tilemap;
    [SerializeField] private TileBase grassTile;
    [SerializeField] private TileBase roadTile;
    [SerializeField] private PlayerBase playerBase;

    private BoundsInt mapBounds;
    private bool[,] occupiedCells;

    private void Awake()
    {
        if (tilemap == null)
        {
            Debug.LogError("MapGrid: drag MapTilemap into the Tilemap field in the Inspector.");
            return;
        }

        if (grassTile == null || roadTile == null)
        {
            Debug.LogError("MapGrid: drag GrassTile and RoadTile (from Assets/Tiles) into the Grass Tile and Road Tile fields in the Inspector.");
        }

        tilemap.CompressBounds();
        mapBounds = tilemap.cellBounds;
        occupiedCells = new bool[mapBounds.size.x, mapBounds.size.y];
    }

    private void Start()
    {
        OccupyPlayerBaseCells();
    }

    public Vector3Int GetAreaStartCell(Vector3 worldPoint, int width, int height)
    {
        Vector3 cellSize = tilemap.layoutGrid.cellSize;
        Vector3 offset = new Vector3((width - 1) * 0.5f * cellSize.x, (height - 1) * 0.5f * cellSize.y, 0f);
        return tilemap.WorldToCell(worldPoint - offset);
    }

    public Vector3 GetAreaCenter(Vector3Int startCell, int width, int height)
    {
        Vector3 cellSize = tilemap.layoutGrid.cellSize;
        Vector3 corner = tilemap.CellToWorld(startCell);
        return corner + new Vector3(width * 0.5f * cellSize.x, height * 0.5f * cellSize.y, 0f);
    }

    public bool IsInsideMap(Vector3Int cell)
    {
        return cell.x >= mapBounds.xMin && cell.x < mapBounds.xMax
            && cell.y >= mapBounds.yMin && cell.y < mapBounds.yMax;
    }

    public bool IsGrass(Vector3Int cell)
    {
        return IsInsideMap(cell) && tilemap.GetTile(cell) == grassTile;
    }

    public bool IsRoad(Vector3Int cell)
    {
        return IsInsideMap(cell) && tilemap.GetTile(cell) == roadTile;
    }

    public bool IsOccupied(Vector3Int cell)
    {
        if (!IsInsideMap(cell))
        {
            return false;
        }

        return occupiedCells[cell.x - mapBounds.xMin, cell.y - mapBounds.yMin];
    }

    public bool IsAreaFreeGrass(Vector3Int startCell, int width, int height)
    {
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Vector3Int cell = new Vector3Int(startCell.x + x, startCell.y + y, 0);
                if (!IsGrass(cell) || IsOccupied(cell))
                {
                    return false;
                }
            }
        }

        return true;
    }

    public void OccupyArea(Vector3Int startCell, int width, int height)
    {
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Vector3Int cell = new Vector3Int(startCell.x + x, startCell.y + y, 0);
                if (IsInsideMap(cell))
                {
                    occupiedCells[cell.x - mapBounds.xMin, cell.y - mapBounds.yMin] = true;
                }
            }
        }
    }

    private void OccupyPlayerBaseCells()
    {
        if (playerBase == null)
        {
            Debug.LogError("MapGrid: drag PlayerBase from the Hierarchy into the Player Base field, so towers cannot be placed on it.");
            return;
        }

        Vector2Int baseSize = playerBase.GetSizeInTiles();
        Vector3Int startCell = GetAreaStartCell(playerBase.transform.position, baseSize.x, baseSize.y);
        OccupyArea(startCell, baseSize.x, baseSize.y);
    }
}
