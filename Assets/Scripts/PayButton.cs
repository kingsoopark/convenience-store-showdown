using UnityEngine;

/// <summary>The POS terminal. Lights up when every item is scanned; click to take payment.</summary>
public class PayButton : MonoBehaviour, IClickable
{
    public System.Action Pressed;

    Renderer face;
    bool ready;

    public static PayButton Create(Transform parent, Vector3 pos)
    {
        var go = new GameObject("PayButton");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var pb = go.AddComponent<PayButton>();
        var t = go.transform;

        Prim.Make(PrimitiveType.Cube, t, "Base", Palette.Shadow, new Vector3(0f, 0.03f, 0f), new Vector3(0.4f, 0.06f, 0.3f));
        pb.face = Prim.Make(PrimitiveType.Cube, t, "Face", Palette.Shelf, new Vector3(0f, 0.09f, 0f), new Vector3(0.34f, 0.06f, 0.24f)).GetComponent<Renderer>();
        Prim.Make(PrimitiveType.Cube, t, "Screen", Palette.Shadow, new Vector3(0f, 0.125f, 0.07f), new Vector3(0.26f, 0.01f, 0.08f));

        var col = go.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.08f, 0f);
        col.size = new Vector3(0.45f, 0.2f, 0.35f);
        return pb;
    }

    public void SetReady(bool value)
    {
        ready = value;
        if (face != null) face.sharedMaterial = Mats.Get(ready ? Palette.Accent : Palette.Shelf);
        if (!ready) transform.localScale = Vector3.one;
    }

    void Update()
    {
        if (ready)
        {
            transform.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(Time.time * 9f));
        }
    }

    public void OnClicked()
    {
        if (!ready) return;
        SetReady(false);
        Sfx.Play(Sfx.Id.Pay);
        Pressed?.Invoke();
    }
}
