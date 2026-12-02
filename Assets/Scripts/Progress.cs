using UnityEngine;

/// <summary>
/// Everything that carries over between days and between play sessions: coins, the current day, shop upgrades,
/// decorations, and whether the final boss has been beaten. Saved in PlayerPrefs.
/// </summary>
public static class Progress
{
    public const int FinalDay = 5;   // the final boss appears on this day until he has been beaten

    // ---- shop catalogue ----
    public enum Item { Weapon, Guard, Dodge, Neon, Plant, Cat }

    public static readonly string[] Names = { "무기 강화", "체력 단련", "눈치 훈련", "네온 간판", "화분", "마네키네코" };
    public static readonly string[] Effects =
    {
        "모든 공격 데미지 +12% (레벨당)",
        "반격에 맞아도 덜 아프고 빨리 일어나요",
        "진상의 공격을 피할 수 있는 시간이 늘어요",
        "가게 벽에 \"24시 참교육\" 네온이 켜져요",
        "카운터 옆에 화분을 놓아요",
        "카운터에 복을 부르는 고양이를 놓아요"
    };
    // price per level (the number of entries is the max level); decorations are one-off purchases
    public static readonly int[][] Prices =
    {
        new[] { 300, 500, 800, 1200, 1800 },
        new[] { 300, 600, 1000 },
        new[] { 300, 600, 1000 },
        new[] { 500 },
        new[] { 400 },
        new[] { 600 }
    };

    // ---- saved state ----
    public static int Coins;
    public static int Day = 1;
    public static bool Cleared;          // the final boss has been defeated
    public static int TotalKos;
    public static int TotalSpent;
    static readonly int[] levels = new int[6];
    static bool loaded;

    public static int Level(Item item) { EnsureLoaded(); return levels[(int)item]; }
    public static int MaxLevel(Item item) { return Prices[(int)item].Length; }
    public static bool Maxed(Item item) { return Level(item) >= MaxLevel(item); }
    public static int Price(Item item) { return Maxed(item) ? 0 : Prices[(int)item][Level(item)]; }
    public static bool Owns(Item item) { return Level(item) > 0; }

    // ---- gameplay effects (read by the fight) ----
    public static float DamageScale { get { return 1f + 0.12f * Level(Item.Weapon); } }
    public static float EnemyDamage { get { return Mathf.Max(10f, 22f - 4f * Level(Item.Guard)); } }
    public static float KnockdownSeconds { get { return 1.0f - 0.12f * Level(Item.Guard); } }
    public static float DodgeWindow { get { return 0.4f + 0.07f * Level(Item.Dodge); } }

    public static bool IsFinalDay { get { EnsureLoaded(); return !Cleared && Day >= FinalDay; } }

    /// <summary>Buys one level of an item. Returns an error message, or null on success.</summary>
    public static string Buy(Item item)
    {
        EnsureLoaded();
        if (Maxed(item)) return "이미 다 샀어요";
        int price = Price(item);
        if (Coins < price) return "코인이 모자라요";
        Coins -= price;
        TotalSpent += price;
        levels[(int)item]++;
        Save();
        return null;
    }

    public static void EnsureLoaded()
    {
        if (loaded) return;
        loaded = true;
        try
        {
            Coins = PlayerPrefs.GetInt("p_coins", 0);
            Day = Mathf.Max(1, PlayerPrefs.GetInt("p_day", 1));
            Cleared = PlayerPrefs.GetInt("p_cleared", 0) == 1;
            TotalKos = PlayerPrefs.GetInt("p_kos", 0);
            TotalSpent = PlayerPrefs.GetInt("p_spent", 0);
            for (int i = 0; i < levels.Length; i++) levels[i] = Mathf.Clamp(PlayerPrefs.GetInt("p_lv" + i, 0), 0, Prices[i].Length);
        }
        catch (System.Exception) { /* no save available: start fresh */ }

        // Testing shortcuts for the Windows player:
        //   ConvenienceStoreShowdown.exe -finalday   jump to the final day (5) with 3000 coins to try the shop
        //   ConvenienceStoreShowdown.exe -reset      wipe the save and start from day 1
        foreach (var arg in System.Environment.GetCommandLineArgs())
        {
            if (arg == "-reset") Reset();
            else if (arg == "-finalday")
            {
                Day = FinalDay;
                Cleared = false;
                Coins = Mathf.Max(Coins, 3000);
                Save();
            }
        }
    }

    public static void Save()
    {
        if (!loaded) return;
        try
        {
            PlayerPrefs.SetInt("p_coins", Coins);
            PlayerPrefs.SetInt("p_day", Day);
            PlayerPrefs.SetInt("p_cleared", Cleared ? 1 : 0);
            PlayerPrefs.SetInt("p_kos", TotalKos);
            PlayerPrefs.SetInt("p_spent", TotalSpent);
            for (int i = 0; i < levels.Length; i++) PlayerPrefs.SetInt("p_lv" + i, levels[i]);
            PlayerPrefs.Save();
        }
        catch (System.Exception) { }
    }

    /// <summary>Wipes the save (used for a fresh start and by tests).</summary>
    public static void Reset()
    {
        loaded = true;
        Coins = 0; Day = 1; Cleared = false; TotalKos = 0; TotalSpent = 0;
        for (int i = 0; i < levels.Length; i++) levels[i] = 0;
        Save();
    }
}
