using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// End-of-day flow: results (stats, stars, coins), then the coin shop, then the next day.
/// (Beating the final boss skips this and shows the EndingScreen instead.)
/// </summary>
public class ResultsScreen : MonoBehaviour
{
    enum Page { Results, Shop }

    GameObject root;
    RectTransform[] starFills;
    TextMeshProUGUI footer;
    int starsToShow;
    float shownAt;
    bool built;
    Page page;
    GameObject resultsGroup;
    GameObject shopGroup;

    const float StarStart = 0.6f;
    const float StarGap = 0.45f;

    void Update()
    {
        var store = StoreManager.Instance;
        if (store == null || !store.DayOver || store.FinalWon) return;
        if (!built) Build(store);

        if (page == Page.Results) UpdateResults(store);
        else UpdateShop(store);
    }

    // ------------------------------------------------------------------ results page
    void UpdateResults(StoreManager store)
    {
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

        bool ready = t >= StoreManager.RestartDelay;
        footer.text = ready ? "클릭해서 코인 상점 열기" : "";
        if (ready) footer.rectTransform.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(Time.unscaledTime * 6f));

        var mouse = Mouse.current;
        if (ready && mouse != null && mouse.leftButton.wasPressedThisFrame) OpenShop();
        var kb = Keyboard.current;
        if (ready && kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) OpenShop();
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

        resultsGroup = new GameObject("Results", typeof(RectTransform));
        resultsGroup.transform.SetParent(root.transform, false);
        Stretch(resultsGroup.GetComponent<RectTransform>());
        var rg = resultsGroup.transform;

        Panel(rg, "Border", Vector2.zero, new Vector2(1000f, 920f), Palette.Shadow);
        Panel(rg, "Card", Vector2.zero, new Vector2(970f, 890f), Palette.Wall);

        var title = Hud.MakeText("Title", rg, new Vector2(0.5f, 0.5f), new Vector2(0f, 372f), TextAlignmentOptions.Center, 84f);
        title.text = store.FinalFailed ? "최종전 도전 실패!" : StoreManager.DayNumber + "일차 클리어!";
        title.rectTransform.sizeDelta = new Vector2(900f, 120f);

        // Stars: dark outline layer behind, gray empty, gold fill pops in on top
        starFills = new RectTransform[3];
        for (int i = 0; i < 3; i++)
        {
            Vector2 pos = new Vector2((i - 1) * 215f, 225f);
            Star("StarOutline" + i, rg, pos, 195f, UiSprites.Star(0.49f, 0.21f), Palette.Shadow);
            Star("StarEmpty" + i, rg, pos, 195f, UiSprites.Star(0.42f, 0.18f), Palette.Shelf);
            starFills[i] = Star("StarFill" + i, rg, pos, 195f, UiSprites.Star(0.42f, 0.18f), Palette.Accent);
            starFills[i].localScale = Vector3.zero;
        }

        var stats = Hud.MakeText("Stats", rg, new Vector2(0.5f, 0.5f), new Vector2(0f, 105f), TextAlignmentOptions.TopLeft, 38f);
        stats.rectTransform.sizeDelta = new Vector2(760f, 340f);
        stats.rectTransform.pivot = new Vector2(0.5f, 1f);
        stats.rectTransform.anchoredPosition = new Vector2(0f, 105f);
        stats.lineSpacing = 4f;
        stats.outlineWidth = 0f;
        stats.text =
            "참교육한 진상<pos=74%>" + store.Explosions + "\n" +
            "최고 콤보<pos=74%>" + store.BestCombo + "\n" +
            "총점<pos=74%>" + store.Score + "\n" +
            "<color=#" + ColorUtility.ToHtmlStringRGB(Palette.Props) + ">코인<pos=74%>+" + store.CoinsEarned + "</color>\n" +
            "코인 합계<pos=74%>" + StoreManager.TotalCoins;

        var hint = Hud.MakeText("StarHint", rg, new Vector2(0.5f, 0.5f), new Vector2(0f, -300f), TextAlignmentOptions.Center, 28f);
        hint.text = store.FinalFailed ? "대마왕은 아직 쓰러지지 않았어요. 코인으로 강해져서 다시 도전!"
            : "총점 " + StoreManager.TwoStarScore + "점에서 별 2개, " + StoreManager.ThreeStarScore + "점에서 별 3개";
        hint.rectTransform.sizeDelta = new Vector2(900f, 50f);
        hint.color = Palette.Counter;
        hint.outlineWidth = 0f;

        footer = Hud.MakeText("Footer", rg, new Vector2(0.5f, 0.5f), new Vector2(0f, -375f), TextAlignmentOptions.Center, 46f);
        footer.color = Palette.Props;
        footer.outlineWidth = 0f;
        footer.rectTransform.sizeDelta = new Vector2(900f, 70f);
    }

    // ------------------------------------------------------------------ shop page
    class Row
    {
        public Progress.Item Item;
        public RectTransform Rect;
        public Image Bg;
        public TextMeshProUGUI Name, Effect, Price;
    }

    readonly List<Row> rows = new List<Row>();
    RectTransform startRect;
    Image startBg;
    TextMeshProUGUI shopCoins, shopMessage, startLabel;
    float messageUntil;

    static readonly Progress.Item[] ShopOrder =
        { Progress.Item.Weapon, Progress.Item.Guard, Progress.Item.Dodge, Progress.Item.Neon, Progress.Item.Plant, Progress.Item.Cat };

    void OpenShop()
    {
        page = Page.Shop;
        resultsGroup.SetActive(false);
        if (shopGroup == null) BuildShop();
        shopGroup.SetActive(true);
        Sfx.Play(Sfx.Id.Select, 1f, 1f);
        RefreshShop();
    }

    void BuildShop()
    {
        shopGroup = new GameObject("Shop", typeof(RectTransform));
        shopGroup.transform.SetParent(root.transform, false);
        Stretch(shopGroup.GetComponent<RectTransform>());
        var sg = shopGroup.transform;

        Panel(sg, "Border", Vector2.zero, new Vector2(1500f, 1000f), Palette.Shadow);
        Panel(sg, "Card", Vector2.zero, new Vector2(1470f, 970f), Palette.Wall);

        var title = Hud.MakeText("ShopTitle", sg, new Vector2(0.5f, 0.5f), new Vector2(-300f, 430f), TextAlignmentOptions.Center, 70f);
        title.text = "코인 상점";
        title.rectTransform.sizeDelta = new Vector2(700f, 100f);

        shopCoins = Hud.MakeText("ShopCoins", sg, new Vector2(0.5f, 0.5f), new Vector2(380f, 430f), TextAlignmentOptions.Right, 56f);
        shopCoins.color = Palette.Props;
        shopCoins.outlineWidth = 0f;
        shopCoins.rectTransform.sizeDelta = new Vector2(700f, 100f);

        for (int i = 0; i < ShopOrder.Length; i++)
        {
            var row = new Row { Item = ShopOrder[i] };
            float y = 305f - i * 108f;
            row.Rect = Panel(sg, "Row" + i, new Vector2(0f, y), new Vector2(1360f, 98f), Palette.CounterTop);
            row.Bg = row.Rect.GetComponent<Image>();

            row.Name = Hud.MakeText("Name", row.Rect, new Vector2(0f, 0.5f), new Vector2(24f, 16f), TextAlignmentOptions.Left, 40f);
            row.Name.rectTransform.sizeDelta = new Vector2(760f, 56f);
            row.Name.outlineWidth = 0f;
            row.Effect = Hud.MakeText("Effect", row.Rect, new Vector2(0f, 0.5f), new Vector2(24f, -26f), TextAlignmentOptions.Left, 27f);
            row.Effect.rectTransform.sizeDelta = new Vector2(900f, 40f);
            row.Effect.color = Palette.Shadow;
            row.Effect.outlineWidth = 0f;
            row.Price = Hud.MakeText("Price", row.Rect, new Vector2(1f, 0.5f), new Vector2(-24f, 0f), TextAlignmentOptions.Right, 42f);
            row.Price.rectTransform.sizeDelta = new Vector2(420f, 60f);
            row.Price.outlineWidth = 0f;
            rows.Add(row);
        }

        startRect = Panel(sg, "Start", new Vector2(0f, -385f), new Vector2(900f, 92f), Palette.Props);
        startBg = startRect.GetComponent<Image>();
        startLabel = Hud.MakeText("StartLabel", startRect, new Vector2(0.5f, 0.5f), Vector2.zero, TextAlignmentOptions.Center, 46f);
        startLabel.rectTransform.sizeDelta = new Vector2(880f, 80f);
        startLabel.color = Palette.Wall;
        startLabel.outlineColor = (Color32)Palette.Shadow;
        startLabel.outlineWidth = 0.25f;

        shopMessage = Hud.MakeText("ShopMessage", sg, new Vector2(0.5f, 0.5f), new Vector2(0f, -465f), TextAlignmentOptions.Center, 32f);
        shopMessage.rectTransform.sizeDelta = new Vector2(1300f, 50f);
        shopMessage.outlineWidth = 0f;
        shopMessage.color = Palette.Shadow;
    }

    void RefreshShop()
    {
        var store = StoreManager.Instance;
        shopCoins.text = "보유 코인 " + Progress.Coins;
        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            var item = r.Item;
            int max = Progress.MaxLevel(item);
            int lv = Progress.Level(item);
            bool deco = max == 1;
            r.Name.text = "[" + (i + 1) + "] " + Progress.Names[(int)item] + (deco ? "" : "   Lv " + lv + " / " + max);
            r.Effect.text = Progress.Effects[(int)item];
            if (Progress.Maxed(item))
            {
                r.Price.text = deco ? "구매 완료" : "MAX";
                r.Price.color = Palette.Counter;
                r.Bg.color = Color.Lerp(Palette.CounterTop, Palette.Shelf, 0.5f);
            }
            else
            {
                int price = Progress.Price(item);
                bool can = Progress.Coins >= price;
                r.Price.text = price + " 코인";
                r.Price.color = can ? Palette.Shadow : Palette.Props;
                r.Bg.color = can ? Color.Lerp(Palette.CounterTop, Palette.Staff, 0.35f) : Palette.CounterTop;
            }
        }

        if (store != null && store.FinalFailed) startLabel.text = "[Space] 다시 도전! (최종전)";
        else if (!Progress.Cleared && Progress.Day + 1 == Progress.FinalDay) startLabel.text = "[Space] 다음 날 시작 - 내일은 최종 보스!";
        else startLabel.text = "[Space] 다음 날 시작";
    }

    void UpdateShop(StoreManager store)
    {
        var mouse = Mouse.current;
        var kb = Keyboard.current;

        if (shopMessage != null && Time.unscaledTime > messageUntil) shopMessage.text = "숫자 키(1~6) 또는 클릭으로 구매";

        int buy = -1;
        bool start = false;
        if (kb != null)
        {
            if (kb.digit1Key.wasPressedThisFrame) buy = 0;
            else if (kb.digit2Key.wasPressedThisFrame) buy = 1;
            else if (kb.digit3Key.wasPressedThisFrame) buy = 2;
            else if (kb.digit4Key.wasPressedThisFrame) buy = 3;
            else if (kb.digit5Key.wasPressedThisFrame) buy = 4;
            else if (kb.digit6Key.wasPressedThisFrame) buy = 5;
            if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) start = true;
        }
        if (mouse != null && mouse.leftButton.wasPressedThisFrame)
        {
            Vector2 p = mouse.position.ReadValue();
            for (int i = 0; i < rows.Count; i++)
                if (RectTransformUtility.RectangleContainsScreenPoint(rows[i].Rect, p, null)) buy = i;
            if (RectTransformUtility.RectangleContainsScreenPoint(startRect, p, null)) start = true;
        }

        // the start button pulses
        startRect.localScale = Vector3.one * (1f + 0.02f * Mathf.Sin(Time.unscaledTime * 6f));

        if (buy >= 0 && buy < rows.Count)
        {
            var item = rows[buy].Item;
            string err = Progress.Buy(item);
            if (err == null)
            {
                Sfx.Play(Sfx.Id.Star, 1f, 1.2f);
                shopMessage.text = "구매했어요! " + Progress.Names[(int)item];
            }
            else
            {
                Sfx.Play(Sfx.Id.Provoke, 0.6f, 0.8f);
                shopMessage.text = err;
            }
            messageUntil = Time.unscaledTime + 1.6f;
            RefreshShop();
        }
        else if (start)
        {
            store.Restart();
        }
    }

    // ------------------------------------------------------------------ small UI helpers
    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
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
