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
    const int MaxCleanStains = 4;

    // Stocking: crate next to the clerk's back shelf (world space, behind the camera)
    static readonly Vector3[] CrateSpots =
    {
        new Vector3(0.55f, 1.17f, -1.5f),
        new Vector3(0.85f, 1.17f, -1.5f),
        new Vector3(1.15f, 1.17f, -1.5f)
    };
    // Cleaning: spills on the counter top (used when there are no leftover spills)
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
    readonly List<Stain> taskStains = new List<Stain>();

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

        if (active == Kind.Clean)
        {
            // Stains can also vanish another way (e.g. a mop sweep); the chore is done when none are left.
            taskStains.RemoveAll(s => s == null);
            if (taskStains.Count == 0) Complete();
            return;
        }

        if (active == Kind.None && Time.time >= cooldownUntil && store.IsIdle
            && store.SecondsToNextCustomer > MinQuietSeconds)
        {
            // Leftover spills from messy customers always come first.
            Kind next = Stain.All.Count > 0 ? Kind.Clean : (Random.value < 0.5f ? Kind.Stock : Kind.Clean);
            Begin(next);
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
                item.Placed += OnStockPlaced;
                spawned.Add(item.gameObject);
            }
            Hint = "STOCK THE SHELF  -  SPACE TO TURN";
        }
        else
        {
            taskStains.Clear();
            if (Stain.All.Count > 0)
            {
                // Wipe up what the customers left behind.
                foreach (var s in Stain.All)
                {
                    if (taskStains.Count >= MaxCleanStains) break;
                    taskStains.Add(s);
                }
            }
            else
            {
                for (int i = 0; i < StainSpots.Length; i++)
                {
                    var stain = Stain.Create(root, StainSpots[i], Random.Range(0.85f, 1.15f));
                    spawned.Add(stain.gameObject);
                    taskStains.Add(stain);
                }
            }
            foreach (var s in taskStains) s.Cleaned += OnStainCleaned;
            Hint = "WIPE THE SPILLS  -  HOLD CLICK AND SCRUB";
        }
        Debug.Log("[Tasks] Begin " + kind);
    }

    void OnStockPlaced(StockItem _)
    {
        if (active != Kind.Stock) return;
        remaining--;
        if (remaining <= 0) Complete();
    }

    void OnStainCleaned(Stain s)
    {
        taskStains.Remove(s);
        // Completion is detected in Update once the list is empty.
    }

    void Complete()
    {
        Debug.Log("[Tasks] Complete " + active);
        var store = StoreManager.Instance;
        if (store != null) store.AddScore(TaskBonus);
        Finish();
    }

    void Finish()
    {
        foreach (var slot in ShelfSlot.All) slot.Close();
        taskStains.Clear();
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
