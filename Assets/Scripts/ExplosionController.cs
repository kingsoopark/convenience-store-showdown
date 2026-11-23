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

    const float SelectSeconds = 1.0f;
    const float BarrageSeconds = 4.0f;
    const float FinisherWindow = 0.6f;
    const int FinisherBonus = 20;
    const int MatchupBonus = 15;
    const int MaxHitPoints = 24;

    static readonly Vector3[] PropSpots =
    {
        new Vector3(-0.8f, 1.1f, 1.2f),
        new Vector3(0f, 1.1f, 1.2f),
        new Vector3(0.8f, 1.1f, 1.2f)
    };
    static readonly WeaponKind[] Kinds = { WeaponKind.Pos, WeaponKind.Mop, WeaponKind.Umbrella };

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
        CenterText = "PICK A WEAPON!\n1 POS   2 MOP   3 UMBRELLA";
        Time.timeScale = 0.25f;

        var props = new WeaponProp[3];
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
                if (t > 0.2f) picked = props[Mathf.Clamp(SimulatedPick, 1, 3) - 1];
            }
            else if (kb != null)
            {
                if (kb.digit1Key.wasPressedThisFrame) picked = props[0];
                else if (kb.digit2Key.wasPressedThisFrame) picked = props[1];
                else if (kb.digit3Key.wasPressedThisFrame) picked = props[2];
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
            CenterText = "MASH SPACE!\n" + hits + " / " + target;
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
            CenterText = "CLICK NOW!";
            float ww = 0f;
            while (ww < FinisherWindow && !early)
            {
                ww += Time.unscaledDeltaTime;
                if (SimulateInput ? ww > 0.15f : ClickPressed())
                {
                    finisherOk = true;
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
        if (ViewController.Instance != null) ViewController.Instance.Shake(3f, 0.45f);
        BurstPiece.Spawn(hitPoint, Palette.Accent, 24, 7f);
        if (matchup) ApplyMatchupEffect(c.Kind, hitPoint);
        CenterText = (matchup ? MatchupText(c.Kind) + "\n" : "") + "BOOM!  +" + points;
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
            || (weapon == WeaponKind.Umbrella && kind == CustomerKind.Thrower);
    }

    static string MatchupText(CustomerKind kind)
    {
        switch (kind)
        {
            case CustomerKind.Messy: return "CLEAN SWEEP!";
            case CustomerKind.Thrower: return "MONEY SHOWER!";
            default: return "RECEIPT SLAM!";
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
            default:
                BurstPiece.Spawn(hitPoint, Palette.Wall, 22, 6f); // flying receipts
                break;
        }
    }

    void OnHit(Customer c, WeaponProp weapon, WeaponKind kind, Vector3 hitPoint, int hitNumber)
    {
        if (weapon != null) weapon.Strike();
        Color spark = kind == WeaponKind.Mop ? Palette.ShirtB : (kind == WeaponKind.Umbrella ? Palette.ShirtC : Palette.Accent);
        BurstPiece.Spawn(hitPoint, spark, 6);
        if (ViewController.Instance != null) ViewController.Instance.Shake(0.9f, 0.12f);
        if (c != null)
        {
            c.transform.position += Vector3.forward * 0.03f; // knocked back a little more each hit
            if (c.Body != null) StartCoroutine(HitReact(c.Body));
        }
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
