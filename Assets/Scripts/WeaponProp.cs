using UnityEngine;

/// <summary>
/// A store item used as a weapon. Lies on the counter until picked, then swings at the customer on every hit.
/// Long axes lie along +Z so each prop already points at the customer.
/// </summary>
public class WeaponProp : MonoBehaviour, IClickable
{
    public WeaponKind Kind { get; private set; }
    public System.Action<WeaponProp> Picked;

    static readonly Vector3 HeldPos = new Vector3(0.55f, 1.18f, 0.95f);

    Collider col;
    bool equipped;
    float swing;
    int side = 1;
    Quaternion restRot;

    public static WeaponProp Create(Transform parent, WeaponKind kind, Vector3 pos)
    {
        var go = new GameObject("Weapon_" + kind);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var w = go.AddComponent<WeaponProp>();
        w.Kind = kind;
        w.Build();
        var box = go.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.12f, 0.15f);
        box.size = new Vector3(0.5f, 0.4f, 0.95f);
        w.col = box;
        w.restRot = go.transform.rotation;
        return w;
    }

    void Build()
    {
        var t = transform;
        switch (Kind)
        {
            case WeaponKind.Pos:
                Prim.Make(PrimitiveType.Cube, t, "Body", Palette.Shelf, new Vector3(0f, 0.09f, 0f), new Vector3(0.52f, 0.16f, 0.42f));
                Prim.Make(PrimitiveType.Cube, t, "Screen", Palette.Shadow, new Vector3(0f, 0.18f, 0.1f), new Vector3(0.4f, 0.02f, 0.18f));
                Prim.Make(PrimitiveType.Cube, t, "Keys", Palette.Accent, new Vector3(0f, 0.18f, -0.1f), new Vector3(0.3f, 0.02f, 0.12f));
                break;
            case WeaponKind.Mop:
            {
                var handle = Prim.Make(PrimitiveType.Cylinder, t, "Handle", Palette.Counter, new Vector3(0f, 0.1f, -0.1f), new Vector3(0.04f, 0.45f, 0.04f));
                handle.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                Prim.Make(PrimitiveType.Cube, t, "Head", Palette.Shelf, new Vector3(0f, 0.08f, 0.45f), new Vector3(0.42f, 0.07f, 0.2f));
                Prim.Make(PrimitiveType.Cube, t, "Fringe", Palette.Accent, new Vector3(0f, 0.035f, 0.5f), new Vector3(0.4f, 0.04f, 0.26f));
                break;
            }
            case WeaponKind.RiceBall:
                // Onigiri: a rounded white triangle (stacked ellipsoids) with a black seaweed band
                Prim.Make(PrimitiveType.Sphere, t, "RiceBase", Palette.Wall, new Vector3(0f, 0.13f, 0f), new Vector3(0.42f, 0.26f, 0.3f));
                Prim.Make(PrimitiveType.Sphere, t, "RiceTop", Palette.Wall, new Vector3(0f, 0.27f, 0f), new Vector3(0.28f, 0.22f, 0.26f));
                Prim.Make(PrimitiveType.Cube, t, "Nori", Palette.Shadow, new Vector3(0f, 0.08f, 0.01f), new Vector3(0.3f, 0.14f, 0.28f));
                Prim.Make(PrimitiveType.Sphere, t, "Plum", Palette.Props, new Vector3(0f, 0.3f, -0.12f), Vector3.one * 0.05f);
                break;
            case WeaponKind.CupNoodle:
                // Red cup, peeled-back white lid, yellow band, and a puff of steam
                Prim.Make(PrimitiveType.Cylinder, t, "Cup", Palette.Props, new Vector3(0f, 0.14f, 0f), new Vector3(0.3f, 0.14f, 0.3f));
                Prim.Make(PrimitiveType.Cylinder, t, "Band", Palette.Accent, new Vector3(0f, 0.14f, 0f), new Vector3(0.315f, 0.035f, 0.315f));
                Prim.Make(PrimitiveType.Cylinder, t, "Lid", Palette.Wall, new Vector3(0f, 0.285f, 0f), new Vector3(0.33f, 0.012f, 0.33f));
                Prim.Make(PrimitiveType.Sphere, t, "Steam1", Palette.Wall, new Vector3(0.04f, 0.38f, 0f), Vector3.one * 0.09f);
                Prim.Make(PrimitiveType.Sphere, t, "Steam2", Palette.Wall, new Vector3(-0.03f, 0.46f, 0.02f), Vector3.one * 0.07f);
                break;
            case WeaponKind.BananaMilk:
                // Squat pale-yellow jar with a white foil lid and a pink straw
                Prim.Make(PrimitiveType.Cylinder, t, "Jar", Palette.Milk, new Vector3(0f, 0.17f, 0f), new Vector3(0.3f, 0.17f, 0.3f));
                Prim.Make(PrimitiveType.Cylinder, t, "Label", Palette.Accent, new Vector3(0f, 0.16f, 0f), new Vector3(0.315f, 0.06f, 0.315f));
                Prim.Make(PrimitiveType.Cylinder, t, "Foil", Palette.Wall, new Vector3(0f, 0.345f, 0f), new Vector3(0.31f, 0.012f, 0.31f));
                var straw = Prim.Make(PrimitiveType.Cylinder, t, "Straw", Palette.Props, new Vector3(0.06f, 0.46f, 0f), new Vector3(0.025f, 0.12f, 0.025f));
                straw.transform.localRotation = Quaternion.Euler(0f, 0f, -18f);
                break;
            default: // Umbrella
            {
                var shaft = Prim.Make(PrimitiveType.Cylinder, t, "Shaft", Palette.Shadow, new Vector3(0f, 0.1f, 0f), new Vector3(0.03f, 0.5f, 0.03f));
                shaft.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var canopy = Prim.Make(PrimitiveType.Sphere, t, "Canopy", Palette.ShirtC, new Vector3(0f, 0.1f, 0.28f), new Vector3(0.5f, 0.3f, 0.5f));
                canopy.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                Prim.Make(PrimitiveType.Sphere, t, "Tip", Palette.Accent, new Vector3(0f, 0.1f, 0.58f), Vector3.one * 0.06f);
                break;
            }
        }
    }

    public void OnClicked()
    {
        Picked?.Invoke(this);
    }

    public void Equip()
    {
        equipped = true;
        if (col != null) col.enabled = false;
        transform.position = HeldPos;
        restRot = Quaternion.identity;
        transform.rotation = restRot;
    }

    public void Strike()
    {
        swing = 0.1f;
        side = -side;
    }

    void Update()
    {
        if (!equipped) return;

        swing = Mathf.Max(0f, swing - Time.deltaTime);
        Vector3 pos = HeldPos;
        Quaternion rot = restRot;

        if (swing > 0f)
        {
            switch (Kind)
            {
                case WeaponKind.Pos:
                    pos = new Vector3(0.25f, 1.2f, 2.1f);   // slams the chest/shoulder, keeps the face visible
                    rot = Quaternion.Euler(40f, 0f, 0f);
                    break;
                case WeaponKind.Mop:
                    pos = new Vector3(0.35f * side, 1.45f, 2.1f);
                    rot = Quaternion.Euler(0f, 35f * side, 0f);
                    break;
                case WeaponKind.RiceBall:
                    pos = new Vector3(0f, 1.3f, 2.15f);   // a squishy smack to the face area
                    rot = Quaternion.Euler(25f, 0f, 0f);
                    break;
                case WeaponKind.CupNoodle:
                    pos = new Vector3(0f, 1.6f, 2.15f);   // tipped over the head, pouring hot broth
                    rot = Quaternion.Euler(0f, 0f, 70f);
                    break;
                case WeaponKind.BananaMilk:
                    pos = new Vector3(0f, 1.45f, 2.15f);  // thrown straight at the face as "change"
                    rot = Quaternion.Euler(-35f, 0f, 15f);
                    break;
                default:
                    pos = new Vector3(0f, 1.5f, 2.3f);
                    rot = Quaternion.identity;
                    break;
            }
        }

        float k = 1f - Mathf.Exp(-32f * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, pos, k);
        transform.rotation = Quaternion.Slerp(transform.rotation, rot, k);
    }
}
