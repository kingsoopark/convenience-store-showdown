using UnityEngine;

/// <summary>The POS terminal. Lights up when every item is scanned; click to take payment.</summary>
public class PayButton : MonoBehaviour, IClickable
{
    public System.Action Pressed;

    SpriteRenderer face;
    bool ready;

    public static PayButton Create(Transform parent, Vector3 pos)
    {
        var go = new GameObject("PayButton");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var pb = go.AddComponent<PayButton>();

        SpriteFactory.Add(go.transform, "Outline", SpriteFactory.Square, Palette.Shadow, Vector2.zero, new Vector2(1.3f, 0.9f), 61);
        pb.face = SpriteFactory.Add(go.transform, "Face", SpriteFactory.Square, Palette.Shelf, Vector2.zero, new Vector2(1.16f, 0.76f), 62);
        SpriteFactory.Add(go.transform, "Screen", SpriteFactory.Square, Palette.Shadow, new Vector2(0f, 0.12f), new Vector2(0.8f, 0.3f), 63);

        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(1.3f, 0.9f);
        return pb;
    }

    public void SetReady(bool value)
    {
        ready = value;
        if (face != null) face.color = ready ? Palette.Accent : Palette.Shelf;
        if (!ready) transform.localScale = Vector3.one;
    }

    void Update()
    {
        if (ready)
        {
            transform.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(Time.time * 9f));
        }
    }

    public void OnClicked()
    {
        if (!ready) return;
        SetReady(false);
        Pressed?.Invoke();
    }
}
