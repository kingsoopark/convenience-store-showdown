using System.Collections;
using UnityEngine;

/// <summary>A product on the counter. Click to scan it.</summary>
public class ItemView : MonoBehaviour, IClickable
{
    public bool Scanned { get; private set; }
    public bool Snatching { get; private set; }
    public System.Action<ItemView> OnScanned;
    public System.Action<ItemView> OnStolen;

    /// <summary>A beggar swipes this item: it slides toward them. Scanning it in time (click) saves it.</summary>
    public void Snatch(Vector3 target, float seconds)
    {
        if (Scanned || Snatching) return;
        Snatching = true;
        StopAllCoroutines();
        StartCoroutine(SnatchRoutine(target, seconds));
    }

    IEnumerator SnatchRoutine(Vector3 target, float seconds)
    {
        Vector3 start = transform.position;
        float t = 0f;
        while (t < seconds)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / seconds);
            // slides along the counter, hops up into their hand, and wobbles so it reads as "being taken"
            Vector3 p = Vector3.Lerp(start, target, k * k);
            p.y += Mathf.Sin(k * Mathf.PI) * 0.12f;
            transform.position = p;
            transform.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(t * 30f));
            yield return null;
        }
        Snatching = false;
        gameObject.SetActive(false);
        OnStolen?.Invoke(this);
    }

    BoxCollider col;

    public static ItemView Create(Transform parent, int kind, Vector3 pos)
    {
        var go = new GameObject("Item");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = Vector3.zero;
        var iv = go.AddComponent<ItemView>();
        var t = go.transform;

        switch (kind % 3)
        {
            case 0: // rice ball
                Prim.Make(PrimitiveType.Sphere, t, "Body", Palette.Props, new Vector3(0f, 0.12f, 0f), new Vector3(0.26f, 0.22f, 0.26f));
                Prim.Make(PrimitiveType.Cube, t, "Band", Palette.Shadow, new Vector3(0f, 0.07f, 0f), new Vector3(0.2f, 0.05f, 0.27f));
                break;
            case 1: // bottle
                Prim.Make(PrimitiveType.Capsule, t, "Body", Palette.ShirtB, new Vector3(0f, 0.2f, 0f), new Vector3(0.13f, 0.2f, 0.13f));
                Prim.Make(PrimitiveType.Sphere, t, "Cap", Palette.Accent, new Vector3(0f, 0.43f, 0f), Vector3.one * 0.09f);
                break;
            default: // cup noodle
                Prim.Make(PrimitiveType.Cylinder, t, "Body", Palette.Accent, new Vector3(0f, 0.1f, 0f), new Vector3(0.2f, 0.1f, 0.2f));
                Prim.Make(PrimitiveType.Cylinder, t, "Lid", Palette.Shadow, new Vector3(0f, 0.21f, 0f), new Vector3(0.22f, 0.015f, 0.22f));
                break;
        }

        iv.col = go.AddComponent<BoxCollider>();
        iv.col.center = new Vector3(0f, 0.2f, 0f);
        iv.col.size = new Vector3(0.4f, 0.45f, 0.4f);
        return iv;
    }

    void Start()
    {
        StartCoroutine(PopIn());
    }

    IEnumerator PopIn()
    {
        float t = 0f;
        const float dur = 0.2f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / dur);
            float s = k < 0.7f ? Mathf.Lerp(0f, 1.2f, k / 0.7f) : Mathf.Lerp(1.2f, 1f, (k - 0.7f) / 0.3f);
            transform.localScale = Vector3.one * s;
            yield return null;
        }
        transform.localScale = Vector3.one;
    }

    public void OnClicked()
    {
        if (Scanned) return;
        Scanned = true;
        Snatching = false; // saved just in time
        Sfx.Play(Sfx.Id.Scan, 1f, Random.Range(0.95f, 1.1f));
        if (col != null) col.enabled = false;
        StopAllCoroutines();
        StartCoroutine(ScanAnim());
        OnScanned?.Invoke(this);
    }

    IEnumerator ScanAnim()
    {
        Vector3 start = transform.position;
        float t = 0f;
        const float dur = 0.25f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / dur);
            transform.localScale = Vector3.one * Mathf.Lerp(1.3f, 0f, k * k);
            transform.position = start + Vector3.up * 0.35f * k;
            yield return null;
        }
        gameObject.SetActive(false);
    }
}
