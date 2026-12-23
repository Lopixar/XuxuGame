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
    private SpriteRenderer terrain;

    private const int PixelsPerTile = 48;
    // Extra tiles of scenery around the map, to fill any screen.
    private const int Border = 6;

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
        if (terrain == null)
        {
            DrawTerrain();
        }
    }

    // Covers the tiles (still used by the rules) with the painted landscape.
    private void DrawTerrain()
    {
        bool[,] road = new bool[mapBounds.size.x, mapBounds.size.y];
        for (int x = 0; x < mapBounds.size.x; x++)
        {
            for (int y = 0; y < mapBounds.size.y; y++)
            {
                road[x, y] = IsRoad(new Vector3Int(mapBounds.xMin + x, mapBounds.yMin + y, 0));
            }
        }

        Color32[] pixels = TerrainPainter.Paint(road, PixelsPerTile, Border, out int width, out int height);
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixels32(pixels);
        texture.Apply(false, true);

        if (terrain == null)
        {
            terrain = new GameObject("Terrain").AddComponent<SpriteRenderer>();
            terrain.sortingOrder = 0;
            tilemap.GetComponent<TilemapRenderer>().enabled = false;
        }
        else
        {
            Destroy(terrain.sprite.texture);
            Destroy(terrain.sprite);
        }

        terrain.sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f),
            PixelsPerTile, 0, SpriteMeshType.FullRect);
        Vector3 min = tilemap.CellToWorld(mapBounds.min);
        Vector3 max = tilemap.CellToWorld(new Vector3Int(mapBounds.xMax, mapBounds.yMax, 0));
        terrain.transform.position = new Vector3((min.x + max.x) * 0.5f, (min.y + max.y) * 0.5f, 0f);
    }

    // Repaints the tilemap with the level's map and moves the base to the end of the road.
    public void Build(LevelMap map)
    {
        tilemap.ClearAllTiles();
        for (int x = 0; x < map.Width; x++)
        {
            for (int y = 0; y < map.Height; y++)
            {
                Paint(map, new Vector2Int(x, y), grassTile);
            }
        }

        foreach (Vector2Int[] lane in map.Lanes)
        {
            for (int i = 1; i < lane.Length; i++)
            {
                Vector2Int tile = lane[i - 1];
                Paint(map, tile, roadTile);
                while (tile != lane[i])
                {
                    tile.x += System.Math.Sign(lane[i].x - tile.x);
                    tile.y += System.Math.Sign(lane[i].y - tile.y);
                    Paint(map, tile, roadTile);
                }
            }
        }

        tilemap.CompressBounds();
        mapBounds = tilemap.cellBounds;
        occupiedCells = new bool[mapBounds.size.x, mapBounds.size.y];

        Vector2Int[] first = map.Lanes[0];
        Vector3 end = map.TileCenter(first[first.Length - 1]);
        end.z = playerBase.transform.position.z;
        playerBase.transform.position = end;
        OccupyPlayerBaseCells();
        DrawTerrain();
    }

    private void Paint(LevelMap map, Vector2Int tile, TileBase type)
    {
        tilemap.SetTile(tilemap.WorldToCell(map.TileCenter(tile)), type);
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

    // Inside the map and not taken, no matter the tile type.
    public bool IsAreaFree(Vector3Int startCell, int width, int height)
    {
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Vector3Int cell = new Vector3Int(startCell.x + x, startCell.y + y, 0);
                if (!IsInsideMap(cell) || IsOccupied(cell))
                {
                    return false;
                }
            }
        }

        return true;
    }

    public void FreeArea(Vector3Int startCell, int width, int height)
    {
        SetOccupied(startCell, width, height, false);
    }

    public void OccupyArea(Vector3Int startCell, int width, int height)
    {
        SetOccupied(startCell, width, height, true);
    }

    private void SetOccupied(Vector3Int startCell, int width, int height, bool occupied)
    {
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Vector3Int cell = new Vector3Int(startCell.x + x, startCell.y + y, 0);
                if (IsInsideMap(cell))
                {
                    occupiedCells[cell.x - mapBounds.xMin, cell.y - mapBounds.yMin] = occupied;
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
