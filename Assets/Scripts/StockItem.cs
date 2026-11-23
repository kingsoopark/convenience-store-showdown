using System.Collections;
using UnityEngine;

/// <summary>A product in the restock crate. Drag it into an open shelf slot.</summary>
public class StockItem : MonoBehaviour, IDraggable
{
    public System.Action<StockItem> Placed;

    Vector3 home;
    bool placed;
    Collider col;

    public bool CanDrag { get { return !placed; } }
    public Vector3 Position { get { return transform.position; } }

    public static StockItem Create(Transform parent, Color color, Vector3 pos)
    {
        var go = Prim.Make(PrimitiveType.Cube, parent, "StockItem", color, pos, new Vector3(0.3f, 0.34f, 0.28f), true);
        var item = go.AddComponent<StockItem>();
        item.home = pos;
        item.col = go.GetComponent<Collider>();
        return item;
    }

    public void OnDragStart()
    {
        StopAllCoroutines();
    }

    public void OnDrag(Vector3 worldPoint)
    {
        if (placed) return;
        transform.position = worldPoint;
    }

    public void OnDragEnd()
    {
        if (placed) return;
        var slot = ShelfSlot.Nearest(transform.position, 0.5f);
        if (slot != null)
        {
            slot.Fill();
            transform.position = slot.ItemPosition;
            placed = true;
            Sfx.Play(Sfx.Id.Place, 1f, Random.Range(0.9f, 1.15f));
            if (col != null) col.enabled = false;
            Placed?.Invoke(this);
        }
        else
        {
            StartCoroutine(ReturnHome());
        }
    }

    IEnumerator ReturnHome()
    {
        Vector3 start = transform.position;
        float t = 0f;
        const float dur = 0.18f;
        while (t < dur)
        {
            t += Time.deltaTime;
            transform.position = Vector3.Lerp(start, home, Mathf.Clamp01(t / dur));
            yield return null;
        }
        transform.position = home;
    }
}
