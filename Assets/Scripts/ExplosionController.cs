using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The explosion: pick a store item as a weapon (slow-mo, 1 s), mash Space 8-12 times, land the finisher click,
/// then the customer is launched. Score = gauge% + 2 per hit (max 24) + 20 finisher + 15 matchup.
/// </summary>
public class ExplosionController : MonoBehaviour
{
    public static ExplosionController Instance { get; private set; }

    public enum Phase { Idle, Select, Barrage, Finisher, Launch }

    public Phase CurrentPhase { get; private set; }
    public string CenterText { get; private set; }
    public float Flash { get; private set; }
    public bool Active { get { return CurrentPhase != Phase.Idle; } }

    /// <summary>Test hook: feeds the inputs a player would give (used only by automated play-tests).</summary>
    public bool SimulateInput;
    public int SimulatedPick = 1;
    public float SimulatedPickDelay = 0.2f;

    const float SelectSeconds = 1.0f;
    const float BarrageSeconds = 4.0f;
    const float FinisherWindow = 0.6f;
    const int FinisherBonus = 20;
    const int MatchupBonus = 15;
    const int MaxHitPoints = 24;

    static readonly Vector3[] PropSpots =
    {
        new Vector3(-1.375f, 1.1f, 1.6f),
        new Vector3(-0.825f, 1.1f, 1.6f),
        new Vector3(-0.275f, 1.1f, 1.6f),
        new Vector3(0.275f, 1.1f, 1.6f),
        new Vector3(0.825f, 1.1f, 1.6f),
        new Vector3(1.375f, 1.1f, 1.6f)
    };
    static readonly WeaponKind[] Kinds =
    {
        WeaponKind.Pos, WeaponKind.Mop, WeaponKind.Umbrella, WeaponKind.RiceBall, WeaponKind.CupNoodle, WeaponKind.BananaMilk
    };

    float nextSimHit;

    void Awake()
    {
        Instance = this;
        CenterText = "";
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        Time.timeScale = 1f;
    }

    void Update()
    {
        if (Flash > 0f) Flash = Mathf.MoveTowards(Flash, 0f, Time.unscaledDeltaTime * 3f);
        if (CurrentPhase != Phase.Idle) return;

        var kb = Keyboard.current;
        if (kb != null && kb.eKey.wasPressedThisFrame) TryStart();
    }

    /// <summary>True if the explosion could start right now (gauge open, rude customer at the counter).</summary>
    public bool CanStart()
    {
        var store = StoreManager.Instance;
        var gauge = MentalGauge.Instance;
        if (store == null || gauge == null || CurrentPhase != Phase.Idle) return false;
        var c = store.CurrentCustomer;
        return !store.DayOver && gauge.CanExplode && c != null && c.IsRude;
    }

    public bool TryStart()
    {
        if (!CanStart()) return false;
        StartCoroutine(Run(StoreManager.Instance.CurrentCustomer));
        return true;
    }

    bool SpacePressed()
    {
        if (SimulateInput)
        {
            if (Time.time < nextSimHit) return false;
            nextSimHit = Time.time + 0.18f;
            return true;
        }
        var kb = Keyboard.current;
        return kb != null && kb.spaceKey.wasPressedThisFrame;
    }

    static bool ClickPressed()
    {
        var m = Mouse.current;
        return m != null && m.leftButton.wasPressedThisFrame;
    }

    IEnumerator Run(Customer c)
    {
        var store = StoreManager.Instance;
        var gauge = MentalGauge.Instance;
        store.BeginExplosion();
        if (ViewController.Instance != null) ViewController.Instance.FaceCounter();
        float gaugeValue = gauge.Value;

        // ---- 1. Pick a weapon (slow-mo, 1 real second) ----
        CurrentPhase = Phase.Select;
        CenterText = "무기를 고르세요!\n<size=50%>1 포스기  2 대걸레  3 우산  4 삼각김밥  5 컵라면  6 바나나우유</size>";
        Sfx.Play(Sfx.Id.Select);
        Time.timeScale = 0.25f;

        var props = new WeaponProp[Kinds.Length];
        WeaponProp picked = null;
        for (int i = 0; i < props.Length; i++)
        {
            props[i] = WeaponProp.Create(transform, Kinds[i], PropSpots[i]);
            props[i].Picked += p => { if (picked == null) picked = p; };
        }

        float t = 0f;
        while (t < SelectSeconds && picked == null && !store.DayOver)
        {
            t += Time.unscaledDeltaTime;
            var kb = Keyboard.current;
            if (SimulateInput)
            {
                if (t > SimulatedPickDelay) picked = props[Mathf.Clamp(SimulatedPick, 1, Kinds.Length) - 1];
            }
            else if (kb != null)
            {
                if (kb.digit1Key.wasPressedThisFrame) picked = props[0];
                else if (kb.digit2Key.wasPressedThisFrame) picked = props[1];
                else if (kb.digit3Key.wasPressedThisFrame) picked = props[2];
                else if (kb.digit4Key.wasPressedThisFrame) picked = props[3];
                else if (kb.digit5Key.wasPressedThisFrame) picked = props[4];
                else if (kb.digit6Key.wasPressedThisFrame) picked = props[5];
            }
            yield return null;
        }
        Time.timeScale = 1f;
        foreach (var p in props)
        {
            if (p != picked) Destroy(p.gameObject);
        }
        if (picked != null) picked.Equip();
        WeaponKind weapon = picked != null ? picked.Kind : WeaponKind.None;

        // ---- 2. Barrage: mash Space ----
        CurrentPhase = Phase.Barrage;
        int target = Random.Range(8, 13);
        int hits = 0;
        float bt = 0f;
        Vector3 hitPoint = c.transform.position + new Vector3(0f, 1.6f, -0.35f);
        while (bt < BarrageSeconds && hits < target && !store.DayOver)
        {
            bt += Time.deltaTime;
            CenterText = "스페이스를 연타!\n" + hits + " / " + target;
            if (SpacePressed())
            {
                hits++;
                OnHit(c, picked, weapon, hitPoint, hits);
            }
            yield return null;
        }

        // ---- 3. Finisher: click when the prompt appears ----
        bool finisherOk = false;
        if (hits >= target && !store.DayOver)
        {
            CurrentPhase = Phase.Finisher;
            Time.timeScale = 0.2f;
            CenterText = "";
            bool early = false;
            float wait = Random.Range(0.3f, 0.7f);
            float w = 0f;
            while (w < wait)
            {
                w += Time.unscaledDeltaTime;
                if (!SimulateInput && ClickPressed()) early = true;
                yield return null;
            }
            CenterText = "지금 클릭!";
            float ww = 0f;
            while (ww < FinisherWindow && !early)
            {
                ww += Time.unscaledDeltaTime;
                if (SimulateInput ? ww > 0.15f : ClickPressed())
                {
                    finisherOk = true;
                    Sfx.Play(Sfx.Id.Finisher);
                    break;
                }
                yield return null;
            }
            Time.timeScale = 1f;
        }

        // ---- 4. Launch ----
        CurrentPhase = Phase.Launch;
        bool matchup = IsMatchup(weapon, c.Kind);
        int points = Mathf.RoundToInt(gaugeValue * 100f)
                     + Mathf.Min(hits * 2, MaxHitPoints)
                     + (finisherOk ? FinisherBonus : 0)
                     + (matchup ? MatchupBonus : 0);
        Debug.Log("[Boom] weapon=" + weapon + " hits=" + hits + "/" + target + " finisher=" + finisherOk
                  + " matchup=" + matchup + " points=" + points);

        Flash = 1f;
        Sfx.Play(Sfx.Id.Boom);
        if (ViewController.Instance != null)
        {
            ViewController.Instance.Shake(3f, 0.45f);
            ViewController.Instance.Kick(9f);
        }
        BurstPiece.Spawn(hitPoint, Palette.Accent, 24, 7f);
        if (matchup) ApplyMatchupEffect(c.Kind, hitPoint);
        CenterText = (matchup ? MatchupText(c.Kind) + "\n" : "") + "쾅!  +" + points;
        store.FinishExplosion(c, points);
        yield return LaunchCustomer(c);

        yield return new WaitForSeconds(0.9f);
        CenterText = "";
        if (picked != null) Destroy(picked.gameObject);
        CurrentPhase = Phase.Idle;
    }

    // Each boss has one weak spot: POS vs the suit, mop vs the messy eater, umbrella vs the cash thrower.
    static bool IsMatchup(WeaponKind weapon, CustomerKind kind)
    {
        return (weapon == WeaponKind.Pos && kind == CustomerKind.Gapjil)
            || (weapon == WeaponKind.Mop && kind == CustomerKind.Messy)
            || (weapon == WeaponKind.Umbrella && kind == CustomerKind.Thrower)
            || (weapon == WeaponKind.RiceBall && kind == CustomerKind.Beggar)
            || (weapon == WeaponKind.CupNoodle && kind == CustomerKind.Drunk)
            || (weapon == WeaponKind.BananaMilk && kind == CustomerKind.NewBill);
    }

    static string MatchupText(CustomerKind kind)
    {
        switch (kind)
        {
            case CustomerKind.Messy: return "싹쓸이!";
            case CustomerKind.Thrower: return "돈벼락!";
            case CustomerKind.Beggar: return "든든한 한 끼!";
            case CustomerKind.Drunk: return "해장 완료!";
            case CustomerKind.NewBill: return "잔돈은 우유로!";
            default: return "영수증 슬램!";
        }
    }

    static void ApplyMatchupEffect(CustomerKind kind, Vector3 hitPoint)
    {
        switch (kind)
        {
            case CustomerKind.Messy:
                Stain.ClearAll(); // the mop wipes the whole counter
                BurstPiece.Spawn(hitPoint, Palette.ShirtB, 22, 6f);
                break;
            case CustomerKind.Thrower:
                MoneyBill.Fountain(hitPoint, 40);
                break;
            case CustomerKind.Beggar:
                BurstPiece.Spawn(hitPoint, Palette.Wall, 34, 6.5f); // a burst of rice grains
                break;
            case CustomerKind.NewBill:
                BurstPiece.Spawn(hitPoint, Palette.Milk, 36, 6.5f); // a milky splash
                MoneyBill.Fountain(hitPoint, 14);                   // and the crumpled change flies everywhere
                break;
            case CustomerKind.Drunk:
                BurstPiece.Spawn(hitPoint, Palette.SkinB, 30, 6f);  // hot broth splash
                ShelfProduct.RestoreAll();                          // sobered up: the shelves are tidy again
                break;
            default:
                BurstPiece.Spawn(hitPoint, Palette.Wall, 22, 6f); // flying receipts
                break;
        }
    }

    void OnHit(Customer c, WeaponProp weapon, WeaponKind kind, Vector3 hitPoint, int hitNumber)
    {
        if (weapon != null) weapon.Strike();
        Color spark = kind == WeaponKind.Mop ? Palette.ShirtB
            : (kind == WeaponKind.Umbrella ? Palette.ShirtC
            : (kind == WeaponKind.RiceBall ? Palette.Wall
            : (kind == WeaponKind.CupNoodle ? Palette.SkinB
            : (kind == WeaponKind.BananaMilk ? Palette.Milk : Palette.Accent))));
        BurstPiece.Spawn(hitPoint, spark, 6);
        if (ViewController.Instance != null)
        {
            ViewController.Instance.Shake(0.9f, 0.12f);
            ViewController.Instance.Kick(2.5f);
        }

        // Sound climbs in pitch as the combo builds; each weapon has its own voice.
        Sfx.Id sfx = kind == WeaponKind.Mop ? Sfx.Id.HitMop
            : (kind == WeaponKind.Umbrella ? Sfx.Id.HitUmbrella
            : (kind == WeaponKind.RiceBall ? Sfx.Id.HitRice
            : (kind == WeaponKind.CupNoodle ? Sfx.Id.HitNoodle
            : (kind == WeaponKind.BananaMilk ? Sfx.Id.HitMilk : Sfx.Id.HitPos))));
        Sfx.Play(sfx, 1f, 0.9f + 0.025f * hitNumber + Random.Range(-0.03f, 0.03f));

        // Comic impact word, a different one per weapon
        string[] words = kind == WeaponKind.Mop ? MopWords
            : (kind == WeaponKind.Umbrella ? UmbrellaWords
            : (kind == WeaponKind.RiceBall ? RiceWords
            : (kind == WeaponKind.CupNoodle ? NoodleWords
            : (kind == WeaponKind.BananaMilk ? MilkWords : (kind == WeaponKind.Pos ? PosWords : FistWords)))));
        // Alternate sides of the face, at face height, so words never pile up or run off the top of the screen.
        float side = hitNumber % 2 == 0 ? 1f : -1f;
        Vector3 wordPos = hitPoint + new Vector3(side * Random.Range(0.6f, 0.85f), Random.Range(-0.4f, -0.05f), -0.5f);
        FloatingWord.Spawn(words[Random.Range(0, words.Length)], wordPos, Palette.Props, 0.4f, 1f);

        // Tiny hit-stop on every third hit for crunch
        if (hitNumber % 3 == 0) StartCoroutine(HitStop(0.045f));
        if (c != null)
        {
            c.transform.position += Vector3.forward * 0.03f; // knocked back a little more each hit
            if (c.Body != null) StartCoroutine(HitReact(c.Body));
        }
    }

    static readonly string[] PosWords = { "철커덩!", "딸깍!", "삐빅!" };
    static readonly string[] MopWords = { "철썩!", "찰싹!", "쓱싹!" };
    static readonly string[] UmbrellaWords = { "휙!", "퍽!", "콕!" };
    static readonly string[] FistWords = { "퍽!", "빡!", "꽝!" };
    static readonly string[] RiceWords = { "쿵!", "꾹!", "철퍼덕!" };
    static readonly string[] NoodleWords = { "촤악!", "후루룩!", "뜨거워!" };
    static readonly string[] MilkWords = { "쭈욱!", "꿀꺽!", "퍽!" };

    IEnumerator HitStop(float seconds)
    {
        if (CurrentPhase != Phase.Barrage) yield break;
        Time.timeScale = 0.05f;
        float t = 0f;
        while (t < seconds)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        if (CurrentPhase == Phase.Barrage) Time.timeScale = 1f;
    }

    IEnumerator HitReact(Transform body)
    {
        float t = 0f;
        const float dur = 0.12f;
        float roll = Random.Range(-9f, 9f);
        while (t < dur && body != null)
        {
            t += Time.deltaTime;
            float k = 1f - Mathf.Clamp01(t / dur);
            body.localRotation = Quaternion.Euler(0f, 0f, roll * k);
            body.localScale = new Vector3(1f + 0.1f * k, 1f - 0.1f * k, 1f + 0.1f * k);
            yield return null;
        }
        if (body != null)
        {
            body.localRotation = Quaternion.identity;
            body.localScale = Vector3.one;
        }
    }

    IEnumerator LaunchCustomer(Customer c)
    {
        if (c == null) yield break;
        c.enabled = false;
        var sway = c.GetComponent<Sway>();
        if (sway != null) Destroy(sway); // stop swaying so the launch spin isn't fought
        Vector3 v = new Vector3(Random.value < 0.5f ? -6f : 6f, 8f, 2f);
        Vector3 spin = new Vector3(Random.Range(-360f, 360f), Random.Range(-360f, 360f), Random.Range(-540f, 540f));
        float t = 0f;
        while (t < 1.4f && c != null)
        {
            t += Time.deltaTime;
            v.y -= 18f * Time.deltaTime;
            c.transform.position += v * Time.deltaTime;
            c.transform.Rotate(spin * Time.deltaTime);
            yield return null;
        }
        if (c != null) Destroy(c.gameObject);
    }
}
