using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Runs one day: spawns customers, queues them, drives checkout, tracks score and combo.</summary>
public class StoreManager : MonoBehaviour
{
    public static StoreManager Instance { get; private set; }

    public PayButton Pay;
    public float DayLength = 120f;
    public float FastCheckoutSeconds = 4.5f;

    public float TimeLeft { get; private set; }
    public int Score { get; private set; }
    public int Combo { get; private set; }
    public int Served { get; private set; }
    public bool DayOver { get; private set; }

    /// <summary>True when nobody is in the store and the clerk is free for chores.</summary>
    public bool IsIdle { get { return !DayOver && queue.Count == 0 && current == null; } }
    public float SecondsToNextCustomer { get { return Mathf.Max(0f, nextSpawn - Time.time); } }

    public void AddScore(int points)
    {
        Score += points;
    }

    // First-person set: camera at z=0, counter at z~1.45, the customer being served stands across it.
    static readonly Vector3 SpawnPoint = new Vector3(-9f, 0f, 4.8f);
    static readonly Vector3[] Slots =
    {
        new Vector3(0f, 0f, 2.7f),
        new Vector3(-1.8f, 0f, 3.9f),
        new Vector3(-3.4f, 0f, 5.0f)
    };
    static readonly Vector3 ExitPoint = new Vector3(9f, 0f, 2.7f);
    static readonly Vector3[] ItemSpots =
    {
        new Vector3(-0.9f, 1.07f, 1.3f),
        new Vector3(-0.35f, 1.07f, 1.3f),
        new Vector3(0.2f, 1.07f, 1.3f)
    };

    readonly List<Customer> queue = new List<Customer>();
    readonly List<ItemView> activeItems = new List<ItemView>();
    Customer current;
    int remaining;
    float nextSpawn;
    float dayOverAt;
    Transform itemRoot;

    void Awake()
    {
        Instance = this;
        TimeLeft = DayLength;
        itemRoot = new GameObject("Items").transform;
        itemRoot.SetParent(transform, false);
    }

    void Start()
    {
        if (Pay != null) Pay.Pressed += OnPay;
        nextSpawn = Time.time + 0.8f;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (DayOver) return;

        TimeLeft -= Time.deltaTime;
        if (TimeLeft <= 0f)
        {
            TimeLeft = 0f;
            EndDay();
            return;
        }

        if (queue.Count < Slots.Length && Time.time >= nextSpawn)
        {
            Spawn();
            // Most gaps are short; some are a quiet 8-12 s window for chores (design: idle time capped around 10-15 s).
            nextSpawn = Time.time + (Random.value < 0.4f ? Random.Range(8f, 12f) : Random.Range(2.5f, 4.5f));
        }
    }

    void Spawn()
    {
        var go = new GameObject("Customer");
        go.transform.position = SpawnPoint;
        go.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // face the clerk (camera)
        var c = go.AddComponent<Customer>();
        var body = CharacterBuilder.Build(go.transform, Palette.RandomShirt(), Palette.RandomSkin());
        body.gameObject.AddComponent<Wobble>();
        c.Arrived += OnArrived;
        queue.Add(c);
        c.WalkTo(Slots[queue.Count - 1]);
    }

    void OnArrived(Customer c)
    {
        if (current == null && queue.Count > 0 && queue[0] == c)
        {
            BeginCheckout(c);
        }
    }

    void BeginCheckout(Customer c)
    {
        current = c;
        c.checkoutStart = Time.time;
        if (ViewController.Instance != null) ViewController.Instance.FaceCounter();
        int n = Random.Range(2, 4);
        remaining = n;
        activeItems.Clear();
        for (int i = 0; i < n; i++)
        {
            var item = ItemView.Create(itemRoot, Random.Range(0, 3), ItemSpots[i]);
            item.OnScanned += OnItemScanned;
            activeItems.Add(item);
        }
        if (Pay != null) Pay.SetReady(false);
        Debug.Log("[Store] Checkout begins, items=" + n);
    }

    void OnItemScanned(ItemView item)
    {
        if (current == null || DayOver) return;
        remaining--;
        if (remaining <= 0 && Pay != null) Pay.SetReady(true);
    }

    void OnPay()
    {
        if (current == null || remaining > 0 || DayOver) return;

        var c = current;
        float seconds = Time.time - c.checkoutStart;
        if (seconds <= FastCheckoutSeconds) Combo++; else Combo = 0;
        Score += 100 + 20 * Mathf.Min(Combo, 10);
        Served++;
        Debug.Log("[Store] Paid in " + seconds.ToString("F2") + "s combo=" + Combo + " score=" + Score);

        foreach (var item in activeItems)
        {
            if (item != null) Destroy(item.gameObject);
        }
        activeItems.Clear();

        current = null;
        queue.RemoveAt(0);
        c.Leave(ExitPoint);
        for (int i = 0; i < queue.Count; i++)
        {
            queue[i].WalkTo(Slots[i]);
        }
    }

    void EndDay()
    {
        DayOver = true;
        dayOverAt = Time.time;
        if (Pay != null) Pay.SetReady(false);
        Debug.Log("[Store] Day over. Served=" + Served + " score=" + Score);
    }

    public void Restart()
    {
        if (Time.time - dayOverAt < 1f) return;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
