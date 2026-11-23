using System.Collections;
using UnityEngine;

/// <summary>One banknote on the change tray. Click the crisp new one; crumpled ones get rejected.</summary>
public class ChangeBill : MonoBehaviour, IClickable
{
    public bool Crisp { get; private set; }

    ChangeTray tray;
    BoxCollider col;
    bool rejected;

    public static ChangeBill Create(ChangeTray tray, Vector3 pos, bool crisp)
    {
        var go = new GameObject(crisp ? "CrispBill" : "CrumpledBill");
        go.transform.SetParent(tray.transform, false);
        go.transform.position = pos;
        var bill = go.AddComponent<ChangeBill>();
        bill.tray = tray;
        bill.Crisp = crisp;
        var t = go.transform;

        if (crisp)
        {
            // Flat, bright, aligned, with a clean white security strip and a gold seal
            Prim.Make(PrimitiveType.Cube, t, "Note", Palette.Staff, Vector3.zero, new Vector3(0.38f, 0.012f, 0.19f));
            Prim.Make(PrimitiveType.Cube, t, "Strip", Palette.Wall, new Vector3(0.07f, 0.008f, 0f), new Vector3(0.035f, 0.014f, 0.19f));
            Prim.Make(PrimitiveType.Cylinder, t, "Seal", Palette.Accent, new Vector3(-0.1f, 0.009f, 0f), new Vector3(0.07f, 0.005f, 0.07f));
        }
        else
        {
            // Dull, skewed and wrinkled: darker color, tilted, with crease marks
            Color dull = Color.Lerp(Palette.Staff, Palette.Shadow, 0.55f);
            var note = Prim.Make(PrimitiveType.Cube, t, "Note", dull, Vector3.zero, new Vector3(0.36f, 0.012f, 0.18f));
            note.transform.localRotation = Quaternion.Euler(Random.Range(-7f, 7f), Random.Range(-22f, 22f), Random.Range(-7f, 7f));
            var c1 = Prim.Make(PrimitiveType.Cube, t, "Crease1", Palette.Shadow, new Vector3(-0.05f, 0.01f, 0.02f), new Vector3(0.012f, 0.006f, 0.17f));
            c1.transform.localRotation = Quaternion.Euler(0f, Random.Range(-25f, 25f), 0f);
            var c2 = Prim.Make(PrimitiveType.Cube, t, "Crease2", Palette.Shadow, new Vector3(0.08f, 0.01f, -0.01f), new Vector3(0.1f, 0.006f, 0.012f));
            c2.transform.localRotation = Quaternion.Euler(0f, Random.Range(-35f, 35f), 0f);
        }

        bill.col = go.AddComponent<BoxCollider>();
        bill.col.center = new Vector3(0f, 0.03f, 0f);
        bill.col.size = new Vector3(0.42f, 0.12f, 0.24f);
        return bill;
    }

    public void OnClicked()
    {
        if (rejected) return;
        tray.Picked(this);
    }

    /// <summary>Wrong pick: the bill is flicked away so it can't be chosen again.</summary>
    public void Reject()
    {
        rejected = true;
        if (col != null) col.enabled = false;
        StartCoroutine(FlyAway());
    }

    IEnumerator FlyAway()
    {
        Vector3 start = transform.position;
        float t = 0f;
        const float dur = 0.25f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / dur);
            transform.position = start + new Vector3(0f, 0.25f * k, 0.35f * k);
            transform.localScale = Vector3.one * (1f - k);
            yield return null;
        }
        gameObject.SetActive(false);
    }
}
