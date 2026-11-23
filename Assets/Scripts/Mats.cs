using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Palette-tinted URP materials, cached per color. Never the stock default gray.</summary>
public static class Mats
{
    static readonly Dictionary<Color, Material> cache = new Dictionary<Color, Material>();

    public static Material Get(Color color)
    {
        if (cache.TryGetValue(color, out var cached) && cached != null) return cached;

        var pipeline = GraphicsSettings.currentRenderPipeline;
        if (pipeline == null || pipeline.defaultMaterial == null)
        {
            Debug.LogError("[Mats] No URP default material available.");
            return null;
        }

        var m = new Material(pipeline.defaultMaterial);
        m.name = "Palette " + ColorUtility.ToHtmlStringRGB(color);
        m.color = color;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.05f);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
        cache[color] = m;
        return m;
    }
}
