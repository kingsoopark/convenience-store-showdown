using System.Collections.Generic;
using UnityEngine;

/// <summary>A gap on the back shelf. Shows a glowing marker while a stocking task is active.</summary>
public class ShelfSlot : MonoBehaviour
{
    public static readonly List<ShelfSlot> All = new List<ShelfSlot>();

    public bool Filled { get; private set; }
    public bool Open { get; private set; }

    Renderer marker;

    public Vector3 ItemPosition { get { return transform.position + Vector3.up * 0.17f; } }

    public static ShelfSlot Create(Transform parent, Vector3 pos)
    {
        var go = new GameObject("ShelfSlot");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var slot = go.AddComponent<ShelfSlot>();
        slot.marker = Prim.Make(PrimitiveType.Cube, go.transform, "Marker", Palette.Accent,
            new Vector3(0f, 0.005f, 0f), new Vector3(0.36f, 0.012f, 0.3f)).GetComponent<Renderer>();
        slot.marker.enabled = false;
        return slot;
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    public void Reset()
    {
        Filled = false;
        Open = true;
        marker.enabled = true;
    }

    public void Close()
    {
        Open = false;
        marker.enabled = false;
    }

    public void Fill()
    {
        Filled = true;
        marker.enabled = false;
    }

    public static ShelfSlot Nearest(Vector3 point, float maxDistance)
    {
        ShelfSlot best = null;
        float bestDist = maxDistance;
        foreach (var s in All)
        {
            if (!s.Open || s.Filled) continue;
            float d = Vector3.Distance(point, s.ItemPosition);
            if (d < bestDist)
            {
                bestDist = d;
                best = s;
            }
        }
        return best;
    }
}
