using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>End-of-day results: stats, up to three stars popping in one by one, coins earned, click to play again.</summary>
public class ResultsScreen : MonoBehaviour
{
    GameObject root;
    RectTransform[] starFills;
    TextMeshProUGUI footer;
    int starsToShow;
    float shownAt;
    bool built;

    const float StarStart = 0.6f;
    const float StarGap = 0.45f;

    void Update()
    {
        var store = StoreManager.Instance;
        if (store == null || !store.DayOver) return;
        if (!built) Build(store);

        float t = Time.unscaledTime - shownAt;
        for (int i = 0; i < starFills.Length; i++)
        {
            float local = t - (StarStart + i * StarGap);
            float s = 0f;
            if (i < starsToShow && local > 0f)
            {
                // pop: 0 -> 1.35 -> 1
                s = local < 0.18f ? Mathf.Lerp(0f, 1.35f, local / 0.18f) : Mathf.Lerp(1.35f, 1f, Mathf.Clamp01((local - 0.18f) / 0.12f));
                if (!starPlayed[i]) { starPlayed[i] = true; Sfx.Play(Sfx.Id.Star, 1f, 0.9f + 0.18f * i); }
            }
            starFills[i].localScale = Vector3.one * s;
        }

        bool canRestart = t >= StoreManager.RestartDelay;
        footer.text = canRestart ? "CLICK TO PLAY AGAIN" : "";
        if (canRestart) footer.rectTransform.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(Time.unscaledTime * 6f));
    }

    bool[] starPlayed = new bool[3];

    void Build(StoreManager store)
    {
        built = true;
        shownAt = Time.unscaledTime;
        starsToShow = store.Stars;

        root = new GameObject("Results Canvas");
        root.transform.SetParent(transform, false);
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Panel(root.transform, "Dim", Vector2.zero, new Vector2(4000f, 3000f), new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0.6f));
        Panel(root.transform, "Border", Vector2.zero, new Vector2(1000f, 920f), Palette.Shadow);
        Panel(root.transform, "Card", Vector2.zero, new Vector2(970f, 890f), Palette.Wall);

        var title = Hud.MakeText("Title", root.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 372f), TextAlignmentOptions.Center, 84f);
        title.text = "DAY " + StoreManager.DayNumber + " CLEAR!";
        title.rectTransform.sizeDelta = new Vector2(900f, 120f);

        // Stars: dark outline layer behind, gray empty, gold fill pops in on top
        starFills = new RectTransform[3];
        for (int i = 0; i < 3; i++)
        {
            Vector2 pos = new Vector2((i - 1) * 215f, 225f);
            Star("StarOutline" + i, root.transform, pos, 195f, UiSprites.Star(0.49f, 0.21f), Palette.Shadow);
            Star("StarEmpty" + i, root.transform, pos, 195f, UiSprites.Star(0.42f, 0.18f), Palette.Shelf);
            starFills[i] = Star("StarFill" + i, root.transform, pos, 195f, UiSprites.Star(0.42f, 0.18f), Palette.Accent);
            starFills[i].localScale = Vector3.zero;
        }

        var stats = Hud.MakeText("Stats", root.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 105f), TextAlignmentOptions.TopLeft, 38f);
        stats.rectTransform.sizeDelta = new Vector2(760f, 340f);
        stats.rectTransform.pivot = new Vector2(0.5f, 1f);
        stats.rectTransform.anchoredPosition = new Vector2(0f, 105f);
        stats.lineSpacing = 4f;
        stats.outlineWidth = 0f;
        stats.text =
            "CUSTOMERS SERVED<pos=74%>" + store.Served + "\n" +
            "BOSSES BEATEN<pos=74%>" + (store.Explosions + store.PatientWins) + "\n" +
            "BEST COMBO<pos=74%>x" + store.BestCombo + "\n" +
            "TOTAL SCORE<pos=74%>" + store.Score + "\n" +
            "STAR SCORE<pos=74%>" + store.StarScore + "\n" +
            "<color=#" + ColorUtility.ToHtmlStringRGB(Palette.Props) + ">COINS<pos=74%>+" + store.CoinsEarned + "</color>\n" +
            "COIN TOTAL<pos=74%>" + StoreManager.TotalCoins;

        var hint = Hud.MakeText("StarHint", root.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -300f), TextAlignmentOptions.Center, 28f);
        hint.text = "STARS AT " + StoreManager.TwoStarScore + " AND " + StoreManager.ThreeStarScore + " STAR SCORE";
        hint.rectTransform.sizeDelta = new Vector2(900f, 50f);
        hint.color = Palette.Counter;
        hint.outlineWidth = 0f;

        footer = Hud.MakeText("Footer", root.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -375f), TextAlignmentOptions.Center, 46f);
        footer.color = Palette.Props;
        footer.outlineWidth = 0f;
        footer.rectTransform.sizeDelta = new Vector2(900f, 70f);
    }

    static RectTransform Panel(Transform parent, string name, Vector2 pos, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return rt;
    }

    static RectTransform Star(string name, Transform parent, Vector2 pos, float size, Sprite sprite, Color color)
    {
        var rt = Panel(parent, name, pos, new Vector2(size, size), color);
        rt.GetComponent<Image>().sprite = sprite;
        return rt;
    }
}
