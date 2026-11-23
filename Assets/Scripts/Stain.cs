using System.Collections.Generic;
using UnityEngine;

/// <summary>A spill on the counter. Hold the mouse and scrub across it to wipe it away.</summary>
public class Stain : MonoBehaviour, IScrubbable
{
    public static readonly List<Stain> All = new List<Stain>();

    /// <summary>If someone is tracking this stain (a chore), they get this; otherwise the clerk earns a small tip.</summary>
    public System.Action<Stain> Cleaned;

    const float ScrubMetersToClean = 0.8f;
    const int MaxStains = 8;
    const int WipeTip = 10;

    Vector3 baseScale;
    float health = 1f;
    static float lastWipeSound;

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    public static Stain Create(Transform parent, Vector3 pos, float size)
    {
        var go = Prim.Make(PrimitiveType.Cylinder, parent, "Stain", Palette.Props, pos,
            new Vector3(0.5f * size, 0.004f, 0.36f * size), true);
        // A flat cylinder's capsule collider is razor thin; use a box with some thickness.
        Object.Destroy(go.GetComponent<Collider>());
        var box = go.AddComponent<BoxCollider>();
        box.size = new Vector3(1f, 12f, 1f);
        var stain = go.AddComponent<Stain>();
        stain.baseScale = go.transform.localScale;
        return stain;
    }

    /// <summary>A spill left by a messy eater, somewhere on the counter top.</summary>
    public static Stain Spill(Transform parent)
    {
        if (All.Count >= MaxStains) return null;
        var pos = new Vector3(Random.Range(-1.3f, 1.1f), 1.072f, Random.Range(1.4f, 1.95f));
        return Create(parent, pos, Random.Range(0.7f, 1.1f));
    }

    public static void ClearAll()
    {
        foreach (var s in new List<Stain>(All))
        {
            if (s != null) Destroy(s.gameObject);
        }
    }

    public void Scrub(float distance)
    {
        if (health <= 0f) return;
        health -= distance / ScrubMetersToClean;
        if (distance > 0.01f && Time.time - lastWipeSound > 0.12f)
        {
            lastWipeSound = Time.time;
            Sfx.Play(Sfx.Id.Wipe, 0.7f, Random.Range(0.9f, 1.2f));
        }
        if (health <= 0f)
        {
            health = 0f;
            if (Cleaned != null) Cleaned(this);
            else if (StoreManager.Instance != null) StoreManager.Instance.AddScore(WipeTip);
            Destroy(gameObject);
            return;
        }
        float k = 0.25f + 0.75f * health;
        transform.localScale = new Vector3(baseScale.x * k, baseScale.y, baseScale.z * k);
    }
}
