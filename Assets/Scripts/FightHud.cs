using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The imagined fighting game's interface: HP bars, the key sequence to press, the HITS counter, banners.</summary>
public class FightHud : MonoBehaviour
{
    public static FightHud Instance { get; private set; }

    GameObject bars;
    Image overlay;
    TextMeshProUGUI imagineText;
    TextMeshProUGUI bannerText;
    TextMeshProUGUI comboText;
    TextMeshProUGUI bossNameText;
    RectTransform bossFill;
    RectTransform promptRoot;
    RectTransform currentIcon;
    readonly List<Image> iconFills = new List<Image>();
    float comboPop;
    float fumbleUntil;
    Coroutine bannerRoutine;

    void Awake()
    {
        Instance = this;
        Build();
    }

    void Build()
    {
        var canvasGo = new GameObject("Fight HUD Canvas");
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 8;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // Fade overlay used for the "imagination" transitions
        overlay = NewImage("Overlay", canvasGo.transform, Palette.Shadow);
        var ort = overlay.rectTransform;
        ort.anchorMin = Vector2.zero; ort.anchorMax = Vector2.one;
        ort.offsetMin = Vector2.zero; ort.offsetMax = Vector2.zero;
        overlay.color = new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0f);

        imagineText = Hud.MakeText("Imagine", canvasGo.transform, new Vector2(0.5f, 0.5f), Vector2.zero, TextAlignmentOptions.Center, 96f);
        imagineText.text = "알바의 상상...";
        imagineText.color = new Color(Palette.Wall.r, Palette.Wall.g, Palette.Wall.b, 0f);
        imagineText.rectTransform.sizeDelta = new Vector2(1400f, 200f);

        bars = new GameObject("Bars", typeof(RectTransform));
        bars.transform.SetParent(canvasGo.transform, false);
        var brt = bars.GetComponent<RectTransform>();
        brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one;
        brt.offsetMin = Vector2.zero; brt.offsetMax = Vector2.zero;

        // Clerk bar (left, always full: the imagined fighter cannot lose)
        MakeBar(bars.transform, true, Palette.Staff, "알바", out var clerkFill, out var clerkName);
        // Boss bar (right)
        MakeBar(bars.transform, false, Palette.Props, "진상", out bossFill, out bossNameText);

        comboText = Hud.MakeText("Combo", bars.transform, new Vector2(1f, 0.5f), new Vector2(-70f, 120f), TextAlignmentOptions.Right, 64f);
        comboText.color = Palette.Accent;
        comboText.outlineColor = (Color32)Palette.Shadow;
        comboText.outlineWidth = 0.35f;
        comboText.rectTransform.sizeDelta = new Vector2(700f, 220f);
        comboText.text = "";

        var pr = new GameObject("Prompt", typeof(RectTransform));
        pr.transform.SetParent(bars.transform, false);
        promptRoot = pr.GetComponent<RectTransform>();
        promptRoot.anchorMin = promptRoot.anchorMax = promptRoot.pivot = new Vector2(0.5f, 0f);
        promptRoot.anchoredPosition = new Vector2(0f, 150f);
        promptRoot.sizeDelta = Vector2.zero;

        // Banners sit in the upper-middle so the two fighters stay visible below them
        bannerText = Hud.MakeText("Banner", canvasGo.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 250f), TextAlignmentOptions.Center, 190f);
        bannerText.rectTransform.sizeDelta = new Vector2(1800f, 320f);
        bannerText.text = "";
        bannerText.outlineColor = (Color32)Palette.Shadow;
        bannerText.outlineWidth = 0.4f;

        bars.SetActive(false);
    }

    static Image NewImage(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    static void MakeBar(Transform parent, bool left, Color fillColor, string label, out RectTransform fill, out TextMeshProUGUI nameText)
    {
        float xAnchor = left ? 0f : 1f;
        var bg = NewImage(left ? "ClerkBar" : "BossBar", parent, new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0.9f));
        var rt = bg.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(xAnchor, 1f);
        rt.anchoredPosition = new Vector2(left ? 60f : -60f, -150f);
        rt.sizeDelta = new Vector2(680f, 46f);

        var fillImg = NewImage("Fill", rt, fillColor);
        fill = fillImg.rectTransform;
        fill.anchorMin = new Vector2(0f, 0f);
        fill.anchorMax = new Vector2(1f, 1f);
        fill.offsetMin = new Vector2(5f, 5f);
        fill.offsetMax = new Vector2(-5f, -5f);

        nameText = Hud.MakeText("Name", parent, new Vector2(xAnchor, 1f), new Vector2(left ? 60f : -60f, -200f),
            left ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.TopRight, 40f);
        nameText.text = label;
        nameText.color = Palette.Wall;                         // readable on the dark arena
        nameText.outlineColor = (Color32)Palette.Shadow;
        nameText.outlineWidth = 0.3f;
        nameText.rectTransform.sizeDelta = new Vector2(680f, 60f);
    }

    void Update()
    {
        // HITS counter pop
        if (comboPop > 0f)
        {
            comboPop = Mathf.MoveTowards(comboPop, 0f, Time.unscaledDeltaTime * 5f);
            comboText.rectTransform.localScale = Vector3.one * (1f + 0.35f * comboPop);
        }
        // The current key pulses
        if (currentIcon != null)
        {
            currentIcon.localScale = Vector3.one * (1.12f + 0.06f * Mathf.Sin(Time.unscaledTime * 12f));
        }
        // Fumble flash returns to normal on its own
        if (fumbleUntil > 0f && Time.unscaledTime > fumbleUntil)
        {
            fumbleUntil = 0f;
            RefreshColors();
        }
    }

    // ------------------------------------------------------------------ public API
    public void ShowBars(string bossName)
    {
        bars.SetActive(true);
        bossNameText.text = bossName;
        SetBossHp(1f);
        SetCombo(0);
        ClearPrompt();
    }

    public void HideBars()
    {
        bars.SetActive(false);
        ClearPrompt();
        HideMoveList();
    }

    public void SetBossHp(float fraction)
    {
        fraction = Mathf.Clamp01(fraction);
        // The boss bar empties toward its right edge, like a fighting game's right-side bar
        bossFill.anchorMin = new Vector2(1f - fraction, 0f);
        bossFill.anchorMax = new Vector2(1f, 1f);
    }

    public void SetCombo(int hits)
    {
        comboText.text = hits >= 2 ? "<size=170%>" + hits + "</size> HITS!" : "";
        if (hits >= 2) comboPop = 1f;
    }

    List<FightKey> shown = new List<FightKey>();
    int shownProgress;

    public void SetPrompt(FightKey[] seq, int progress)
    {
        shown.Clear();
        shown.AddRange(seq);
        shownProgress = progress;
        RebuildPrompt();
    }

    public void ClearPrompt()
    {
        shown.Clear();
        RebuildPrompt();
    }

    public void Fumble()
    {
        fumbleUntil = Time.unscaledTime + 0.3f;
        foreach (var f in iconFills) if (f != null) f.color = Palette.Props;
    }

    void RebuildPrompt()
    {
        for (int i = promptRoot.childCount - 1; i >= 0; i--) Destroy(promptRoot.GetChild(i).gameObject);
        iconFills.Clear();
        currentIcon = null;

        int n = shown.Count;
        for (int i = 0; i < n; i++)
        {
            var key = shown[i];
            var go = new GameObject("Key" + i, typeof(RectTransform));
            go.transform.SetParent(promptRoot, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2((i - (n - 1) / 2f) * 160f, 0f);
            rt.sizeDelta = new Vector2(130f, 130f);

            var outline = NewImage("Outline", rt, Palette.Shadow);
            Stretch(outline.rectTransform, 0f);
            var fill = NewImage("Fill", rt, Palette.Wall);
            Stretch(fill.rectTransform, 9f);
            iconFills.Add(fill);

            bool isArrow = key == FightKey.Left || key == FightKey.Right || key == FightKey.Up || key == FightKey.Down;
            if (isArrow)
            {
                var arrow = NewImage("Arrow", rt, Palette.Shadow);
                arrow.sprite = UiSprites.Arrow();
                Stretch(arrow.rectTransform, 22f);
                float angle = key == FightKey.Left ? 90f : (key == FightKey.Down ? 180f : (key == FightKey.Right ? -90f : 0f));
                arrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
                if (key == FightKey.Up || key == FightKey.Down)
                {
                    // launcher / slam: shrink the arrow to leave room for the move's name
                    arrow.rectTransform.offsetMin = new Vector2(30f, 44f);
                    arrow.rectTransform.offsetMax = new Vector2(-30f, -12f);
                    var cap = Hud.MakeText("Caption", rt, new Vector2(0.5f, 0f), new Vector2(0f, 8f), TextAlignmentOptions.Bottom, 26f);
                    cap.text = FightInput.Caption(key);
                    cap.color = Palette.Shadow;
                    cap.outlineWidth = 0f;
                    cap.rectTransform.sizeDelta = new Vector2(120f, 34f);
                }
            }
            else
            {
                var letter = Hud.MakeText("Letter", rt, new Vector2(0.5f, 0.5f), Vector2.zero, TextAlignmentOptions.Center, 78f);
                letter.text = key == FightKey.Punch ? "Z" : (key == FightKey.Kick ? "X" : "C");
                letter.outlineWidth = 0f;
                letter.rectTransform.sizeDelta = new Vector2(130f, 130f);
                letter.rectTransform.anchoredPosition = new Vector2(0f, 12f); // leave room for the caption below
                // The caption lives inside the key's face, dark on the light tile, so it is always readable
                var cap = Hud.MakeText("Caption", rt, new Vector2(0.5f, 0f), new Vector2(0f, 10f), TextAlignmentOptions.Bottom, 26f);
                cap.text = FightInput.Caption(key);
                cap.color = Palette.Shadow;
                cap.outlineWidth = 0f;
                cap.rectTransform.sizeDelta = new Vector2(120f, 34f);
            }
        }
        RefreshColors();
    }

    // ------------------------------------------------------------------ move list (the named combos)
    RectTransform moveRoot;
    readonly List<List<Image>> moveTiles = new List<List<Image>>();
    readonly List<TextMeshProUGUI> moveNames = new List<TextMeshProUGUI>();
    float flashRowUntil;
    int flashRow = -1;

    public void ShowMoveList(string[] names, FightKey[][] seqs)
    {
        HideMoveList();
        var go = new GameObject("MoveList", typeof(RectTransform));
        go.transform.SetParent(bars.transform, false);
        moveRoot = go.GetComponent<RectTransform>();
        moveRoot.anchorMin = moveRoot.anchorMax = moveRoot.pivot = new Vector2(0f, 1f);
        moveRoot.anchoredPosition = new Vector2(60f, -270f);
        moveRoot.sizeDelta = new Vector2(520f, names.Length * 66f);

        var title = Hud.MakeText("Title", moveRoot, new Vector2(0f, 1f), new Vector2(0f, 0f), TextAlignmentOptions.TopLeft, 30f);
        title.text = "콤보표   Tab 닫기 · Enter 내 콤보";
        title.textWrappingMode = TextWrappingModes.NoWrap;
        title.fontSize = 26f;
        title.color = Palette.Wall;
        title.outlineColor = (Color32)Palette.Shadow;
        title.outlineWidth = 0.3f;
        title.rectTransform.sizeDelta = new Vector2(520f, 40f);

        for (int r = 0; r < names.Length; r++)
        {
            float y = -48f - r * 72f;
            var name = Hud.MakeText("Name" + r, moveRoot, new Vector2(0f, 1f), new Vector2(0f, y), TextAlignmentOptions.TopLeft, 34f);
            name.text = names[r];
            name.color = Palette.Wall;
            name.outlineColor = (Color32)Palette.Shadow;
            name.outlineWidth = 0.3f;
            name.rectTransform.sizeDelta = new Vector2(225f, 56f);
            name.fontSize = 38f;
            moveNames.Add(name);

            var tiles = new List<Image>();
            for (int i = 0; i < seqs[r].Length; i++)
            {
                var tile = new GameObject("Tile", typeof(RectTransform));
                tile.transform.SetParent(moveRoot, false);
                var rt = tile.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(230f + i * 72f, y);
                rt.sizeDelta = new Vector2(130f, 130f);
                rt.localScale = Vector3.one * 0.5f;
                tiles.Add(BuildKeyFace(rt, seqs[r][i]));
            }
            moveTiles.Add(tiles);
        }
        SetMoveListVisible(moveVisible);   // keep the open/closed state across fights and edits
    }

    public void HideMoveList()
    {
        if (moveRoot != null) Destroy(moveRoot.gameObject);
        moveRoot = null;
        if (moveHint != null) Destroy(moveHint.gameObject);
        moveHint = null;
        moveTiles.Clear();
        moveNames.Clear();
        flashRow = -1;
        ShowEditor(false);
    }

    // ---- open / close the combo window ----
    TextMeshProUGUI moveHint;
    bool moveVisible = true;

    public bool MoveListVisible { get { return moveVisible; } }

    public void ToggleMoveList()
    {
        SetMoveListVisible(!moveVisible);
    }

    public void SetMoveListVisible(bool visible)
    {
        moveVisible = visible;
        if (moveRoot != null) moveRoot.gameObject.SetActive(visible);
        if (moveHint == null && bars != null)
        {
            moveHint = Hud.MakeText("MoveHint", bars.transform, new Vector2(0f, 1f), new Vector2(60f, -270f), TextAlignmentOptions.TopLeft, 30f);
            moveHint.text = "Tab: 콤보표 열기   Enter: 내 콤보 만들기";
            moveHint.color = Palette.Wall;
            moveHint.outlineColor = (Color32)Palette.Shadow;
            moveHint.outlineWidth = 0.3f;
            moveHint.rectTransform.sizeDelta = new Vector2(700f, 44f);
        }
        if (moveHint != null) moveHint.gameObject.SetActive(!visible);
    }

    // ---- combo editor (paused while open) ----
    RectTransform editorRoot;
    RectTransform editorTiles;
    TextMeshProUGUI editorMessage;

    public void ShowEditor(bool on)
    {
        if (!on)
        {
            if (editorRoot != null) Destroy(editorRoot.gameObject);
            editorRoot = null;
            editorTiles = null;
            editorMessage = null;
            if (moveRoot != null) SetMoveListVisible(moveVisible);   // bring the combo window back
            return;
        }
        if (editorRoot != null) return;
        if (moveRoot != null) moveRoot.gameObject.SetActive(false);   // the editor sits on top of it
        if (moveHint != null) moveHint.gameObject.SetActive(false);
        var panel = NewImage("ComboEditor", bars.transform, new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0.92f));
        editorRoot = panel.rectTransform;
        editorRoot.anchorMin = editorRoot.anchorMax = editorRoot.pivot = new Vector2(0.5f, 0.5f);
        editorRoot.anchoredPosition = new Vector2(0f, 20f);
        editorRoot.sizeDelta = new Vector2(1300f, 520f);

        var title = Hud.MakeText("Title", editorRoot, new Vector2(0.5f, 1f), new Vector2(0f, -30f), TextAlignmentOptions.Top, 64f);
        title.text = "내 콤보 만들기";
        title.color = Palette.Accent;
        title.outlineWidth = 0f;
        title.rectTransform.sizeDelta = new Vector2(1200f, 90f);

        var tilesGo = new GameObject("Tiles", typeof(RectTransform));
        tilesGo.transform.SetParent(editorRoot, false);
        editorTiles = tilesGo.GetComponent<RectTransform>();
        editorTiles.anchorMin = editorTiles.anchorMax = editorTiles.pivot = new Vector2(0.5f, 0.5f);
        editorTiles.anchoredPosition = new Vector2(0f, 20f);
        editorTiles.sizeDelta = Vector2.zero;

        editorMessage = Hud.MakeText("Message", editorRoot, new Vector2(0.5f, 0f), new Vector2(0f, 150f), TextAlignmentOptions.Center, 38f);
        editorMessage.color = Palette.Wall;
        editorMessage.outlineWidth = 0f;
        editorMessage.rectTransform.sizeDelta = new Vector2(1200f, 60f);

        var help = Hud.MakeText("Help", editorRoot, new Vector2(0.5f, 0f), new Vector2(0f, 40f), TextAlignmentOptions.Center, 30f);
        help.text = "키를 순서대로 누르세요 (2~5개)  ·  Enter 저장  ·  Backspace 지우기\nDelete 마지막 내 콤보 삭제  ·  Esc 닫기";
        help.color = Palette.Wall;
        help.outlineWidth = 0f;
        help.rectTransform.sizeDelta = new Vector2(1250f, 100f);
    }

    public void SetEditor(List<FightKey> keys, string message)
    {
        if (editorTiles == null) return;
        for (int i = editorTiles.childCount - 1; i >= 0; i--) Destroy(editorTiles.GetChild(i).gameObject);
        int n = keys.Count;
        for (int i = 0; i < n; i++)
        {
            var tile = new GameObject("Tile", typeof(RectTransform));
            tile.transform.SetParent(editorTiles, false);
            var rt = tile.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2((i - (n - 1) / 2f) * 150f, 0f);
            rt.sizeDelta = new Vector2(130f, 130f);
            BuildKeyFace(rt, keys[i]).color = Palette.Accent;
        }
        editorMessage.text = message;
    }

    public bool EditorOpen { get { return editorRoot != null; } }

    /// <summary>Highlights, per combo, how many of its keys the player has already pressed.</summary>
    public void SetMoveProgress(int[] progress)
    {
        for (int r = 0; r < moveTiles.Count; r++)
        {
            int p = r < progress.Length ? progress[r] : 0;
            for (int i = 0; i < moveTiles[r].Count; i++)
                moveTiles[r][i].color = i < p ? Palette.Staff : Palette.Wall;
            moveNames[r].color = p > 0 ? Palette.Accent : Palette.Wall;
        }
    }

    public void FlashMove(int row)
    {
        flashRow = row;
        flashRowUntil = Time.unscaledTime + 0.5f;
        if (row >= 0 && row < moveTiles.Count)
        {
            foreach (var t in moveTiles[row]) t.color = Palette.Accent;
            moveNames[row].color = Palette.Props;
        }
    }

    /// <summary>A key tile (outline + face + arrow or letter) with no caption. Returns the face image for tinting.</summary>
    static Image BuildKeyFace(RectTransform rt, FightKey key)
    {
        var outline = NewImage("Outline", rt, Palette.Shadow);
        Stretch(outline.rectTransform, 0f);
        var fill = NewImage("Fill", rt, Palette.Wall);
        Stretch(fill.rectTransform, 9f);
        bool isArrow = key == FightKey.Left || key == FightKey.Right || key == FightKey.Up || key == FightKey.Down;
        if (isArrow)
        {
            var arrow = NewImage("Arrow", rt, Palette.Shadow);
            arrow.sprite = UiSprites.Arrow();
            Stretch(arrow.rectTransform, 22f);
            float angle = key == FightKey.Left ? 90f : (key == FightKey.Down ? 180f : (key == FightKey.Right ? -90f : 0f));
            arrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
        else
        {
            var letter = Hud.MakeText("Letter", rt, new Vector2(0.5f, 0.5f), Vector2.zero, TextAlignmentOptions.Center, 90f);
            letter.text = key == FightKey.Punch ? "Z" : (key == FightKey.Kick ? "X" : "C");
            letter.outlineWidth = 0f;
            letter.rectTransform.sizeDelta = new Vector2(130f, 130f);
        }
        return fill;
    }

    static void Stretch(RectTransform rt, float inset)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(-inset, -inset);
    }

    void RefreshColors()
    {
        currentIcon = null;
        for (int i = 0; i < iconFills.Count; i++)
        {
            if (iconFills[i] == null) continue;
            if (i < shownProgress) iconFills[i].color = Palette.Staff;                      // done
            else if (i == shownProgress) { iconFills[i].color = Palette.Accent; currentIcon = iconFills[i].transform.parent as RectTransform; } // press this
            else iconFills[i].color = Palette.Wall;                                           // upcoming
        }
        if (currentIcon != null) { /* pulse handled in Update */ }
    }

    // ------------------------------------------------------------------ transitions & banners
    public IEnumerator FadeOverlay(float to, float seconds)
    {
        float from = overlay.color.a;
        float t = 0f;
        while (t < seconds)
        {
            t += Time.unscaledDeltaTime;
            float a = Mathf.Lerp(from, to, Mathf.Clamp01(t / seconds));
            overlay.color = new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, a);
            yield return null;
        }
        overlay.color = new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, to);
    }

    public void ShowImagine(bool on)
    {
        imagineText.color = new Color(Palette.Wall.r, Palette.Wall.g, Palette.Wall.b, on ? 1f : 0f);
    }

    public void Banner(string text, Color color, float seconds, float size = 190f)
    {
        if (bannerRoutine != null) StopCoroutine(bannerRoutine);
        bannerRoutine = StartCoroutine(BannerRoutine(text, color, seconds, size));
    }

    IEnumerator BannerRoutine(string text, Color color, float seconds, float size)
    {
        bannerText.fontSize = size;
        bannerText.text = text;
        bannerText.color = color;
        float t = 0f;
        while (t < seconds)
        {
            t += Time.unscaledDeltaTime;
            float k = t / Mathf.Max(seconds, 0.01f);
            float pop = k < 0.15f ? Mathf.Lerp(2.2f, 1f, k / 0.15f) : 1f + 0.06f * Mathf.Sin(k * 6f);
            bannerText.rectTransform.localScale = Vector3.one * pop;
            yield return null;
        }
        bannerText.text = "";
        bannerText.rectTransform.localScale = Vector3.one;
    }
}
