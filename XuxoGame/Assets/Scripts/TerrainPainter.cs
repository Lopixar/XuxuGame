using System;
using UnityEngine;

// Draws the whole map (grass, dirt road, flowers, stones and trees) into one picture,
// in the style of the main menu. Only the look: the rules still use the Tilemap.
public static class TerrainPainter
{
    private static Color32[] pixels;
    private static int width, height, ppt, margin;
    private static bool[,] road;
    private static int cols, rows;

    // road[x, y] in map tiles. The picture has "border" extra tiles of scenery on every side.
    public static Color32[] Paint(bool[,] roadCells, int pixelsPerTile, int border, out int w, out int h)
    {
        road = roadCells;
        cols = road.GetLength(0);
        rows = road.GetLength(1);
        ppt = pixelsPerTile;
        margin = border;
        w = width = (cols + 2 * margin) * ppt;
        h = height = (rows + 2 * margin) * ppt;
        pixels = new Color32[width * height];

        Ground();
        Details();
        return pixels;
    }

    // Roads that touch the edge of the map carry on into the scenery.
    private static bool IsRoad(int x, int y)
    {
        int cx = Math.Max(0, Math.Min(cols - 1, x));
        int cy = Math.Max(0, Math.Min(rows - 1, y));
        if (x != cx && y != cy)
        {
            return false;
        }
        return road[cx, cy];
    }

    // Distance (in tiles) to the middle line of the road: gives rounded corners.
    private static float RoadDistance(float u, float v)
    {
        int x = (int)Math.Floor(u), y = (int)Math.Floor(v);
        float best = 9f;
        for (int i = x - 1; i <= x + 1; i++)
        {
            for (int j = y - 1; j <= y + 1; j++)
            {
                if (!IsRoad(i, j))
                {
                    continue;
                }
                float ax = i + 0.5f, ay = j + 0.5f;
                best = Math.Min(best, Segment(u, v, ax, ay, ax, ay));
                if (IsRoad(i + 1, j)) best = Math.Min(best, Segment(u, v, ax, ay, ax + 1f, ay));
                if (IsRoad(i, j + 1)) best = Math.Min(best, Segment(u, v, ax, ay, ax, ay + 1f));
                if (IsRoad(i - 1, j)) best = Math.Min(best, Segment(u, v, ax, ay, ax - 1f, ay));
                if (IsRoad(i, j - 1)) best = Math.Min(best, Segment(u, v, ax, ay, ax, ay - 1f));
            }
        }
        return best;
    }

    private static float Segment(float px, float py, float ax, float ay, float bx, float by)
    {
        float dx = bx - ax, dy = by - ay;
        float length = dx * dx + dy * dy;
        float t = length == 0f ? 0f : Math.Max(0f, Math.Min(1f, ((px - ax) * dx + (py - ay) * dy) / length));
        float ex = px - ax - t * dx, ey = py - ay - t * dy;
        return (float)Math.Sqrt(ex * ex + ey * ey);
    }

    private static float Hash(int x, int y)
    {
        unchecked
        {
            uint n = (uint)(x * 374761393 + y * 668265263);
            n = (n ^ (n >> 13)) * 1274126177u;
            return ((n ^ (n >> 16)) & 0xffff) / 65535f;
        }
    }

    private static float Noise(float x, float y)
    {
        int i = (int)Math.Floor(x), j = (int)Math.Floor(y);
        float fx = x - i, fy = y - j;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);
        float a = Hash(i, j) + (Hash(i + 1, j) - Hash(i, j)) * fx;
        float b = Hash(i, j + 1) + (Hash(i + 1, j + 1) - Hash(i, j + 1)) * fx;
        return a + (b - a) * fy;
    }

    private static Color32 Mix(Color32 a, Color32 b, float t)
    {
        t = Math.Max(0f, Math.Min(1f, t));
        return new Color32((byte)(a.r + (b.r - a.r) * t), (byte)(a.g + (b.g - a.g) * t),
            (byte)(a.b + (b.b - a.b) * t), 255);
    }

    private static Color32 Rgb(int r, int g, int b)
    {
        return new Color32((byte)r, (byte)g, (byte)b, 255);
    }

    private static void Ground()
    {
        Color32 grassDark = Rgb(98, 158, 46), grassLight = Rgb(146, 196, 60);
        Color32 dirt = Rgb(214, 152, 92), dirtLight = Rgb(236, 184, 120), dirtRim = Rgb(166, 106, 58);
        Color32 lip = Rgb(70, 122, 34), shine = Rgb(178, 216, 78);

        for (int py = 0; py < height; py++)
        {
            float v = (py + 0.5f) / ppt - margin;
            for (int px = 0; px < width; px++)
            {
                float u = (px + 0.5f) / ppt - margin;
                float big = Noise(u * 0.7f, v * 0.7f), fine = Noise(u * 9f, v * 9f);
                Color32 color = Mix(grassDark, grassLight, big * 1.2f - 0.1f + (fine - 0.5f) * 0.25f);

                // A soft checkerboard shows where towers fit.
                bool inside = u >= 0f && v >= 0f && u < cols && v < rows;
                if (inside && (((int)u + (int)v) & 1) == 0)
                {
                    color = Mix(color, shine, 0.13f);
                }
                if (!inside)
                {
                    color = Mix(color, lip, 0.3f);
                }

                float d = RoadDistance(u, v) + (Noise(u * 5f, v * 5f) - 0.5f) * 0.08f;
                if (d < 0.45f)
                {
                    Color32 sand = Mix(dirt, dirtLight, 1f - d * 2.6f + (Noise(u * 3f, v * 3f) - 0.5f) * 0.8f);
                    sand = Mix(sand, dirtRim, (Noise(u * 17f, v * 17f) - 0.72f) * 1.6f);
                    color = Mix(sand, dirtRim, (d - 0.33f) / 0.1f);
                }
                else if (d < 0.53f)
                {
                    color = Mix(lip, color, (d - 0.47f) / 0.06f);
                }

                pixels[py * width + px] = color;
            }
        }
    }

    // Ellipse with a soft edge. Coordinates in pixels.
    private static void Blob(float cx, float cy, float rx, float ry, Color32 color, float alpha = 1f)
    {
        for (int y = (int)(cy - ry) - 1; y <= cy + ry + 1; y++)
        {
            for (int x = (int)(cx - rx) - 1; x <= cx + rx + 1; x++)
            {
                if (x < 0 || y < 0 || x >= width || y >= height)
                {
                    continue;
                }
                float dx = (x - cx) / rx, dy = (y - cy) / ry;
                float edge = (1f - (float)Math.Sqrt(dx * dx + dy * dy)) * Math.Min(rx, ry);
                if (edge > 0f)
                {
                    pixels[y * width + x] = Mix(pixels[y * width + x], color, Math.Min(1f, edge) * alpha);
                }
            }
        }
    }

    private static void Details()
    {
        System.Random random = new System.Random(cols * 31 + rows);
        Func<float, float, float> between = (a, b) => a + (float)random.NextDouble() * (b - a);
        float s = ppt / 48f;

        // Top rows first, so lower things cover the ones behind (y grows upwards).
        for (int y = rows + margin - 1; y >= -margin; y--)
        {
            for (int x = -margin; x < cols + margin; x++)
            {
                float left = (x + margin) * ppt, bottom = (y + margin) * ppt;
                bool inside = x >= 0 && y >= 0 && x < cols && y < rows;

                if (IsRoad(x, y))
                {
                    for (int i = 0; i < 2; i++)
                    {
                        float cx = left + between(0.25f, 0.75f) * ppt, cy = bottom + between(0.25f, 0.75f) * ppt;
                        float r = between(1.5f, 3.5f) * s;
                        Blob(cx + s, cy - s, r, r * 0.7f, Rgb(150, 94, 52), 0.7f);
                        Blob(cx, cy, r, r * 0.75f, Rgb(240, 200, 150));
                    }
                    continue;
                }

                // Tufts of blades.
                for (int i = 0; i < 2; i++)
                {
                    float cx = left + between(0.15f, 0.85f) * ppt, cy = bottom + between(0.12f, 0.7f) * ppt;
                    for (int blade = -1; blade <= 1; blade++)
                    {
                        for (int k = 0; k < 7; k++)
                        {
                            Blob(cx + blade * (3f + k * 0.7f) * s, cy + k * (blade == 0 ? 1.7f : 1.2f) * s,
                                (2.4f - k * 0.27f) * s, (2.4f - k * 0.2f) * s,
                                Mix(Rgb(82, 140, 36), Rgb(178, 214, 72), k / 6f), 0.85f);
                        }
                    }
                }

                float roll = (float)random.NextDouble();
                float mx = left + between(0.25f, 0.75f) * ppt, my = bottom + between(0.25f, 0.75f) * ppt;
                bool nextToMap = x >= -1 && y >= -1 && x <= cols && y <= rows;
                bool nearRoad = IsRoad(x + 1, y) || IsRoad(x - 1, y) || IsRoad(x, y + 1) || IsRoad(x, y - 1);

                if (!inside && !nextToMap && roll < 0.4f && !nearRoad)
                {
                    Tree(mx, my, between(0.65f, 0.95f) * ppt);
                }
                else if (roll > 0.9f)
                {
                    Flower(mx, my, 3.3f * s);
                    Flower(mx + 9f * s, my - 6f * s, 2.4f * s);
                }
                else if (roll > 0.87f)
                {
                    Blob(mx + 2f * s, my - 3f * s, 10f * s, 6f * s, Rgb(60, 104, 34), 0.6f);
                    Blob(mx, my, 9f * s, 7f * s, Rgb(170, 148, 130));
                    Blob(mx - 2f * s, my + 2f * s, 5f * s, 3.5f * s, Rgb(214, 196, 176));
                }
            }
        }
    }

    private static void Flower(float x, float y, float r)
    {
        for (int i = 0; i < 5; i++)
        {
            double a = i * Math.PI * 0.4 + 0.3;
            Blob(x + (float)Math.Cos(a) * r, y + (float)Math.Sin(a) * r, r * 0.8f, r * 0.8f, Rgb(255, 248, 232));
        }
        Blob(x, y, r * 0.65f, r * 0.65f, Rgb(255, 190, 40));
    }

    private static void Tree(float x, float y, float r)
    {
        Blob(x + r * 0.25f, y - r * 0.75f, r, r * 0.4f, Rgb(46, 84, 30), 0.5f);
        Blob(x, y - r * 0.6f, r * 0.16f, r * 0.4f, Rgb(120, 70, 36));
        Color32 dark = Rgb(56, 112, 36), mid = Rgb(94, 154, 44), light = Rgb(150, 196, 56);
        Blob(x - r * 0.45f, y - r * 0.05f, r * 0.6f, r * 0.55f, dark);
        Blob(x + r * 0.45f, y - r * 0.05f, r * 0.6f, r * 0.55f, dark);
        Blob(x, y + r * 0.25f, r * 0.75f, r * 0.7f, dark);
        Blob(x - r * 0.35f, y + r * 0.1f, r * 0.45f, r * 0.42f, mid);
        Blob(x + r * 0.35f, y + r * 0.1f, r * 0.45f, r * 0.42f, mid);
        Blob(x - r * 0.05f, y + r * 0.4f, r * 0.55f, r * 0.48f, mid);
        Blob(x - r * 0.2f, y + r * 0.55f, r * 0.3f, r * 0.25f, light);
    }
}
