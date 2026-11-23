using UnityEngine;

/// <summary>
/// The change tray for the picky "new bill" customer: six notes, exactly one crisp. Pick it to finish the sale.
/// </summary>
public class ChangeTray : MonoBehaviour
{
    public System.Action Success;
    public System.Action<ChangeBill> Wrong;

    static readonly Vector3[] Spots =
    {
        new Vector3(-0.5f, 1.1f, 1.15f), new Vector3(0f, 1.1f, 1.15f), new Vector3(0.5f, 1.1f, 1.15f),
        new Vector3(-0.5f, 1.1f, 1.45f), new Vector3(0f, 1.1f, 1.45f), new Vector3(0.5f, 1.1f, 1.45f)
    };

    public static ChangeTray Create(Transform parent)
    {
        var go = new GameObject("ChangeTray");
        go.transform.SetParent(parent, false);
        var tray = go.AddComponent<ChangeTray>();

        // Tray plate
        Prim.Make(PrimitiveType.Cube, go.transform, "Plate", Palette.Shadow, new Vector3(0f, 1.075f, 1.3f), new Vector3(1.5f, 0.03f, 0.7f));
        Prim.Make(PrimitiveType.Cube, go.transform, "PlateInner", Palette.Counter, new Vector3(0f, 1.092f, 1.3f), new Vector3(1.42f, 0.01f, 0.62f));

        int crispIndex = Random.Range(0, Spots.Length);
        for (int i = 0; i < Spots.Length; i++)
        {
            ChangeBill.Create(tray, Spots[i], i == crispIndex);
        }
        return tray;
    }

    public void Picked(ChangeBill bill)
    {
        if (bill.Crisp)
        {
            Success?.Invoke();
        }
        else
        {
            bill.Reject();
            Wrong?.Invoke(bill);
        }
    }
}
