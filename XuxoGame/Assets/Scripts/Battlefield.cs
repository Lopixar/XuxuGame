using System.Collections.Generic;
using UnityEngine;

// Small visual helpers: cut sprites, pieces left on the ground and plain colored rectangles.
public static class Battlefield
{
    private static readonly Dictionary<(Sprite, bool), Sprite> halves = new Dictionary<(Sprite, bool), Sprite>();
    private static readonly List<GameObject> pieces = new List<GameObject>();
    private static Sprite square;

    public static Sprite Half(Sprite source, bool top)
    {
        if (halves.TryGetValue((source, top), out Sprite cached) && cached != null)
        {
            return cached;
        }

        Rect rect = source.rect;
        float height = Mathf.Floor(rect.height / 2f);
        Rect half = new Rect(rect.x, top ? rect.y + rect.height - height : rect.y, rect.width, height);
        Sprite result = Sprite.Create(source.texture, half, new Vector2(0.5f, 0.5f), source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        halves[(source, top)] = result;
        return result;
    }

    public static void DropPiece(SpriteRenderer original, Sprite sprite, Vector3 position)
    {
        SpriteRenderer piece = NewRenderer("Piece", null, sprite, original.color * new Color(0.65f, 0.55f, 0.55f, 1f), 1);
        piece.transform.position = position + new Vector3(Random.Range(-0.15f, 0.15f), Random.Range(-0.15f, 0f), 0f);
        piece.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(-80f, 80f));
        piece.transform.localScale = original.transform.lossyScale;
        piece.flipX = original.flipX;
        pieces.Add(piece.gameObject);
    }

    // A golden sugar ray with a little burst where it hits.
    public static void Beam(Vector3 from, Vector3 to, Color color, float width)
    {
        Vector3 direction = to - from;
        Sprite ray = UiStyle.Load("beam");
        SpriteRenderer beam = NewRenderer("Beam", null, ray, color, 5);
        beam.transform.position = from + direction * 0.5f;
        beam.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        float thickness = (0.1f + width) / ray.bounds.size.y;
        beam.transform.localScale = new Vector3(direction.magnitude / ray.bounds.size.x, thickness, 1f);
        beam.gameObject.AddComponent<FadeOut>().Begin(0.16f, true);

        SpriteRenderer spark = NewRenderer("Spark", null, UiStyle.Load("spark"), Color.white, 6);
        spark.transform.position = to;
        spark.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 45f));
        spark.transform.localScale = Vector3.one * (0.35f + width);
        spark.gameObject.AddComponent<FadeOut>().Begin(0.2f, false);
    }

    // Small golden squares: one for each level above the first.
    public static void Pips(Transform parent, int count, float y)
    {
        Vector3 scale = parent.lossyScale;
        for (int i = 0; i < count; i++)
        {
            Transform pip = NewRectangle("Pip", parent, new Color(1f, 0.8f, 0f), 8).transform;
            pip.localScale = new Vector3(0.1f / scale.x, 0.1f / scale.y, 1f);
            pip.localPosition = new Vector3((i - (count - 1) * 0.5f) * 0.14f / scale.x, y, 0f);
        }
    }

    public static void ClearPieces()
    {
        foreach (GameObject piece in pieces)
        {
            if (piece != null)
            {
                Object.Destroy(piece);
            }
        }
        pieces.Clear();
    }

    // A 1x1 white sprite, used for the fullness bar and the attack beams.
    public static SpriteRenderer NewRectangle(string name, Transform parent, Color color, int sortingOrder)
    {
        if (square == null)
        {
            Texture2D texture = Texture2D.whiteTexture;
            square = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), texture.width);
        }

        return NewRenderer(name, parent, square, color, sortingOrder);
    }

    private static SpriteRenderer NewRenderer(string name, Transform parent, Sprite sprite, Color color, int sortingOrder)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = color;
        renderer.sortingOrder = sortingOrder;
        return renderer;
    }
}
