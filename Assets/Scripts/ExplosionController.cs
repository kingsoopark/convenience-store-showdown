using System.Collections;
using UnityEngine;

/// <summary>
/// Orchestrates one "beat up the boss" moment in the store: the boss steps up and taunts, the clerk's mind snaps
/// into an imagined fighting game (FightStage), and afterwards the real boss is launched out of the shop.
/// </summary>
public class ExplosionController : MonoBehaviour
{
    public static ExplosionController Instance { get; private set; }

    public enum Phase { Idle, Taunt, Brawl, Launch }

    public Phase CurrentPhase { get; private set; }
    public string CenterText { get; private set; }
    public float Flash { get; private set; }
    public bool Active { get { return CurrentPhase != Phase.Idle; } }

    const float TauntSeconds = 0.8f;

    static readonly Vector3 HitOffset = new Vector3(0f, 1.6f, -0.35f);

    void Awake()
    {
        Instance = this;
        CenterText = "";
        gameObject.AddComponent<FightStage>();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        Time.timeScale = 1f;
    }

    void Update()
    {
        if (Flash > 0f) Flash = Mathf.MoveTowards(Flash, 0f, Time.unscaledDeltaTime * 3f);
    }

    public void FlashNow(float amount)
    {
        Flash = Mathf.Max(Flash, amount);
    }

    /// <summary>Kept for the HUD: the fight starts by itself, so there is never an "explode" prompt.</summary>
    public bool CanStart() { return false; }

    /// <summary>A boss reached the counter: start as soon as the previous one has fully wrapped up.</summary>
    public void StartBrawl(Customer c)
    {
        StartCoroutine(BrawlWhenFree(c));
    }

    IEnumerator BrawlWhenFree(Customer c)
    {
        while (CurrentPhase != Phase.Idle) yield return null;
        yield return Run(c);
    }

    IEnumerator Run(Customer c)
    {
        var store = StoreManager.Instance;
        if (c == null || store == null || store.DayOver) yield break;

        store.BeginExplosion();
        if (ViewController.Instance != null) ViewController.Instance.FaceCounter();

        // ---- 1. A quick taunt: this is what finally makes the clerk snap ----
        CurrentPhase = Phase.Taunt;
        CenterText = "";
        string line = store.Taunt(c);
        // the boss acts out their line (slams the counter, hurls cash, chows down...) before the fight begins
        yield return TauntAct.Perform(c, line);
        float tw = 0f;
        while (tw < 0.25f && !store.DayOver)
        {
            tw += Time.deltaTime;
            yield return null;
        }

        // ---- 2. The imagined fighting game ----
        CurrentPhase = Phase.Brawl;
        var result = new FightResult();
        yield return FightStage.Instance.Fight(c.Kind, result);

        // ---- 3. Back in the store: the real boss is launched too ----
        CurrentPhase = Phase.Launch;
        Vector3 hitPoint = c.transform.position + HitOffset;
        Debug.Log("[Fight] boss=" + c.Kind + " hits=" + result.Hits + " bestCombo=" + result.BestCombo + " seqs=" + result.Sequences
                  + " time=" + result.Seconds.ToString("F1") + " cleared=" + result.Cleared + " points=" + result.Points);

        Flash = 1f;
        Sfx.Play(Sfx.Id.Boom);
        if (ViewController.Instance != null)
        {
            ViewController.Instance.Shake(3f, 0.45f);
            ViewController.Instance.Kick(9f);
        }
        BurstPiece.Spawn(hitPoint, Palette.Accent, 24, 7f);
        if (result.Cleared) ApplyMatchupEffect(c.Kind, hitPoint);
        CenterText = (result.Cleared ? MatchupText(c.Kind) + "\n" : "") + "+" + result.Points;
        store.ReportCombo(result.BestCombo);
        CustomerKind kind = c.Kind;
        store.FinishExplosion(c, result.Points);
        yield return LaunchCustomer(c);

        yield return new WaitForSeconds(0.4f);
        CenterText = "";
        CurrentPhase = Phase.Idle;
        store.BossDone(kind, result.Cleared);   // the final boss ends the day, win or lose
    }

    // Each boss has one weak spot: POS vs the suit, mop vs the messy eater, umbrella vs the cash thrower, ...
    public static WeaponKind MatchFor(CustomerKind kind)
    {
        switch (kind)
        {
            case CustomerKind.Messy: return WeaponKind.Mop;
            case CustomerKind.Thrower: return WeaponKind.Umbrella;
            case CustomerKind.Beggar: return WeaponKind.RiceBall;
            case CustomerKind.Drunk: return WeaponKind.CupNoodle;
            case CustomerKind.NewBill: return WeaponKind.BananaMilk;
            default: return WeaponKind.Pos;
        }
    }

    public static string WeaponName(WeaponKind kind)
    {
        switch (kind)
        {
            case WeaponKind.Mop: return "대걸레";
            case WeaponKind.Umbrella: return "우산";
            case WeaponKind.RiceBall: return "삼각김밥";
            case WeaponKind.CupNoodle: return "컵라면";
            case WeaponKind.BananaMilk: return "바나나우유";
            default: return "포스기";
        }
    }

    public static string MatchupText(CustomerKind kind)
    {
        switch (kind)
        {
            case CustomerKind.Messy: return "싹쓸이!";
            case CustomerKind.Thrower: return "돈벼락!";
            case CustomerKind.Beggar: return "든든한 한 끼!";
            case CustomerKind.Drunk: return "해장 완료!";
            case CustomerKind.NewBill: return "잔돈은 우유로!";
            case CustomerKind.King: return "대마왕 퇴치!";
            default: return "영수증 슬램!";
        }
    }

    public static void ApplyMatchupEffect(CustomerKind kind, Vector3 hitPoint)
    {
        switch (kind)
        {
            case CustomerKind.Messy:
                Stain.ClearAll();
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
                ShelfProduct.RestoreAll();
                break;
            case CustomerKind.King:
                BurstPiece.Spawn(hitPoint, Palette.Accent, 60, 9f);  // a shower of gold
                MoneyBill.Fountain(hitPoint, 50);
                break;
            default:
                BurstPiece.Spawn(hitPoint, Palette.Wall, 22, 6f); // flying receipts
                break;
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
