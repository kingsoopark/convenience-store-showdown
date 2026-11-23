using UnityEngine;

/// <summary>Palette-tinted primitive factory. Colliders are stripped unless asked for.</summary>
public static class Prim
{
    public static GameObject Make(PrimitiveType type, Transform parent, string name, Color color,
        Vector3 localPos, Vector3 scale, bool keepCollider = false)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = Mats.Get(color);
        if (!keepCollider)
        {
            var c = go.GetComponent<Collider>();
            if (c != null) Object.Destroy(c);
        }
        return go;
    }
}
