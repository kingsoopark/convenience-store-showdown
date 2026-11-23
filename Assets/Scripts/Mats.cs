using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Palette-tinted URP materials, cached per color. Never the stock default gray.
/// Copies Resources/PaletteBase (a URP/Lit material). Resources assets are always shipped with their shader,
/// which is what keeps these runtime-created materials from turning magenta in a built player.
/// (GraphicsSettings.currentRenderPipeline.defaultMaterial is editor-only and is null in builds.)
/// </summary>
public static class Mats
{
    static readonly Dictionary<Color, Material> cache = new Dictionary<Color, Material>();
    static Material baseMaterial;
    static bool warned;

    static Material Base()
    {
        if (baseMaterial != null) return baseMaterial;
        baseMaterial = Resources.Load<Material>("PaletteBase");
        if (baseMaterial == null)
        {
            var pipeline = GraphicsSettings.currentRenderPipeline;
            if (pipeline != null) baseMaterial = pipeline.defaultMaterial; // editor fallback only
        }
        return baseMaterial;
    }

    public static Material Get(Color color)
    {
        if (cache.TryGetValue(color, out var cached) && cached != null) return cached;

        var baseMat = Base();
        if (baseMat == null)
        {
            if (!warned)
            {
                warned = true;
                Debug.LogError("[Mats] Resources/PaletteBase.mat is missing - objects will render magenta.");
            }
            return null;
        }

        var m = new Material(baseMat);
        m.name = "Palette " + ColorUtility.ToHtmlStringRGB(color);
        m.color = color;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.05f);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
        cache[color] = m;
        return m;
    }
}
