using System.Collections.Generic;
using UnityEngine;

/// <summary>Procedural UI sprites (no imported art): a clean anti-aliased 5-point star.</summary>
public static class UiSprites
{
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    public static Sprite Star(float outerRadius, float innerRadius)
    {
        string key = outerRadius.ToString("F3") + "/" + innerRadius.ToString("F3");
        if (cache.TryGetValue(key, out var cached) && cached != null) return cached;

        const int size = 128;
        var poly = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float angle = Mathf.PI / 2f + i * Mathf.PI / 5f;
            float r = i % 2 == 0 ? outerRadius : innerRadius;
            poly[i] = new Vector2(0.5f + Mathf.Cos(angle) * r, 0.5f + Mathf.Sin(angle) * r);
        }

        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int hits = 0;
                for (int sy = 0; sy < 3; sy++)
                {
                    for (int sx = 0; sx < 3; sx++)
                    {
                        var p = new Vector2((x + (sx + 0.5f) / 3f) / size, (y + (sy + 0.5f) / 3f) / size);
                        if (Inside(poly, p)) hits++;
                    }
                }
                px[y * size + x] = new Color(1f, 1f, 1f, hits / 9f);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        cache[key] = sprite;
        return sprite;
    }

    /// <summary>A bold up-pointing arrow. Rotate the Image for the other directions.</summary>
    public static Sprite Arrow()
    {
        if (cache.TryGetValue("arrow", out var cached) && cached != null) return cached;

        var poly = new[]
        {
            new Vector2(0.5f, 0.93f), new Vector2(0.9f, 0.5f), new Vector2(0.64f, 0.5f), new Vector2(0.64f, 0.08f),
            new Vector2(0.36f, 0.08f), new Vector2(0.36f, 0.5f), new Vector2(0.1f, 0.5f)
        };
        const int size = 128;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int hits = 0;
                for (int sy = 0; sy < 3; sy++)
                {
                    for (int sx = 0; sx < 3; sx++)
                    {
                        var p = new Vector2((x + (sx + 0.5f) / 3f) / size, (y + (sy + 0.5f) / 3f) / size);
                        if (Inside(poly, p)) hits++;
                    }
                }
                px[y * size + x] = new Color(1f, 1f, 1f, hits / 9f);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        cache["arrow"] = sprite;
        return sprite;
    }

    static bool Inside(Vector2[] poly, Vector2 p)
    {
        bool inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            if ((poly[i].y > p.y) != (poly[j].y > p.y)
                && p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
            {
                inside = !inside;
            }
        }
        return inside;
    }
}
