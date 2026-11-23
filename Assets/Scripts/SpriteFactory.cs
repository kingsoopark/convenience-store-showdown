using UnityEngine;

/// <summary>Procedural placeholder sprites (1 world unit each) and a helper to stack them.</summary>
public static class SpriteFactory
{
    static Sprite square;
    static Sprite circle;

    public static Sprite Square
    {
        get { if (square == null) square = Make(4, false); return square; }
    }

    public static Sprite Circle
    {
        get { if (circle == null) circle = Make(64, true); return circle; }
    }

    static Sprite Make(int size, bool round)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = round ? FilterMode.Bilinear : FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        var px = new Color[size * size];
        float r = size / 2f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - r;
                float dy = y + 0.5f - r;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = round ? Mathf.Clamp01(r - d) : 1f;
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    public static SpriteRenderer Add(Transform parent, string name, Sprite sprite, Color color,
        Vector2 localPos, Vector2 scale, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
        go.transform.localScale = new Vector3(scale.x, scale.y, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = order;
        return sr;
    }
}
