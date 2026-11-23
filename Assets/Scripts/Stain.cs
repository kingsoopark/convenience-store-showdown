using UnityEngine;

/// <summary>A spill on the counter. Hold the mouse and scrub across it to wipe it away.</summary>
public class Stain : MonoBehaviour, IScrubbable
{
    public System.Action<Stain> Cleaned;

    const float ScrubMetersToClean = 0.8f;
    Vector3 baseScale;
    float health = 1f;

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

    public void Scrub(float distance)
    {
        if (health <= 0f) return;
        health -= distance / ScrubMetersToClean;
        if (health <= 0f)
        {
            health = 0f;
            Cleaned?.Invoke(this);
            Destroy(gameObject);
            return;
        }
        float k = 0.25f + 0.75f * health;
        transform.localScale = new Vector3(baseScale.x * k, baseScale.y, baseScale.z * k);
    }
}
