using System.Collections.Generic;
using UnityEngine;

/// <summary>Gives the clerk chores (stock the shelf, clean the counter) during quiet moments between customers.</summary>
public class IdleTasks : MonoBehaviour
{
    public static IdleTasks Instance { get; private set; }

    public string Hint { get; private set; }

    enum Kind { None, Stock, Clean }

    const int TaskBonus = 50;
    const float MinQuietSeconds = 4f;

    // Stocking: crate next to the clerk's back shelf (world space, behind the camera)
    static readonly Vector3[] CrateSpots =
    {
        new Vector3(0.55f, 1.17f, -1.5f),
        new Vector3(0.85f, 1.17f, -1.5f),
        new Vector3(1.15f, 1.17f, -1.5f)
    };
    // Cleaning: spills on the counter top
    static readonly Vector3[] StainSpots =
    {
        new Vector3(-0.8f, 1.072f, 1.7f),
        new Vector3(-0.05f, 1.072f, 1.62f),
        new Vector3(0.7f, 1.072f, 1.7f)
    };

    Kind active = Kind.None;
    int remaining;
    float cooldownUntil;
    Transform root;
    readonly List<GameObject> spawned = new List<GameObject>();

    void Awake()
    {
        Instance = this;
        Hint = "";
        root = new GameObject("TaskObjects").transform;
        root.SetParent(transform, false);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        var store = StoreManager.Instance;
        if (store == null) return;

        if (store.DayOver)
        {
            if (active != Kind.None) Abort();
            return;
        }

        if (active == Kind.None && Time.time >= cooldownUntil && store.IsIdle
            && store.SecondsToNextCustomer > MinQuietSeconds)
        {
            Begin(Random.value < 0.5f ? Kind.Stock : Kind.Clean);
        }
    }

    void Begin(Kind kind)
    {
        ClearSpawned();
        active = kind;
        remaining = 3;

        if (kind == Kind.Stock)
        {
            Color[] colors = { Palette.Props, Palette.ShirtB, Palette.Accent, Palette.ShirtC };
            foreach (var slot in ShelfSlot.All) slot.Reset();
            for (int i = 0; i < remaining; i++)
            {
                var item = StockItem.Create(root, colors[Random.Range(0, colors.Length)], CrateSpots[i]);
                item.Placed += OnPartDone;
                spawned.Add(item.gameObject);
            }
            Hint = "STOCK THE SHELF  -  SPACE TO TURN";
        }
        else
        {
            for (int i = 0; i < remaining; i++)
            {
                var stain = Stain.Create(root, StainSpots[i], Random.Range(0.85f, 1.15f));
                stain.Cleaned += OnPartDone;
                spawned.Add(stain.gameObject);
            }
            Hint = "WIPE THE SPILLS  -  HOLD CLICK AND SCRUB";
        }
        Debug.Log("[Tasks] Begin " + kind);
    }

    void OnPartDone(Object _)
    {
        if (active == Kind.None) return;
        remaining--;
        if (remaining > 0) return;

        Debug.Log("[Tasks] Complete " + active);
        var store = StoreManager.Instance;
        if (store != null) store.AddScore(TaskBonus);
        Finish();
    }

    void Finish()
    {
        foreach (var slot in ShelfSlot.All) slot.Close();
        active = Kind.None;
        Hint = "";
        cooldownUntil = Time.time + 2f;
    }

    void Abort()
    {
        ClearSpawned();
        Finish();
    }

    void ClearSpawned()
    {
        foreach (var go in spawned)
        {
            if (go != null) Destroy(go);
        }
        spawned.Clear();
    }
}
