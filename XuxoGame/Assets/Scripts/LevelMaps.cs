using UnityEngine;

// The map of each level. Tiles are counted from the bottom-left corner (0,0).
// Every lane is a list of corners (only horizontal or vertical stretches) ending on the base.
public class LevelMap
{
    public readonly int Width;
    public readonly int Height;
    public readonly Vector2Int[][] Lanes;

    private LevelMap(int width, int height, params Vector2Int[][] lanes)
    {
        Width = width;
        Height = height;
        Lanes = lanes;
    }

    public Vector3 TileCenter(Vector2Int tile)
    {
        return new Vector3(tile.x + 0.5f - Width * 0.5f, tile.y + 0.5f - Height * 0.5f, 0f);
    }

    // Pairs of x, y.
    private static Vector2Int[] Lane(params int[] v)
    {
        Vector2Int[] points = new Vector2Int[v.Length / 2];
        for (int i = 0; i < points.Length; i++)
        {
            points[i] = new Vector2Int(v[i * 2], v[i * 2 + 1]);
        }
        return points;
    }

    public static readonly LevelMap[] All =
    {
        // 1: long zigzag.
        new LevelMap(24, 12, Lane(0,9, 6,9, 6,2, 12,2, 12,9, 18,9, 18,5, 23,5)),
        // 2: long "S".
        new LevelMap(26, 14, Lane(0,2, 21,2, 21,6, 4,6, 4,11, 25,11)),
        // 3: two entrances that merge.
        new LevelMap(26, 14, Lane(0,11, 8,11, 8,7, 25,7), Lane(0,2, 13,2, 13,7, 25,7)),
        // 4: spiral, the base is inside.
        new LevelMap(28, 14, Lane(0,12, 22,12, 22,2, 4,2, 4,8, 16,8, 16,5)),
        // 5: two winding roads.
        new LevelMap(30, 16, Lane(0,14, 7,14, 7,9, 13,9, 13,13, 22,13, 22,7, 29,7),
            Lane(0,1, 10,1, 10,5, 18,5, 18,2, 25,2, 25,7, 29,7)),
        // 6: three entrances.
        new LevelMap(30, 16, Lane(4,15, 4,10, 11,10, 11,13, 19,13, 19,7, 29,7),
            Lane(0,2, 8,2, 8,4, 15,4, 15,1, 24,1, 24,7, 29,7),
            Lane(0,7, 29,7))
    };
}
