using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class FightResult
{
    public int Points;
    public int Hits;
    public int BestCombo;
    public int Sequences;
    public bool Cleared;
    public float Seconds;
}

/// <summary>
/// The clerk's imagination: a side-view fighting-game arena. Press the keys shown on screen in order; every
/// correct key lands a hit, a finished sequence triggers a bigger finisher, and when the boss's HP hits zero
/// the clerk's weak-spot store item delivers the K.O.
/// </summary>
public class FightStage : MonoBehaviour
{
    public static FightStage Instance { get; private set; }

    /// <summary>Test hook: presses the right keys on a timer (with the odd mistake) the way a player would.</summary>
    public bool SimulateInput;
    public float SimKeyInterval = 0.3f;
    public float SimMistakeChance = 0.08f;

    const float StageX = 300f;               // far from the store so nothing overlaps
    float timeLimit = 28f;                // set per fight (the final boss gets longer)
    int maxHp = 230;   // juggles, slams and a high style rank all add damage, so the boss needs plenty of health
    float attackScale = 1f;               // the final boss attacks more often
    const float ComboDecay = 2.2f;
    const float BossBaseX = 0.65f;
    const float ClerkGap = 1.25f;

    static readonly FightKey[] Arrows = { FightKey.Left, FightKey.Right, FightKey.Down, FightKey.Up };
    static readonly WeaponKind[] AllWeapons =
    {
        WeaponKind.Pos, WeaponKind.Mop, WeaponKind.Umbrella, WeaponKind.RiceBall, WeaponKind.CupNoodle, WeaponKind.BananaMilk
    };

    GameObject stage;
    Camera fightCam;
    Camera storeCam;
    Transform clerkRoot, bossRoot;
    FighterRig clerk, boss;
    Transform bossBody;
    readonly Dictionary<WeaponKind, WeaponProp> weapons = new Dictionary<WeaponKind, WeaponProp>();
    FightHud hud;

    // fight state
    bool active;
    int bossHp;
    int combo, hits, bestCombo, points;
    float lastAttack;
    float bossKnock;
    float dashOffset;
    float shakeLeft, shakeAmp, fovKick, camX;
    bool weaponBusy;
    bool rightHandNext = true;
    List<WeaponKind> rotation = new List<WeaponKind>();
    int weaponUse;
    float nextSimKey;

    void Awake()
    {
        Instance = this;
        hud = gameObject.AddComponent<FightHud>();

        // Test hook for verifying a built player: "ConvenienceStoreShowdown.exe -autofight" plays the keys itself.
        foreach (var arg in System.Environment.GetCommandLineArgs())
        {
            if (arg == "-autofight") SimulateInput = true;
        }
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ------------------------------------------------------------------ building the arena
    GameObject Box(string name, Color color, Vector3 pos, Vector3 scale)
    {
        return Prim.Make(PrimitiveType.Cube, stage.transform, name, color, pos, scale);
    }

    void EnsureBuilt()
    {
        if (stage != null) return;

        stage = new GameObject("FightStage");
        stage.transform.position = new Vector3(StageX, 0f, 0f);

        Box("Floor", Palette.Counter, new Vector3(0f, -0.2f, 2.5f), new Vector3(40f, 0.4f, 16f));
        Box("FloorLine", Palette.Accent, new Vector3(0f, 0.005f, -0.9f), new Vector3(40f, 0.01f, 0.06f));
        Box("FloorLine2", Palette.Accent, new Vector3(0f, 0.005f, 0.9f), new Vector3(40f, 0.01f, 0.06f));
        Box("BackWall", Palette.Sky, new Vector3(0f, 7f, 12f), new Vector3(70f, 18f, 0.5f));

        // A neon night skyline
        var rng = new System.Random(7);
        for (int i = 0; i < 18; i++)
        {
            float h = 3f + (float)rng.NextDouble() * 7f;
            float x = -23f + i * 2.7f;
            Box("Building", Palette.Shadow, new Vector3(x, h * 0.5f, 11f), new Vector3(2.3f, h, 1f));
            for (int w = 0; w < 6; w++)
            {
                if (rng.NextDouble() < 0.45) continue;
                Box("Window", Palette.Accent, new Vector3(x - 0.7f + (w % 2) * 1.4f, 1.2f + (w / 2) * 1.6f, 10.45f), new Vector3(0.35f, 0.5f, 0.05f));
            }
        }
        Prim.Make(PrimitiveType.Sphere, stage.transform, "Moon", Palette.Accent, new Vector3(6f, 9.5f, 10.3f), Vector3.one * 2.6f);
        Box("NeonL", Palette.Props, new Vector3(-6.5f, 4f, 9f), new Vector3(0.25f, 8f, 0.25f));
        Box("NeonR", Palette.ShirtC, new Vector3(6.5f, 4f, 9f), new Vector3(0.25f, 8f, 0.25f));

        AddLight("KeyLight", new Vector3(0f, 6f, -3f), Color.white, 3.5f, 22f);
        AddLight("RedLight", new Vector3(-5f, 3f, -1f), Palette.Props, 2.2f, 14f);
        AddLight("BlueLight", new Vector3(5f, 3f, -1f), Palette.ShirtB, 2.2f, 14f);

        // Camera
        var camGo = new GameObject("FightCamera");
        camGo.transform.SetParent(stage.transform, false);
        fightCam = camGo.AddComponent<Camera>();
        fightCam.fieldOfView = 32f;
        fightCam.clearFlags = CameraClearFlags.SolidColor;
        fightCam.backgroundColor = Palette.Sky;
        fightCam.nearClipPlane = 0.3f;
        fightCam.farClipPlane = 60f;
        camGo.transform.localPosition = new Vector3(0f, 2.1f, -7.8f);
        camGo.transform.localRotation = Quaternion.Euler(4f, 0f, 0f);
        var data = camGo.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true;
        fightCam.enabled = false;

        // Fighters
        clerkRoot = new GameObject("ClerkRoot").transform;
        clerkRoot.SetParent(stage.transform, false);
        clerkRoot.localRotation = Quaternion.Euler(0f, 90f, 0f);   // faces +X
        clerk = FighterRig.Attach(CharacterBuilder.BuildClerk(clerkRoot));
        AddShadowBlob(clerkRoot);

        bossRoot = new GameObject("BossRoot").transform;
        bossRoot.SetParent(stage.transform, false);
        bossRoot.localRotation = Quaternion.Euler(0f, -90f, 0f);   // faces -X
        AddShadowBlob(bossRoot);

        // Weapons (the store items the clerk imagines swinging)
        foreach (var kind in AllWeapons)
        {
            var w = WeaponProp.Create(stage.transform, kind, stage.transform.position);
            var col = w.GetComponent<Collider>();
            if (col != null) Destroy(col);
            w.transform.localScale = Vector3.one * 1.7f;
            w.gameObject.SetActive(false);
            weapons[kind] = w;
        }
    }

    void AddLight(string name, Vector3 localPos, Color color, float intensity, float range)
    {
        var go = new GameObject(name);
        go.transform.SetParent(stage.transform, false);
        go.transform.localPosition = localPos;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
    }

    static void AddShadowBlob(Transform parent)
    {
        var shadow = Prim.Make(PrimitiveType.Cylinder, parent, "Blob", new Color(0f, 0f, 0f), new Vector3(0f, 0.01f, 0f), new Vector3(1.1f, 0.005f, 0.6f));
        shadow.transform.localPosition = new Vector3(0f, 0.012f, 0f);
    }

    void PrepareBoss(CustomerKind kind)
    {
        if (bossBody != null) Destroy(bossBody.gameObject);
        bossRoot.gameObject.SetActive(true);
        bossRoot.localRotation = Quaternion.Euler(0f, -90f, 0f);
        bossBody = CharacterBuilder.Build(bossRoot, Palette.RandomShirt(), Palette.RandomSkin(), kind);
        boss = FighterRig.Attach(bossBody);
        boss.Pitch = 0f;
        bossBaseScale = bossBody.localScale.x;

        bossKnock = 0f;
        dashOffset = 0f;
        airborne = slamming = false;
        bossY = bossVy = bossRoll = airTime = 0f;
        airHits = 0;
        bossLunge = 0f;
        bossDown = false;
        clerkRoot.rotation = Quaternion.Euler(0f, 90f, 0f);
        camY = 2.1f;
        bossRoot.localPosition = new Vector3(BossBaseX, 0f, 0f);
        clerkRoot.localPosition = new Vector3(BossBaseX - ClerkGap, 0f, 0f);
        clerk.ResetPose();
        camX = 0f;
    }

    // ------------------------------------------------------------------ names, sequences
    static string BossName(CustomerKind kind)
    {
        switch (kind)
        {
            case CustomerKind.Messy: return "더럽게 먹는 빌런";
            case CustomerKind.Thrower: return "돈 던지는 빌런";
            case CustomerKind.Beggar: return "구걸 빌런";
            case CustomerKind.Drunk: return "술 취한 진상";
            case CustomerKind.NewBill: return "신권 빌런";
            case CustomerKind.King: return "진상 대마왕";
            default: return "반말 갑질";
        }
    }

    // ------------------------------------------------------------------ combos
    // Free attacking: every key works on its own. These named inputs (pressed quickly, in order) are bonus moves.
    class ComboDef
    {
        public string Name;
        public FightKey[] Keys;
        public int Bonus;   // extra damage
    }

    // ------------------------------------------------------------------ free chaining and style rank
    // Your own combos come from how you chain: keep hitting without a gap, mix punches, kicks, launches, air hits,
    // slams and the weapon. The longer the chain and the more varied it is, the higher the style rank, and a
    // higher rank means more damage and more points per hit.
    static readonly string[] RankLetters = { "D", "C", "B", "A", "S", "SS" };
    static readonly int[] RankAt = { 0, 8, 18, 30, 44, 60 };
    readonly HashSet<int> chainMoves = new HashSet<int>();
    int styleRank;

    int StyleScore()
    {
        return combo + 3 * chainMoves.Count + (airborne ? 2 * airHits : 0);
    }

    void UpdateStyle()
    {
        int score = StyleScore();
        int rank = 0;
        for (int i = 0; i < RankAt.Length; i++) if (score >= RankAt[i]) rank = i;
        if (rank > styleRank)
        {
            Sfx.Play(Sfx.Id.Star, 0.9f, 1f + 0.08f * rank);
            FloatingWord.Spawn("스타일 " + RankLetters[rank] + "!", BossHitPoint() + new Vector3(0f, 1.3f, -0.5f), Palette.Props, 0.9f, 3f);
            var expl = ExplosionController.Instance;
            if (expl != null) expl.FlashNow(0.2f);
        }
        styleRank = rank;
        hud.SetStyle(combo >= 3 ? rank : -1, RankLetters[rank], score);
    }

    void BreakChain()
    {
        combo = 0;
        chainMoves.Clear();
        styleRank = 0;
        hud.SetCombo(0);
        hud.SetStyle(-1, "", 0);
    }

    struct KeyStamp
    {
        public FightKey Key;
        public float Time;
    }

    const float ComboGap = 0.7f;   // max seconds between keys of one combo

    static readonly List<ComboDef> Combos = new List<ComboDef>
    {
        new ComboDef { Name = "난타",        Keys = new[] { FightKey.Punch, FightKey.Punch, FightKey.Punch }, Bonus = 6 },
        new ComboDef { Name = "돌려차기",    Keys = new[] { FightKey.Punch, FightKey.Punch, FightKey.Kick },  Bonus = 9 },
        new ComboDef { Name = "연속 킥",     Keys = new[] { FightKey.Kick, FightKey.Kick, FightKey.Kick },    Bonus = 9 },
        new ComboDef { Name = "돌진 펀치",   Keys = new[] { FightKey.Right, FightKey.Right, FightKey.Punch }, Bonus = 11 },
        new ComboDef { Name = "띄워 꽂기",   Keys = new[] { FightKey.Up, FightKey.Punch, FightKey.Down },     Bonus = 14 },
        new ComboDef { Name = "필살 무기",   Keys = new[] { FightKey.Punch, FightKey.Kick, FightKey.Weapon }, Bonus = 16 },
    };
    readonly List<KeyStamp> inputLog = new List<KeyStamp>();
    readonly Queue<FightKey> simQueue = new Queue<FightKey>();

    static string[] ComboNames()
    {
        var n = new string[Combos.Count];
        for (int i = 0; i < n.Length; i++) n[i] = Combos[i].Name;
        return n;
    }

    static FightKey[][] ComboKeys()
    {
        var k = new FightKey[Combos.Count][];
        for (int i = 0; i < k.Length; i++) k[i] = Combos[i].Keys;
        return k;
    }

    /// <summary>How many keys of each combo the recent presses already match (for the on-screen list).</summary>
    int[] MatchProgress()
    {
        var p = new int[Combos.Count];
        for (int c = 0; c < Combos.Count; c++)
        {
            var keys = Combos[c].Keys;
            for (int len = Mathf.Min(keys.Length - 1, inputLog.Count); len >= 1; len--)
            {
                if (TailMatches(keys, len)) { p[c] = len; break; }
            }
        }
        return p;
    }

    bool TailMatches(FightKey[] keys, int len)
    {
        int start = inputLog.Count - len;
        for (int i = 0; i < len; i++)
        {
            if (inputLog[start + i].Key != keys[i]) return false;
            if (i > 0 && inputLog[start + i].Time - inputLog[start + i - 1].Time > ComboGap) return false;
        }
        // a stale half-combo should not stay highlighted forever
        return Time.time - inputLog[inputLog.Count - 1].Time <= ComboGap;
    }

    int MatchedCombo()
    {
        for (int c = 0; c < Combos.Count; c++)
        {
            if (inputLog.Count >= Combos[c].Keys.Length && TailMatches(Combos[c].Keys, Combos[c].Keys.Length)) return c;
        }
        return -1;
    }

    /// <summary>Test hook: plays like a person mashing freely, with a named combo thrown in every so often.</summary>
    bool SimNextKey(out FightKey key)
    {
        key = FightKey.Punch;
        if (Time.time < nextSimKey) return false;
        nextSimKey = Time.time + SimKeyInterval;
        if (simQueue.Count == 0)
        {
            if (Random.value < 0.6f)
            {
                foreach (var k in Combos[Random.Range(0, Combos.Count)].Keys) simQueue.Enqueue(k);
            }
            else
            {
                int n = Random.Range(2, 5);
                for (int i = 0; i < n; i++) simQueue.Enqueue((FightKey)Random.Range(0, 7));
            }
        }
        key = simQueue.Dequeue();
        return true;
    }

    // ------------------------------------------------------------------ the fight
    public IEnumerator Fight(CustomerKind kind, FightResult res)
    {
        EnsureBuilt();
        var store = StoreManager.Instance;
        PrepareBoss(kind);

        // Reset state
        // the final boss is a long fight against a big opponent; everyone else is as before
        bool finalBoss = kind == CustomerKind.King;
        maxHp = finalBoss ? 560 : 230;
        timeLimit = finalBoss ? 75f : 28f;
        attackScale = finalBoss ? 0.65f : 1f;
        bossHp = maxHp;
        combo = hits = bestCombo = points = weaponUse = 0;
        chainMoves.Clear();
        styleRank = 0;
        bossAttacking = bossTelegraph = bossInterrupt = counterReady = false;
        clerkDown = false;
        clerkHp = 100f;
        clerkRoll = 0f;
        lastThird = 3;
        dodgeUntil = clerkInvulUntil = bossStunUntil = 0f;
        lastAttack = -99f;
        weaponBusy = false;
        rightHandNext = true;
        WeaponKind matched = ExplosionController.MatchFor(kind);
        rotation.Clear();
        foreach (var k in AllWeapons) if (k != matched) rotation.Add(k);
        for (int i = rotation.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            var t = rotation[i]; rotation[i] = rotation[j]; rotation[j] = t;
        }

        // ---- into the imagination ----
        yield return hud.FadeOverlay(1f, 0.3f);
        hud.ShowImagine(true);
        yield return new WaitForSecondsRealtime(0.6f);
        hud.ShowImagine(false);
        EnterCamera();
        hud.ShowBars(BossName(kind));
        yield return hud.FadeOverlay(0f, 0.25f);
        hud.Banner("FIGHT!", Palette.Accent, 0.8f);
        Sfx.Play(Sfx.Id.Finisher, 0.8f, 1.1f);
        yield return new WaitForSecondsRealtime(0.8f);

        // ---- the fight ----
        float fightTime = 0f;
        active = true;
        inputLog.Clear();
        simQueue.Clear();
        hud.ShowMoveList(ComboNames(), ComboKeys());
        hud.SetMoveProgress(MatchProgress());
        nextBossAttack = Time.time + 3f * attackScale;

        while (bossHp > 0 && fightTime < timeLimit && !store.DayOver)
        {
            fightTime += Time.deltaTime;

            if (combo > 0 && Time.time - lastAttack > ComboDecay)
            {
                BreakChain();
            }

            // the boss fights back now and then
            if (!bossAttacking && Time.time >= nextBossAttack && CanBossAttack()) StartCoroutine(BossAttack());

            // the clerk's health slowly comes back; when he is down he gets up after a moment
            clerkHp = Mathf.Min(100f, clerkHp + 2.5f * Time.deltaTime);
            hud.SetClerkHp(clerkHp / 100f);
            if (clerkDown && Time.time >= clerkDownUntil)
            {
                clerkDown = false;
                clerkInvulUntil = Time.time + 0.8f;   // a moment of safety while standing up
                clerk.Flinch();
                FloatingWord.Spawn("일어났다!", clerkRoot.position + new Vector3(0f, 2.4f, -0.3f), Palette.Staff, 0.6f, 2.4f);
            }

            // Tab opens/closes the combo list
            var kb0 = UnityEngine.InputSystem.Keyboard.current;
            if (!SimulateInput && kb0 != null && !MenuScreen.Blocking && kb0.tabKey.wasPressedThisFrame) hud.ToggleMoveList();

            // free attacking: every key does its move straight away; named combos are bonuses on top
            FightKey key = FightKey.Punch;
            bool got = false;
            if (SimulateInput) got = SimNextKey(out key);
            else got = FightInput.TryGet(out key);

            if (got && clerkDown)
            {
                clerkDownUntil -= 0.12f;   // mash any key to get up faster
                got = false;
            }

            if (got)
            {
                Perform(key);
                inputLog.Add(new KeyStamp { Key = key, Time = Time.time });
                if (inputLog.Count > 8) inputLog.RemoveAt(0);
                int hit = MatchedCombo();
                if (hit >= 0)
                {
                    var def = Combos[hit];
                    Flourish(def.Name, def.Keys.Length, def.Bonus);
                    if (def.Name == "돌진 펀치") bossKnock = Mathf.Min(bossKnock + 0.8f, 1.2f);
                    res.Sequences++;
                    hud.FlashMove(hit);
                    inputLog.Clear();
                }
                hud.SetMoveProgress(MatchProgress());
            }
            yield return null;
        }

        bool cleared = bossHp > 0 ? false : !store.DayOver;
        hud.HideMoveList();
        active = false;

        // ---- K.O. ----
        int koBonus = 0;
        if (cleared)
        {
            yield return KoSequence(kind, matched);
            koBonus = 500 + 300 + Mathf.RoundToInt(Mathf.Max(0f, timeLimit - fightTime) * 10f);
        }
        else if (!store.DayOver)
        {
            hud.Banner("TIME OVER", Palette.Wall, 1f);
            yield return new WaitForSecondsRealtime(1f);
        }

        // ---- back to reality ----
        var expl = ExplosionController.Instance;
        if (expl != null) expl.FlashNow(1f);
        ExitCamera();
        hud.HideBars();
        Time.timeScale = 1f;
        if (boss != null) boss.ResetPose();
        clerk.ResetPose();
        if (bossBody != null) { Destroy(bossBody.gameObject); bossBody = null; }
        foreach (var w in weapons.Values) w.gameObject.SetActive(false);

        res.Points = points + koBonus;
        res.Hits = hits;
        res.BestCombo = bestCombo;
        res.Cleared = cleared;
        res.Seconds = fightTime;
    }

    void EnterCamera()
    {
        storeCam = Camera.main;
        if (storeCam != null)
        {
            storeCam.enabled = false;
            storeCam.tag = "Untagged";
        }
        fightCam.tag = "MainCamera";
        fightCam.enabled = true;
        Music.Set(Music.Track.Fight);
        if (Hud.Instance != null) Hud.Instance.SetFightMode(true);
    }

    void ExitCamera()
    {
        fightCam.enabled = false;
        fightCam.tag = "Untagged";
        Music.Set(Music.Track.Store);
        if (Hud.Instance != null) Hud.Instance.SetFightMode(false);
        if (storeCam != null)
        {
            storeCam.tag = "MainCamera";
            storeCam.enabled = true;
        }
    }

    void Update()
    {
        if (stage == null || fightCam == null || !fightCam.enabled) return;
        float dt = Time.deltaTime;

        bossKnock = Mathf.MoveTowards(bossKnock, 0f, 1.6f * dt);
        dashOffset = Mathf.MoveTowards(dashOffset, 0f, 1.2f * dt);
        if (bossRoot != null && bossRoot.gameObject.activeSelf && !launching)
        {
            var bp = bossRoot.localPosition;
            bossLunge = Mathf.MoveTowards(bossLunge, 0f, 2.5f * dt);
            bp.x = Mathf.Lerp(bp.x, BossBaseX + bossKnock + bossLunge, 14f * dt);
            bossRoot.localPosition = bp;
        }
        var cp = clerkRoot.localPosition;
        lunge = Mathf.MoveTowards(lunge, 0f, 3.5f * dt);
        float wantX = bossRoot.localPosition.x - bossLunge - ClerkGap + dashOffset + lunge;
        cp.x = Mathf.Lerp(cp.x, wantX, 16f * dt);
        clerkRoot.localPosition = cp;

        if (!launching) UpdateJuggle(dt);

        // camera follows the pair, with shake and an impact zoom
        float mid = (clerkRoot.localPosition.x + bossRoot.localPosition.x) * 0.5f;
        camX = Mathf.Lerp(camX, mid, 4f * dt);
        Vector3 shake = Vector3.zero;
        if (shakeLeft > 0f)
        {
            shakeLeft -= dt;
            shake = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0f) * shakeAmp * Mathf.Clamp01(shakeLeft / 0.2f);
        }
        camY = Mathf.Lerp(camY, 2.1f + bossY * 0.45f, 8f * dt);
        fightCam.transform.localPosition = new Vector3(camX + shake.x, camY + shake.y, -7.8f);
        fovKick = Mathf.MoveTowards(fovKick, 0f, 30f * Time.unscaledDeltaTime);
        fightCam.fieldOfView = 32f - fovKick;
    }

    bool launching;

    // ---- juggle state: the boss can be popped into the air and slammed back down ----
    float camY = 2.1f;
    float bossBaseScale = 1f;
    float lieBump;                   // little hop of a lying boss when he is hit
    float bossLunge;                 // the boss steps toward the clerk when he attacks
    bool bossDown;                   // lying on the floor after a knockdown
    float bossDownUntil, bossStunUntil;

    // ---- the boss fights back (light retaliation) ----
    bool bossAttacking, bossTelegraph, bossInterrupt, counterReady;
    float nextBossAttack, dodgeUntil;
    int lastThird = 3;
    // the clerk can be knocked down (no game over: he always gets back up)
    bool clerkDown;
    float clerkDownUntil, clerkInvulUntil, clerkRoll;
    float clerkHp = 100f;
    float lunge;      // the clerk steps into each strike so fists and feet actually connect
    bool flailing, clerkTucked;
    bool airborne, slamming;
    float bossY, bossVy, bossRoll, airTime;
    int airHits;
    const float Gravity = 15f;
    const float LieHeight = 0.27f;   // body thickness (front to back), added when a fighter lies on the floor

    void Launch()
    {
        if (bossAttacking && bossTelegraph) bossInterrupt = true;   // a launcher cuts the wind-up short
        clerk.Move(FightKey.Up);
        clerk.Jab(true);
        lunge = 0.45f;
        Sfx.Play(Sfx.Id.Kick, 1f, 0.8f);
        if (airborne)
        {
            // already up: a re-launch just keeps them floating
            if (airTime < 2.6f) bossVy = Mathf.Max(bossVy, 4.5f);
            return;
        }
        airborne = true;
        slamming = false;
        airTime = 0f;
        airHits = 0;
        bossVy = 8.5f;
        bossKnock = Mathf.Min(bossKnock + 0.15f, 1.2f);
        bossHp -= Up(4);
        hud.SetBossHp(Mathf.Max(0, bossHp) / (float)maxHp);
        points += 60;
        hits++; combo++;
        if (combo > bestCombo) bestCombo = combo;
        lastAttack = Time.time;
        hud.SetCombo(combo);
        UpdateStyle();
        if (boss != null) boss.Flinch();
        Shake(0.1f, 0.15f);
        BurstPiece.Spawn(bossRoot.position + new Vector3(-0.2f, 0.4f, 0f), Palette.Accent, 14, 5f, 2.2f);
        FloatingWord.Spawn("띄웠다!", bossRoot.position + new Vector3(0.3f, 1.6f, -0.5f), Palette.ShirtB, 0.7f, 2.6f);
    }

    void Slam()
    {
        if (!airborne || slamming) return;
        slamming = true;
        bossVy = -26f;
        bossKnock = 0.1f;
        lunge = 0.3f;
        clerk.Kick(true);
        Sfx.Play(Sfx.Id.Dash, 1f, 0.6f);
    }

    void UpdateJuggle(float dt)
    {
        if (!airborne)
        {
            bossY = 0f;
        }
        else
        {
            airTime += dt;
            bossVy -= Gravity * dt * (slamming ? 0.2f : 1f);
            if (airTime > 2.6f && !slamming) bossVy -= 25f * dt;   // can't be juggled forever
            bossY += bossVy * dt;
            if (bossY > 2.3f) { bossY = 2.3f; bossVy = Mathf.Min(bossVy, 0f); }
            if (bossY <= 0f)
            {
                bossY = 0f;
                if (slamming)
                {
                    Impact();
                }
                else
                {
                    airborne = false;
                    bossVy = 0f;
                    Shake(0.08f, 0.12f);
                    Sfx.Play(Sfx.Id.Dash, 0.9f, 0.7f);
                    BurstPiece.Spawn(bossRoot.position + new Vector3(0f, 0.1f, 0f), Palette.Wall, 8, 3f, 1.4f);
                }
            }
        }

        // tilt: lying back while floating, flat on the slam, upright when standing
        if (bossDown && Time.time >= bossDownUntil)
        {
            bossDown = false;                       // gets back up
            bossStunUntil = Time.time + 0.5f;       // a moment of vulnerability while standing up
            if (boss != null) boss.Flinch();
        }
        float wantRoll = bossDown ? -100f : (!airborne ? 0f : (slamming ? -100f : -55f + Mathf.Clamp(bossVy, -4f, 4f) * 4f));
        bossRoll = Mathf.Lerp(bossRoll, wantRoll, 12f * dt);
        if (bossRoot != null && !launching)
        {
            var bp = bossRoot.localPosition;
            // spin around the body's middle while floating, around the feet once it is on the floor
            var rot = Quaternion.Euler(0f, 0f, bossRoll) * Quaternion.Euler(0f, -90f, 0f);
            Vector3 centre = new Vector3(0f, 0.9f, 0f);
            float pivot = Mathf.Clamp01(bossY / 0.9f);
            bp.y = bossY + pivot * (centre.y - (Quaternion.Euler(0f, 0f, bossRoll) * centre).y);
            // lying down: the body has thickness, so lift it by roughly its radius or half of it sinks into the floor
            lieBump = Mathf.MoveTowards(lieBump, 0f, 1.2f * dt);
            bp.y += (LieHeight * Mathf.Abs(Mathf.Sin(bossRoll * Mathf.Deg2Rad)) + (bossDown ? lieBump : 0f)) * (1f - pivot);
            bossRoot.localPosition = bp;
            bossRoot.rotation = rot;
        }

        // arms and legs flail while the boss is in the air
        if (boss != null)
        {
            if (airborne)
            {
                flailing = true;
                float s = Time.time * 16f;
                boss.HandL = new Vector3(-0.62f, 1.55f + 0.3f * Mathf.Sin(s), 0.1f);
                boss.HandR = new Vector3(0.62f, 1.2f + 0.3f * Mathf.Sin(s + 2f), 0.1f);
                boss.FootL = new Vector3(-0.28f, 0.1f + 0.22f * Mathf.Sin(s + 1f), 0.1f);
                boss.FootR = new Vector3(0.28f, 0.35f + 0.22f * Mathf.Sin(s + 3f), 0.05f);
            }
            else if (flailing)
            {
                flailing = false;
                boss.HandL = FighterRig.RestHandL; boss.HandR = FighterRig.RestHandR;
                boss.FootL = FighterRig.RestFootL; boss.FootR = FighterRig.RestFootR;
            }
        }
        var cp = clerkRoot.localPosition;
        float wantY = (airborne ? bossY * 0.8f : 0f)   // meet the boss at his level so air kicks connect
                      + LieHeight * Mathf.Abs(Mathf.Sin(clerkRoll * Mathf.Deg2Rad));   // and don't sink into the floor when knocked down
        cp.y = Mathf.Lerp(cp.y, wantY, 12f * dt);
        clerkRoot.localPosition = cp;

        // knocked down: the clerk lies flat on his back, then pops back up
        clerkRoll = Mathf.Lerp(clerkRoll, clerkDown ? 100f : 0f, 12f * dt);
        clerkRoot.rotation = Quaternion.Euler(0f, 0f, clerkRoll) * Quaternion.Euler(0f, 90f, 0f);

        // the clerk leaps after a launched boss: knees tucked while floating, then dives with the slam
        if (airborne && !slamming) bossKnock = Mathf.Clamp(bossKnock, 0.3f, 0.35f);   // stays close enough that air kicks and punches connect
        if (airborne && !slamming && cp.y > 0.3f)
        {
            clerkTucked = true;
            clerk.FootL = Vector3.Lerp(clerk.FootL, new Vector3(-0.15f, 0.5f, 0.2f), 14f * dt);
            if (!clerk.Kicking) clerk.FootR = Vector3.Lerp(clerk.FootR, new Vector3(0.15f, 0.38f, 0.45f), 14f * dt);
        }
        else if (clerkTucked && !airborne)
        {
            clerkTucked = false;
            clerk.FootL = FighterRig.RestFootL;
            clerk.FootR = FighterRig.RestFootR;
        }
    }

    /// <summary>The boss is knocked flat: he lies on the floor for a moment, then gets back up.</summary>
    void BossKnockdown(float seconds)
    {
        bossDown = true;
        bossDownUntil = Time.time + seconds;
        airborne = false;
        slamming = false;
        bossVy = 0f;
    }

    void Impact()
    {
        // boss hits the floor hard: crater, shockwave, bounce
        slamming = false;
        bossHp -= Up(12);
        hud.SetBossHp(Mathf.Max(0, bossHp) / (float)maxHp);
        points += 150 + airHits * 20;
        combo += 2; hits += 2;
        if (combo > bestCombo) bestCombo = combo;
        lastAttack = Time.time;
        hud.SetCombo(combo);
        UpdateStyle();

        Vector3 p = bossRoot.position + new Vector3(0f, 0.15f, 0f);
        BurstPiece.Spawn(p, Palette.Wall, 26, 8f, 2.4f);
        BurstPiece.Spawn(p, Palette.Accent, 14, 6f, 2.2f);
        Shake(0.35f, 0.4f);
        fovKick = Mathf.Max(fovKick, 7f);
        Sfx.Play(Sfx.Id.Crash, 1f, 0.8f);
        Sfx.Play(Sfx.Id.Boom, 0.7f, 1.3f);
        var expl = ExplosionController.Instance;
        if (expl != null) expl.FlashNow(0.5f);
        FloatingWord.Spawn("바닥 꽂기!!", p + new Vector3(0f, 1.7f, -0.5f), Palette.Props, 1.0f, 3.2f);
        StartCoroutine(HitStop(0.08f));

        // he stays down on the floor for a moment, then gets back up (free hits while he's down)
        airborne = false;
        bossVy = 0f;
        BossKnockdown(1.2f);   // (no Flinch here: its lean would tip the lying body into the floor)
    }

    void Shake(float amplitude, float seconds)
    {
        shakeAmp = Mathf.Max(amplitude, shakeAmp * 0.5f);
        shakeLeft = seconds;
    }

    // ------------------------------------------------------------------ moves and hits
    Vector3 BossHitPoint()
    {
        // follows the boss's body (so effects land on the chest even while he's tilted in the air)
        if (bossBody != null) return bossBody.TransformPoint(new Vector3(0f, 1.3f, 0.3f));
        return bossRoot.position + new Vector3(-0.3f, 1.5f, 0f);
    }

    void Perform(FightKey key)
    {
        chainMoves.Add((int)key);   // variety counts toward the style rank
        // ducking, stepping back or hopping right as an attack lands dodges it
        if (key == FightKey.Left || key == FightKey.Down || key == FightKey.Up) dodgeUntil = Time.time + Progress.DodgeWindow;
        switch (key)
        {
            case FightKey.Punch:
                lunge = 0.4f;
                clerk.Jab(rightHandNext);
                rightHandNext = !rightHandNext;
                StartCoroutine(DelayedHit(0.095f, Sfx.Id.Punch, 2, 1f, FistWords, Palette.Accent));
                break;
            case FightKey.Kick:
                lunge = airborne ? 0.45f : 0.5f;
                clerk.Kick(airborne);
                StartCoroutine(DelayedHit(0.13f, Sfx.Id.Kick, 3, 1.4f, KickWords, Palette.Props));
                break;
            case FightKey.Weapon:
                DoWeapon();
                break;
            case FightKey.Up:
                Launch();
                break;
            case FightKey.Down:
                if (airborne) Slam();
                else clerk.Move(key);
                break;
            default:
                clerk.Move(key);
                if (key == FightKey.Right) dashOffset = Mathf.Min(dashOffset + 0.35f, 0.5f);
                else if (key == FightKey.Left) dashOffset = Mathf.Max(dashOffset - 0.3f, -0.5f);
                Sfx.Play(Sfx.Id.Dash, 0.8f, Random.Range(0.95f, 1.15f));
                break;
        }
    }

    /// <summary>The blow lands when the fist/foot arrives, not when the key is pressed.</summary>
    IEnumerator DelayedHit(float delay, Sfx.Id sfx, int dmg, float power, string[] words, Color spark)
    {
        float t = 0f;
        while (t < delay) { t += Time.deltaTime; yield return null; }
        if (!active || bossBody == null) yield break;
        Sfx.Play(sfx, 1f, 0.95f + 0.01f * Mathf.Min(combo, 30));
        HitBoss(dmg, WeaponKind.None, power, words, spark);
    }

    void DoWeapon()
    {
        if (weaponBusy) return;   // one swing at a time: mashing C can't skip the wind-up
        var kind = rotation[weaponUse % rotation.Count];
        weaponUse++;   // one swing at a time: mashing C can't skip the wind-up
        StartCoroutine(WeaponSmash(kind));
    }

    IEnumerator WeaponSmash(WeaponKind kind)
    {
        weaponBusy = true;
        var w = weapons[kind];
        w.gameObject.SetActive(true);
        clerk.HeldItem = w.transform;
        clerk.HeldEuler = new Vector3(-30f, 0f, 0f);
        FloatingWord.Spawn(ExplosionController.WeaponName(kind) + "!", clerkRoot.position + new Vector3(0f, 2.4f, -0.2f), Palette.Accent, 0.7f, 2.2f);
        yield return StartCoroutine(clerk.Smash(0.09f, 0.06f, () =>
        {
            bool wasAir = airborne;
            lunge = 0.55f;
            HitBoss(8, kind, 2.6f, WordsFor(kind), SparkFor(kind));
            if (wasAir) Slam();
            Sfx.Play(SfxFor(kind), 1f, 1f);
            Shake(0.12f, 0.2f);
            fovKick = Mathf.Max(fovKick, 3f);
        }));
        clerk.HeldItem = null;
        w.gameObject.SetActive(false);
        weaponBusy = false;
    }

    void HitBoss(int dmg, WeaponKind weapon, float power, string[] words, Color spark)
    {
        // a long, varied chain hits harder
        dmg = Mathf.Max(1, Mathf.RoundToInt(dmg * Progress.DamageScale * (1f + 0.12f * styleRank + 0.01f * Mathf.Min(combo, 30))));
        if (bossDown) dmg = Mathf.RoundToInt(dmg * 1.5f);          // free hits while he lies on the floor

        // a counter: he just whiffed an attack and is wide open
        bool counter = counterReady && Time.time < bossStunUntil;
        if (counter)
        {
            counterReady = false;
            dmg *= 2;
            points += 150;
            FloatingWord.Spawn("반격 성공!", BossHitPoint() + new Vector3(0f, 1.2f, -0.5f), Palette.Props, 0.9f, 3.2f);
            var ex = ExplosionController.Instance;
            if (ex != null) ex.FlashNow(0.35f);
            Sfx.Play(Sfx.Id.Star, 1f, 1.4f);
            fovKick = Mathf.Max(fovKick, 5f);
        }
        if (bossAttacking && bossTelegraph && weapon != WeaponKind.None) bossInterrupt = true;   // a weapon strike cuts his wind-up short
        bossHp -= dmg;
        hud.SetBossHp(Mathf.Max(0, bossHp) / (float)maxHp);
        combo++;
        hits++;
        if (combo > bestCombo) bestCombo = combo;
        lastAttack = Time.time;
        points += Mathf.RoundToInt((10 + combo / 3) * (1f + 0.25f * styleRank));
        hud.SetCombo(combo);
        UpdateStyle();
        var sm = StoreManager.Instance;
        if (sm != null) sm.ReportCombo(combo);

        if (airborne && !slamming)
        {
            // juggle: every hit in the air keeps the boss floating (up to a limit)
            airHits++;
            if (airTime < 2.6f) bossVy = Mathf.Max(bossVy, 3.2f);
            bossHp -= 1;
            hud.SetBossHp(Mathf.Max(0, bossHp) / (float)maxHp);
            points += 15;
            if (airHits % 3 == 0)
                FloatingWord.Spawn("공중 " + airHits + "히트!", BossHitPoint() + new Vector3(0.2f, 0.9f, -0.5f), Palette.ShirtB, 0.7f, 2.4f);
        }
        else
        {
            bossKnock = Mathf.Min(bossKnock + 0.1f * power, 1.2f);
        }
        if (bossDown)
        {
            // lying on the floor: no flinch lean or squash (they push the body into the floor); just a little bounce
            lieBump = Mathf.Min(lieBump + 0.1f, 0.2f);
        }
        else
        {
            if (boss != null) boss.Flinch();
            if (bossBody != null) StartCoroutine(Squash(bossBody));
        }

        Vector3 hp = BossHitPoint();
        BurstPiece.Spawn(hp, spark, 5 + Mathf.RoundToInt(power * 3f) + Mathf.Min(combo / 6, 6), 4.5f, 2.2f);
        Shake(0.03f * power + 0.002f * combo, 0.12f);

        if (hits % 2 == 0)
        {
            float side = hits % 4 == 0 ? 1f : -1f;
            FloatingWord.Spawn(words[Random.Range(0, words.Length)], hp + new Vector3(side * 0.9f, Random.Range(-0.1f, 0.6f), -0.4f),
                Palette.Wall, 0.45f, 2.3f);
        }
        if (combo > 0 && combo % 10 == 0)
        {
            Sfx.Play(Sfx.Id.Star, 0.8f, 1f + 0.05f * (combo / 10));
            FloatingWord.Spawn(combo + " 콤보!", hp + new Vector3(0f, 0.8f, -0.5f), Palette.Accent, 0.9f, 3f);
        }
        if (hits % 6 == 0) StartCoroutine(HitStop(0.04f));

        // knocked flat when a counter lands, and each time a third of his health is gone
        int third = Mathf.CeilToInt(Mathf.Max(0, bossHp) * 3f / maxHp);
        bool crossed = third < lastThird;
        if (crossed) lastThird = third;
        if ((counter || crossed) && bossHp > 0 && !airborne && !bossDown)
        {
            BossKnockdown(counter ? 0.9f : 1.1f);
            FloatingWord.Spawn("다운!", hp + new Vector3(0f, 1.0f, -0.5f), Palette.Props, 0.8f, 3f);
            Shake(0.2f, 0.25f);
        }
    }

    // ------------------------------------------------------------------ the boss fights back
    void TestPunch() { Perform(FightKey.Punch); }   // test hook, called with Invoke()

    static int Up(int damage) { return Mathf.RoundToInt(damage * Progress.DamageScale); }   // shop: weapon upgrade

    bool CanBossAttack()
    {
        return active && !airborne && !bossDown && !clerkDown && bossHp > 0
               && Time.time >= clerkInvulUntil && Time.time >= bossStunUntil && bossBody != null;
    }

    /// <summary>
    /// Wind-up (a visible tell, about half a second), then a lunging punch. Press ← / ↓ / ↑ just before it lands to dodge:
    /// he whiffs and is open for a counter. A launch (↑ then hit) or a weapon blow during the wind-up cuts the attack off.
    /// Getting hit knocks the clerk down for a moment and breaks the chain.
    /// </summary>
    IEnumerator BossAttack()
    {
        bossAttacking = true;
        bossInterrupt = false;
        bossTelegraph = true;
        boss.Telegraph();
        FloatingWord.Spawn("!", bossRoot.position + new Vector3(0f, 2.55f, -0.3f), Palette.Props, 0.65f, 4.2f);
        Sfx.Play(Sfx.Id.Provoke, 0.9f, 1.3f);

        float t = 0f;
        while (t < 0.6f)
        {
            t += Time.deltaTime;
            if (!active || airborne || bossDown || bossInterrupt) break;
            yield return null;
        }
        bossTelegraph = false;

        if (!active || airborne || bossDown || bossInterrupt)
        {
            // interrupted
            if (active && bossBody != null)
            {
                boss.Pitch = 0f;
                if (bossInterrupt) FloatingWord.Spawn("끊었다!", bossRoot.position + new Vector3(0f, 2.3f, -0.3f), Palette.Staff, 0.6f, 2.6f);
            }
            bossAttacking = false;
            nextBossAttack = Time.time + Random.Range(2.5f, 3.5f) * attackScale;
            yield break;
        }

        // the strike
        boss.Pitch = 6f;
        boss.Jab(true);
        bossLunge = -0.75f;
        Sfx.Play(Sfx.Id.Punch, 0.8f, 0.7f);
        yield return new WaitForSeconds(0.1f);

        if (active && !airborne && !bossDown)
        {
            bool dodged = Time.time < dodgeUntil || Time.time < clerkInvulUntil;
            if (dodged)
            {
                // whiff: he overextends and is wide open
                bossStunUntil = Time.time + 1.2f;
                counterReady = true;
                dashOffset = -0.45f;
                FloatingWord.Spawn("빗나갔다! 지금!", bossRoot.position + new Vector3(-0.2f, 2.4f, -0.3f), Palette.Accent, 0.9f, 2.8f);
                Sfx.Play(Sfx.Id.Dash, 1f, 1.4f);
                boss.Pitch = 14f;
            }
            else
            {
                ClerkHit();
            }
        }

        yield return new WaitForSeconds(0.5f);
        if (bossBody != null) boss.Pitch = 0f;
        bossAttacking = false;
        nextBossAttack = Time.time + Random.Range(3f, 4.5f) * attackScale;
    }

    void ClerkHit()
    {
        clerkHp -= Progress.EnemyDamage;
        BreakChain();
        float down = Progress.KnockdownSeconds;
        if (clerkHp <= 0f)
        {
            clerkHp = 55f;
            down = 1.7f;   // a hard knockdown, but never a loss: he just takes longer to get up
            FloatingWord.Spawn("정신 차려!", clerkRoot.position + new Vector3(0f, 2.7f, -0.3f), Palette.Wall, 0.9f, 2.8f);
        }
        clerkDown = true;
        clerkDownUntil = Time.time + down;
        dashOffset = -0.9f;
        lunge = 0f;
        clerk.Flinch();
        Sfx.Play(Sfx.Id.Crash, 1f, 1.1f);
        Shake(0.3f, 0.3f);
        fovKick = Mathf.Max(fovKick, 4f);
        var expl = ExplosionController.Instance;
        if (expl != null) expl.FlashNow(0.3f);
        BurstPiece.Spawn(clerkRoot.position + new Vector3(0f, 1.3f, 0f), Palette.Props, 14, 6f, 1.8f);
        FloatingWord.Spawn("으악!", clerkRoot.position + new Vector3(-0.4f, 2.1f, -0.4f), Palette.Props, 0.7f, 3f);
    }

    void Flourish(string name, int len, int bonus)
    {
        bossHp -= Up(bonus);
        hud.SetBossHp(Mathf.Max(0, bossHp) / (float)maxHp);
        points += 40 * len;
        bossKnock = Mathf.Min(bossKnock + 0.5f, 1.2f);
        Shake(0.14f, 0.25f);
        fovKick = Mathf.Max(fovKick, 4.5f);
        var expl = ExplosionController.Instance;
        if (expl != null) expl.FlashNow(0.25f);
        Sfx.Play(Sfx.Id.Star, 0.9f, 1.2f);
        Vector3 hp = BossHitPoint();
        BurstPiece.Spawn(hp, Palette.Accent, 16, 6f, 2.4f);
        FloatingWord.Spawn(name + "!", hp + new Vector3(0f, 0.9f, -0.5f), Palette.Accent, 0.9f, 3.2f);
    }

    IEnumerator Squash(Transform body)
    {
        // quick squash-and-stretch on the boss's body
        float t = 0f;
        const float dur = 0.12f;
        float baseSize = body != null ? bossBaseScale : 1f;   // the final boss is bigger than everybody else
        while (t < dur && body != null)
        {
            t += Time.deltaTime;
            float k = 1f - Mathf.Clamp01(t / dur);
            body.localScale = new Vector3(1f + 0.1f * k, 1f - 0.1f * k, 1f + 0.1f * k) * baseSize;
            yield return null;
        }
        if (body != null) body.localScale = Vector3.one * baseSize;
    }

    IEnumerator HitStop(float seconds)
    {
        if (!active) yield break;
        Time.timeScale = 0.05f;
        float t = 0f;
        while (t < seconds)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        if (active) Time.timeScale = 1f;
    }

    // ------------------------------------------------------------------ K.O.
    IEnumerator KoSequence(CustomerKind kind, WeaponKind matched)
    {
        // let any weapon swing in flight finish first
        float wait = 0f;
        while (weaponBusy && wait < 0.6f) { wait += Time.unscaledDeltaTime; yield return null; }

        var expl = ExplosionController.Instance;
        // stand the boss back up on the floor for the finishing blow
        airborne = slamming = false;
        bossDown = false;
        bossY = bossVy = bossRoll = 0f;
        bossRoot.localPosition = new Vector3(bossRoot.localPosition.x, 0f, 0f);
        bossRoot.rotation = Quaternion.Euler(0f, -90f, 0f);
        clerkDown = false;
        clerkRoll = 0f;
        clerkRoot.rotation = Quaternion.Euler(0f, 90f, 0f);
        clerkRoot.localPosition = new Vector3(clerkRoot.localPosition.x, 0f, 0f);
        Time.timeScale = 0.3f;
        var w = weapons[matched];
        w.gameObject.SetActive(true);
        clerk.HeldItem = w.transform;
        clerk.HeldEuler = new Vector3(-30f, 0f, 0f);
        hud.Banner(ExplosionController.WeaponName(matched) + " 필살기!", Palette.Accent, 0.9f, 100f);

        bool impacted = false;
        StartCoroutine(clerk.Smash(0.5f, 0.2f, () => impacted = true));
        while (!impacted) yield return null;

        // the big hit
        Vector3 hp = BossHitPoint();
        Time.timeScale = 1f;
        if (expl != null) expl.FlashNow(1f);
        Sfx.Play(Sfx.Id.Boom);
        Shake(0.45f, 0.5f);
        fovKick = 8f;
        BurstPiece.Spawn(hp, Palette.Accent, 30, 8f, 2.6f);
        ExplosionController.ApplyMatchupEffect(kind, hp);
        hud.Banner("K.O.!", Palette.Props, 1.6f);
        FloatingWord.Spawn(ExplosionController.MatchupText(kind), hp + new Vector3(0f, 0.9f, -0.5f), Palette.Accent, 1.2f, 3.4f);

        launching = true;
        float t = 0f;
        Vector3 v = new Vector3(11f, 7f, 0f);
        while (t < 1.35f)
        {
            t += Time.deltaTime;
            v.y -= 16f * Time.deltaTime;
            bossRoot.localPosition += v * Time.deltaTime;
            bossRoot.Rotate(0f, 0f, -720f * Time.deltaTime, Space.World);
            yield return null;
        }
        launching = false;
        bossRoot.gameObject.SetActive(false);
        clerk.HeldItem = null;
        w.gameObject.SetActive(false);
        yield return new WaitForSecondsRealtime(0.25f);
    }

    // ------------------------------------------------------------------ weapon flavor
    static string[] WordsFor(WeaponKind kind)
    {
        switch (kind)
        {
            case WeaponKind.Mop: return MopWords;
            case WeaponKind.Umbrella: return UmbrellaWords;
            case WeaponKind.RiceBall: return RiceWords;
            case WeaponKind.CupNoodle: return NoodleWords;
            case WeaponKind.BananaMilk: return MilkWords;
            default: return PosWords;
        }
    }

    static Color SparkFor(WeaponKind kind)
    {
        switch (kind)
        {
            case WeaponKind.Mop: return Palette.ShirtB;
            case WeaponKind.Umbrella: return Palette.ShirtC;
            case WeaponKind.RiceBall: return Palette.Wall;
            case WeaponKind.CupNoodle: return Palette.SkinB;
            case WeaponKind.BananaMilk: return Palette.Milk;
            default: return Palette.Accent;
        }
    }

    static Sfx.Id SfxFor(WeaponKind kind)
    {
        switch (kind)
        {
            case WeaponKind.Mop: return Sfx.Id.HitMop;
            case WeaponKind.Umbrella: return Sfx.Id.HitUmbrella;
            case WeaponKind.RiceBall: return Sfx.Id.HitRice;
            case WeaponKind.CupNoodle: return Sfx.Id.HitNoodle;
            case WeaponKind.BananaMilk: return Sfx.Id.HitMilk;
            default: return Sfx.Id.HitPos;
        }
    }

    static readonly string[] FistWords = { "퍽!", "빡!", "꽝!" };
    static readonly string[] KickWords = { "펑!", "쿵!", "퍽!" };
    static readonly string[] PosWords = { "철커덩!", "딸깍!", "삐빅!" };
    static readonly string[] MopWords = { "철썩!", "찰싹!", "쓱싹!" };
    static readonly string[] UmbrellaWords = { "휙!", "퍽!", "콕!" };
    static readonly string[] RiceWords = { "쿵!", "꾹!", "철퍼덕!" };
    static readonly string[] NoodleWords = { "촤악!", "후루룩!", "뜨거워!" };
    static readonly string[] MilkWords = { "쭈욱!", "꿀꺽!", "퍽!" };
}
