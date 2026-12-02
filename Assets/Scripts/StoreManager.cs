using System.Collections;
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

    public Customer CurrentCustomer { get { return current; } }
    public bool Exploding { get; private set; }

    // Run-wide progress (kept across restarts while the game is open)
    // (saved between sessions in Progress)
    public static int DayNumber
    {
        get { Progress.EnsureLoaded(); return Progress.Day; }
        set { Progress.EnsureLoaded(); Progress.Day = value; Progress.Save(); }
    }
    public static int TotalCoins
    {
        get { Progress.EnsureLoaded(); return Progress.Coins; }
        set { Progress.EnsureLoaded(); Progress.Coins = value; Progress.Save(); }
    }

    // The last day is a single fight against the Grand Master of Rude Customers.
    public bool FinalMode { get; private set; }
    public bool FinalWon { get; private set; }
    public bool FinalFailed { get; private set; }
    bool kingSpawned;

    // End-of-day stats. Stars/coins use the "star score" (explosions + patience), not checkout points.
    public int Explosions { get; private set; }
    public int PatientWins { get; private set; }
    public int BestCombo { get; private set; }
    public int ExplosionScore { get; private set; }
    public int PatienceScore { get; private set; }
    public int StarScore { get { return Score; } }   // brawl mode: stars come from the whole score
    public int Stars { get; private set; }
    public int CoinsEarned { get; private set; }
    public const int TwoStarScore = 8000;
    public const int ThreeStarScore = 16000;
    public const int ScorePerCoin = 20;
    public const float RestartDelay = 1.8f;

    /// <summary>The brawl reports the current combo so the HUD / results can show it.</summary>
    public void ReportCombo(int combo)
    {
        Combo = combo;
        BestCombo = Mathf.Max(BestCombo, combo);
    }

    /// <summary>A short taunt from the boss as it steps up to be beaten.</summary>
    public string Taunt(Customer c)
    {
        string[] lines;
        switch (c.Kind)
        {
            case CustomerKind.Messy: lines = MessyLines; break;
            case CustomerKind.Thrower: lines = ThrowerLines; break;
            case CustomerKind.Beggar: lines = BeggarLines; break;
            case CustomerKind.Drunk: lines = DrunkLines; break;
            case CustomerKind.NewBill: lines = NewBillLines; break;
            case CustomerKind.King: lines = KingLines; break;
            default: lines = RudeLines; break;
        }
        string line = lines[Random.Range(0, lines.Length)];
        Provoke(c, 0f, line);
        return line;
    }

    /// <summary>Called when the clerk snaps: clears the counter and freezes normal checkout.</summary>
    public void BeginExplosion()
    {
        Exploding = true;
        CancelChange();
        foreach (var item in activeItems)
        {
            if (item != null) Destroy(item.gameObject);
        }
        activeItems.Clear();
        remaining = 0;
        if (Pay != null) Pay.SetReady(false);
    }

    /// <summary>The customer has been launched: score it, free the counter and advance the line.</summary>
    public void FinishExplosion(Customer c, int points)
    {
        Score += points;
        Served++;
        Explosions++;
        Progress.TotalKos++;
        ExplosionScore += points;
        current = null;
        if (queue.Count > 0 && queue[0] == c) queue.RemoveAt(0); else queue.Remove(c);
        for (int i = 0; i < queue.Count; i++)
        {
            queue[i].WalkTo(Slots[i]);
        }
        if (MentalGauge.Instance != null) MentalGauge.Instance.End();
        Exploding = false;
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
    int spawnCount;

    // Rude-customer tuning (design: "Hanmal Gapjil" provokes on a steady beat, 15-25% each)
    const float FirstProvokeDelay = 1.2f;
    const float ProvokeInterval = 1.8f;
    const float LimitProvokeInterval = 1.0f;
    const float PatienceBonusScale = 60f;
    static readonly string[] RudeLines =
    {
        "빨리빨리 해!", "이거 왜 이렇게 오래 걸려?", "내가 누군지 알아?", "점장 불러와!", "나부터 계산해!"
    };
    static readonly string[] MessyLines =
    {
        "냠냠냠", "후루룩!", "*꺼억*", "어머, 흘렸네!", "소스 맛있다~", "쩝쩝"
    };
    static readonly string[] ThrowerLines =
    {
        "받아!", "거스름돈 필요 없어!", "돈이 말한다!", "돈비 내린다!", "팁이다!"
    };
    static readonly string[] BeggarLines =
    {
        "한 번만 봐주세요~", "천 원만요...", "배가 너무 고파요ㅠ", "이거 하나만 주세요~", "복 받으실 거예요!"
    };
    static readonly string[] DrunkLines =
    {
        "딸꾹! 한 잔 더!", "내가 누군 줄 알아~ 딸꾹", "여기 어디야~?", "야~ 한잔하자~", "으헤헤헤헤", "비틀비틀~"
    };
    static readonly string[] NewBillLines =
    {
        "신권으로 거슬러 주세요!", "접힌 돈은 싫어요!", "빳빳한 걸로요!"
    };
    static readonly string[] KingLines =
    {
        "내가 진상의 왕이다!", "무릎 꿇어라, 알바!", "감히 나를 건드려?", "이 가게는 내 거다!"
    };
    static readonly string[] NewBillChangeLines =
    {
        "더 새 돈으로요!", "구겨진 건 안 받아요!", "한 번 더 찾아봐요!", "신권 없어요?"
    };

    // New-bill customer: after paying, a tray of change appears and the crisp note must be picked.
    ChangeTray tray;
    bool changePhase;
    bool changeDone;
    public bool ChangePhase { get { return changePhase; } }

    const float SnatchSeconds = 1.4f;
    const int SnatchPenalty = 30;
    const float SnatchGaugeBump = 0.1f;
    int rudeSpawned;
    SpeechBubble lastBubble;

    void Awake()
    {
        Instance = this;
        Progress.EnsureLoaded();
        FinalMode = Progress.IsFinalDay;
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

        if (!FinalMode)
        {
            TimeLeft -= Time.deltaTime;
            if (TimeLeft <= 0f)
            {
                TimeLeft = 0f;
                EndDay();
                return;
            }
        }

        // the final day: the Grand Master walks in alone, and the day lasts exactly as long as that fight
        if (FinalMode)
        {
            if (!kingSpawned && Time.time >= nextSpawn)
            {
                kingSpawned = true;
                Spawn();
            }
            return;
        }

        if (queue.Count < Slots.Length && Time.time >= nextSpawn)
        {
            Spawn();
            // Most gaps are short; some are a quiet 8-12 s window for chores (design: idle time capped around 10-15 s).
            // Brawl mode: bosses keep coming, no quiet gaps.
            nextSpawn = Time.time + Random.Range(1.0f, 2.0f);
        }
    }

    void Spawn()
    {
        var go = new GameObject("Customer");
        go.transform.position = SpawnPoint;
        go.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // face the clerk (camera)
        var c = go.AddComponent<Customer>();
        // The second customer is always rude so the player meets the mechanic early; later ones 35% of the time.
        // The first three rude customers introduce each type in turn; after that it is random.
        // Brawl mode: every customer is a boss to beat up. The first six introduce each type in turn.
        spawnCount++;
        CustomerKind kind = rudeSpawned < 6 ? (CustomerKind)(rudeSpawned + 1) : (CustomerKind)Random.Range(1, 7);
        if (FinalMode) kind = CustomerKind.King;
        rudeSpawned++;
        var body = CharacterBuilder.Build(go.transform, Palette.RandomShirt(), Palette.RandomSkin(), kind);
        body.gameObject.AddComponent<Wobble>();
        if (kind == CustomerKind.Drunk) go.AddComponent<Sway>();
        c.Kind = kind;
        c.Body = body;
        c.Arrived += OnArrived;
        queue.Add(c);
        c.WalkTo(Slots[queue.Count - 1]);
    }

    void OnArrived(Customer c)
    {
        if (current == null && queue.Count > 0 && queue[0] == c)
        {
            BeginBrawl(c);
        }
    }

    /// <summary>Brawl mode: no checkout. The boss steps up, taunts, and the beating begins.</summary>
    void BeginBrawl(Customer c)
    {
        current = c;
        c.checkoutStart = Time.time;
        activeItems.Clear();
        remaining = 0;
        var brawl = ExplosionController.Instance;
        if (brawl != null) brawl.StartBrawl(c);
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
        Debug.Log("[Store] Checkout begins, items=" + n + " rude=" + c.IsRude);

        if (c.IsRude && MentalGauge.Instance != null)
        {
            MentalGauge.Instance.Begin();
            StartCoroutine(RudeRoutine(c));
        }
    }

    IEnumerator RudeRoutine(Customer c)
    {
        var gauge = MentalGauge.Instance;
        yield return new WaitForSeconds(c.Kind == CustomerKind.Thrower ? 0.9f : FirstProvokeDelay);
        int n = 0;
        while (current == c && !DayOver && !Exploding)
        {
            float add;
            float wait;
            string[] lines;
            switch (c.Kind)
            {
                case CustomerKind.Messy:
                    // Gets worse the longer he eats: bigger hits, shorter gaps, and every bite leaves a spill.
                    add = Mathf.Min(0.10f + 0.05f * n, 0.28f);
                    wait = Mathf.Max(0.9f, 2.4f - 0.3f * n);
                    lines = MessyLines;
                    Stain.Spill(transform);
                    Sfx.Play(Sfx.Id.Spill);
                    break;
                case CustomerKind.Thrower:
                    // Short, hard bursts of three throws, then a breather.
                    add = Random.Range(0.12f, 0.18f);
                    wait = n % 3 == 2 ? 2.0f : 0.45f;
                    lines = ThrowerLines;
                    MoneyBill.Spray(c.transform.position + new Vector3(0f, 1.3f, -0.3f), 5);
                    Sfx.Play(Sfx.Id.Bill, 0.9f, Random.Range(0.95f, 1.1f));
                    break;
                case CustomerKind.NewBill:
                    // Fussy about the change: nags while scanning, then faster once the change tray is out.
                    add = Random.Range(0.08f, 0.12f);
                    wait = changePhase ? 1.5f : 2.2f;
                    lines = changePhase ? NewBillChangeLines : NewBillLines;
                    break;
                case CustomerKind.Drunk:
                    // Unpredictable: gaps of 0.5-3.4 s, mostly small jabs with the odd sudden big one,
                    // and every outburst sends a few products crashing off the shelves behind him.
                    add = Random.value < 0.25f ? Random.Range(0.22f, 0.3f) : Random.Range(0.05f, 0.12f);
                    wait = Random.Range(0.5f, 3.4f);
                    lines = DrunkLines;
                    ShelfProduct.KnockDown(Random.Range(2, 4));
                    Sfx.Play(Sfx.Id.Crash, 0.9f, Random.Range(0.9f, 1.1f));
                    break;
                case CustomerKind.Beggar:
                    // Slow, clingy pleading; each plea swipes an item off the counter (scan it in time to save it).
                    add = Random.Range(0.08f, 0.12f);
                    wait = 2.6f;
                    lines = BeggarLines;
                    TrySnatchItem();
                    break;
                default:
                    add = Random.Range(0.15f, 0.25f);
                    wait = ProvokeInterval;
                    lines = RudeLines;
                    break;
            }

            Provoke(c, add, lines[Random.Range(0, lines.Length)]);
            n++;
            if (gauge.AtLimit) wait = Mathf.Min(wait, LimitProvokeInterval);
            yield return new WaitForSeconds(wait);
        }
    }

    void TrySnatchItem()
    {
        var candidates = new List<ItemView>();
        foreach (var item in activeItems)
        {
            if (item != null && item.gameObject.activeInHierarchy && !item.Scanned && !item.Snatching) candidates.Add(item);
        }
        if (candidates.Count == 0) return;

        var victim = candidates[Random.Range(0, candidates.Count)];
        victim.OnStolen += HandleItemStolen;
        // Slide toward the beggar's cup, hand height
        Vector3 target = new Vector3(victim.transform.position.x * 0.3f, 1.2f, 2.35f);
        victim.Snatch(target, SnatchSeconds);
    }

    void HandleItemStolen(ItemView item)
    {
        if (current == null || DayOver || Exploding) return;
        remaining--;
        Score = Mathf.Max(0, Score - SnatchPenalty);
        if (MentalGauge.Instance != null) MentalGauge.Instance.Add(SnatchGaugeBump);
        Sfx.Play(Sfx.Id.Provoke, 0.7f, 1.2f);
        Debug.Log("[Store] Item stolen! remaining=" + remaining + " score=" + Score);
        if (remaining <= 0 && Pay != null) Pay.SetReady(true);
    }

    void Provoke(Customer c, float amount, string line)
    {
        var gauge = MentalGauge.Instance;
        gauge.Add(amount);
        Sfx.Play(Sfx.Id.Provoke, 0.8f, Random.Range(0.92f, 1.08f));
        // Beside the head (customer is rotated 180 deg, so local -x is screen right): clear of the top HUD.
        // One bubble at a time: a new taunt replaces the old one instead of stacking on top of it.
        if (lastBubble != null) Destroy(lastBubble.gameObject);
        lastBubble = SpeechBubble.Create(c.transform, line, new Vector3(-1.15f, 1.5f, 0f), 1.4f);
        if (c.Body != null) StartCoroutine(AngryShake(c.Body, 0.3f));
        if (ViewController.Instance != null) ViewController.Instance.Shake(gauge.AtLimit ? 1.2f : 0.45f, 0.3f);
        Debug.Log("[Store] Provoke " + c.Kind + " \"" + line + "\" +" + amount.ToString("F2") + " gauge=" + gauge.Value.ToString("F2"));
    }

    IEnumerator AngryShake(Transform t, float seconds)
    {
        float left = seconds;
        while (left > 0f && t != null)
        {
            left -= Time.deltaTime;
            float k = Mathf.Clamp01(left / seconds);
            t.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 70f) * 7f * k);
            yield return null;
        }
        if (t != null) t.localRotation = Quaternion.identity;
    }

    void OnItemScanned(ItemView item)
    {
        if (current == null || DayOver) return;
        remaining--;
        if (remaining <= 0 && Pay != null) Pay.SetReady(true);
    }

    void OnPay()
    {
        if (current == null || remaining > 0 || DayOver || Exploding) return;

        // The picky customer wants crisp new-bill change first: put out the tray instead of finishing the sale.
        if (current.Kind == CustomerKind.NewBill && !changeDone)
        {
            BeginChange();
            return;
        }
        FinishCheckout();
    }

    void BeginChange()
    {
        changePhase = true;
        tray = ChangeTray.Create(itemRoot);
        tray.Success += OnChangeSuccess;
        tray.Wrong += OnChangeWrong;
        Debug.Log("[Store] Change tray out: pick the crisp new bill");
    }

    void OnChangeSuccess()
    {
        if (current == null || Exploding || DayOver) return;
        Sfx.Play(Sfx.Id.Pay);
        changeDone = true;
        CancelChange(keepDone: true);
        FinishCheckout();
    }

    void OnChangeWrong(ChangeBill bill)
    {
        if (current == null || Exploding || DayOver) return;
        Provoke(current, 0.1f, "그거 말고요!");
    }

    void CancelChange(bool keepDone = false)
    {
        if (tray != null) Destroy(tray.gameObject);
        tray = null;
        changePhase = false;
        if (!keepDone) changeDone = false;
    }

    void FinishCheckout()
    {
        changeDone = false;
        var c = current;
        float seconds = Time.time - c.checkoutStart;
        if (seconds <= FastCheckoutSeconds) Combo++; else Combo = 0;
        BestCombo = Mathf.Max(BestCombo, Combo);
        Score += 100 + 20 * Mathf.Min(Combo, 10);
        Served++;

        if (c.IsRude && MentalGauge.Instance != null)
        {
            // Kept your cool: patience bonus scales with how close the gauge got to snapping.
            int bonus = Mathf.RoundToInt(MentalGauge.Instance.Value * PatienceBonusScale);
            Score += bonus;
            PatienceScore += bonus;
            PatientWins++;
            Debug.Log("[Store] Patience bonus +" + bonus + " (gauge " + MentalGauge.Instance.Value.ToString("F2") + ")");
            MentalGauge.Instance.End();
        }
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

    /// <summary>Called when a boss fight and its launch are finished. The final boss ends the day (win or lose).</summary>
    public void BossDone(CustomerKind kind, bool cleared)
    {
        if (kind != CustomerKind.King || DayOver) return;
        if (cleared)
        {
            FinalWon = true;
            Progress.Cleared = true;
        }
        else
        {
            FinalFailed = true;   // he stays on the last day until he is beaten
        }
        EndDay();
    }

    void EndDay()
    {
        DayOver = true;
        dayOverAt = Time.time;
        if (Pay != null) Pay.SetReady(false);
        if (MentalGauge.Instance != null) MentalGauge.Instance.End();

        Stars = 1 + (StarScore >= TwoStarScore ? 1 : 0) + (StarScore >= ThreeStarScore ? 1 : 0);
        CoinsEarned = Mathf.RoundToInt(StarScore / (float)ScorePerCoin);
        TotalCoins += CoinsEarned;
        Debug.Log("[Store] Day over. Served=" + Served + " score=" + Score + " starScore=" + StarScore
                  + " stars=" + Stars + " coins=+" + CoinsEarned + " (total " + TotalCoins + ")");
    }

    public void Restart()
    {
        if (Time.time - dayOverAt < RestartDelay) return;
        if (!FinalFailed) DayNumber++;   // failing the final fight repeats the final day
        Progress.Save();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
