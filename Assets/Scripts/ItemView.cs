using System.Collections;
using UnityEngine;

/// <summary>A product on the counter. Click to scan it.</summary>
public class ItemView : MonoBehaviour, IClickable
{
    public bool Scanned { get; private set; }
    public System.Action<ItemView> OnScanned;

    BoxCollider2D col;

    public static ItemView Create(Transform parent, int kind, Vector3 pos)
    {
        var go = new GameObject("Item");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var iv = go.AddComponent<ItemView>();
        var t = go.transform;

        switch (kind % 3)
        {
            case 0: // rice ball
                SpriteFactory.Add(t, "Outline", SpriteFactory.Circle, Palette.Shadow, Vector2.zero, new Vector2(0.95f, 0.95f), 61);
                SpriteFactory.Add(t, "Body", SpriteFactory.Circle, Palette.Props, Vector2.zero, new Vector2(0.8f, 0.8f), 62);
                SpriteFactory.Add(t, "Band", SpriteFactory.Square, Palette.Shadow, new Vector2(0f, -0.18f), new Vector2(0.6f, 0.16f), 63);
                break;
            case 1: // bottle
                SpriteFactory.Add(t, "Outline", SpriteFactory.Square, Palette.Shadow, Vector2.zero, new Vector2(0.55f, 1.05f), 61);
                SpriteFactory.Add(t, "Body", SpriteFactory.Square, Palette.ShirtB, Vector2.zero, new Vector2(0.45f, 0.95f), 62);
                SpriteFactory.Add(t, "Cap", SpriteFactory.Square, Palette.Accent, new Vector2(0f, 0.55f), new Vector2(0.28f, 0.2f), 63);
                break;
            default: // cup noodle
                SpriteFactory.Add(t, "Outline", SpriteFactory.Square, Palette.Shadow, Vector2.zero, new Vector2(0.95f, 0.85f), 61);
                SpriteFactory.Add(t, "Body", SpriteFactory.Square, Palette.Accent, Vector2.zero, new Vector2(0.85f, 0.75f), 62);
                SpriteFactory.Add(t, "Lid", SpriteFactory.Square, Palette.Shadow, new Vector2(0f, 0.42f), new Vector2(0.95f, 0.18f), 63);
                break;
        }

        iv.col = go.AddComponent<BoxCollider2D>();
        iv.col.size = new Vector2(1f, 1.1f);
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
            transform.position = start + Vector3.up * 0.6f * k;
            yield return null;
        }
        gameObject.SetActive(false);
    }
}
