using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Screen-space HUD: day, timer, score, combo, and the end-of-day message.</summary>
public class Hud : MonoBehaviour
{
    TextMeshProUGUI dayText;
    TextMeshProUGUI timeText;
    TextMeshProUGUI scoreText;
    TextMeshProUGUI comboText;
    TextMeshProUGUI messageText;
    TextMeshProUGUI taskText;
    TextMeshProUGUI hintText;
    RectTransform barRoot;
    RectTransform fillRect;
    Image fillImage;
    public static Hud Instance { get; private set; }

    /// <summary>During the imagined fight the store's own HUD text is hidden so it doesn't ghost through the arena.</summary>
    public void SetFightMode(bool on)
    {
        if (dayText != null) dayText.enabled = !on;
        if (timeText != null) timeText.enabled = !on;
        if (scoreText != null) scoreText.enabled = !on;
        if (hintText != null) hintText.enabled = !on;
        if (taskText != null) taskText.enabled = !on;
        if (centerText != null) centerText.enabled = !on;
    }

    TextMeshProUGUI barLabel;
    TextMeshProUGUI centerText;
    TextMeshProUGUI explodeText;
    Image flashImage;

    void Awake()
    {
        Instance = this;
        var canvasGo = new GameObject("HUD Canvas");
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        dayText = MakeText("Day", canvasGo.transform, new Vector2(0f, 1f), new Vector2(40f, -30f), TextAlignmentOptions.TopLeft, 56f);
        timeText = MakeText("Time", canvasGo.transform, new Vector2(0.5f, 1f), new Vector2(0f, -30f), TextAlignmentOptions.Top, 72f);
        scoreText = MakeText("Score", canvasGo.transform, new Vector2(1f, 1f), new Vector2(-40f, -30f), TextAlignmentOptions.TopRight, 56f);
        comboText = MakeText("Combo", canvasGo.transform, new Vector2(1f, 1f), new Vector2(-40f, -100f), TextAlignmentOptions.TopRight, 44f);
        comboText.color = Palette.Props;
        messageText = MakeText("Message", canvasGo.transform, new Vector2(0.5f, 0.5f), Vector2.zero, TextAlignmentOptions.Center, 110f);
        messageText.rectTransform.sizeDelta = new Vector2(1400f, 500f);

        taskText = MakeText("Task", canvasGo.transform, new Vector2(0.5f, 0f), new Vector2(0f, 90f), TextAlignmentOptions.Bottom, 48f);
        taskText.color = Palette.Wall;
        taskText.outlineColor = (Color32)Palette.Shadow;
        taskText.outlineWidth = 0.32f;
        taskText.rectTransform.sizeDelta = new Vector2(1500f, 100f);
        hintText = MakeText("Hint", canvasGo.transform, new Vector2(0f, 0f), new Vector2(40f, 30f), TextAlignmentOptions.BottomLeft, 36f);
        hintText.rectTransform.sizeDelta = new Vector2(900f, 80f);
        hintText.color = Palette.Wall;
        hintText.outlineColor = (Color32)Palette.Shadow;
        hintText.outlineWidth = 0.32f;

        BuildPatienceBar(canvasGo.transform);

        centerText = MakeText("Center", canvasGo.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -170f), TextAlignmentOptions.Center, 84f);
        centerText.rectTransform.sizeDelta = new Vector2(1850f, 320f);
        explodeText = MakeText("Explode", canvasGo.transform, new Vector2(0.5f, 0f), new Vector2(0f, 200f), TextAlignmentOptions.Bottom, 72f);
        explodeText.color = Palette.Props;
        explodeText.rectTransform.sizeDelta = new Vector2(1200f, 110f);

        var flashGo = new GameObject("Flash", typeof(RectTransform), typeof(Image));
        flashGo.transform.SetParent(canvasGo.transform, false);
        var flashRect = flashGo.GetComponent<RectTransform>();
        flashRect.anchorMin = Vector2.zero;
        flashRect.anchorMax = Vector2.one;
        flashRect.offsetMin = Vector2.zero;
        flashRect.offsetMax = Vector2.zero;
        flashImage = flashGo.GetComponent<Image>();
        flashImage.color = new Color(1f, 1f, 1f, 0f);
        flashImage.raycastTarget = false;
    }

    void BuildPatienceBar(Transform parent)
    {
        var rootGo = new GameObject("PatienceBar", typeof(RectTransform), typeof(Image));
        rootGo.transform.SetParent(parent, false);
        barRoot = rootGo.GetComponent<RectTransform>();
        barRoot.anchorMin = barRoot.anchorMax = barRoot.pivot = new Vector2(0.5f, 1f);
        barRoot.anchoredPosition = new Vector2(0f, -140f);
        barRoot.sizeDelta = new Vector2(760f, 44f);
        var bg = rootGo.GetComponent<Image>();
        bg.color = new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0.88f);
        bg.raycastTarget = false;

        var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillGo.transform.SetParent(rootGo.transform, false);
        fillRect = fillGo.GetComponent<RectTransform>();
        fillRect.anchorMin = new Vector2(0f, 0f);
        fillRect.anchorMax = new Vector2(0f, 1f);
        fillRect.offsetMin = new Vector2(5f, 5f);
        fillRect.offsetMax = new Vector2(-5f, -5f);
        fillImage = fillGo.GetComponent<Image>();
        fillImage.raycastTarget = false;

        // Mark where the explode option opens (50%)
        var markGo = new GameObject("Mark50", typeof(RectTransform), typeof(Image));
        markGo.transform.SetParent(rootGo.transform, false);
        markGo.SetActive(false); // brawl mode: the bar is the boss's HP, no 50% mark
        var mark = markGo.GetComponent<RectTransform>();
        mark.anchorMin = new Vector2(0.5f, 0f);
        mark.anchorMax = new Vector2(0.5f, 1f);
        mark.sizeDelta = new Vector2(5f, 0f);
        var markImg = markGo.GetComponent<Image>();
        markImg.color = Palette.Wall;
        markImg.raycastTarget = false;

        // Off to the left so the 50% marker in the middle doesn't cut through the word
        var label = MakeText("Label", rootGo.transform, new Vector2(0.5f, 0.5f), new Vector2(-270f, 0f), TextAlignmentOptions.Center, 28f);
        label.text = "진상 체력";
        barLabel = label;
        label.color = Palette.Wall;
        label.outlineWidth = 0f;
        label.rectTransform.sizeDelta = new Vector2(200f, 44f);

        rootGo.SetActive(false);
    }

    public static TextMeshProUGUI MakeText(string name, Transform parent, Vector2 anchor, Vector2 pos,
        TextAlignmentOptions align, float size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.fontSize = size;
        t.fontStyle = FontStyles.Bold;
        t.color = Palette.Shadow;
        t.alignment = align;
        t.characterSpacing = 3f;
        t.raycastTarget = false;
        t.outlineColor = (Color32)Palette.Wall;
        t.outlineWidth = 0.18f;
        var rt = t.rectTransform;
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(700f, 120f);
        return t;
    }

    void Update()
    {
        var m = StoreManager.Instance;
        if (m == null) return;

        int minutes = (int)(m.TimeLeft / 60f);
        int seconds = (int)(m.TimeLeft % 60f);
        dayText.text = m.FinalMode ? "최종일" : StoreManager.DayNumber + "일차";
        taskText.text = m.DayOver ? ""
            : (m.ChangePhase ? "빳빳한 신권을 골라 주세요!" : (IdleTasks.Instance != null ? IdleTasks.Instance.Hint : ""));
        hintText.text = m.DayOver ? "" : "Esc 메뉴 / M 음악";

        var explosion = ExplosionController.Instance;
        centerText.text = explosion != null && !m.DayOver ? explosion.CenterText : "";
        flashImage.color = new Color(1f, 1f, 1f, explosion != null ? explosion.Flash * 0.85f : 0f);
        bool canExplode = explosion != null && explosion.CanStart();
        explodeText.text = canExplode ? "E: 참교육!" : "";
        if (canExplode) explodeText.rectTransform.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(Time.unscaledTime * 10f));

        var gauge = MentalGauge.Instance;
        bool showBar = gauge != null && gauge.Active && !m.DayOver;
        if (barRoot.gameObject.activeSelf != showBar) barRoot.gameObject.SetActive(showBar);
        if (showBar)
        {
            var max = fillRect.anchorMax;
            max.x = gauge.Value;
            fillRect.anchorMax = max;
            fillImage.color = Palette.Props;
            barLabel.text = gauge.Label;
        }
        timeText.text = m.FinalMode ? "최종전!" : minutes + ":" + seconds.ToString("00");
        scoreText.text = "점수 " + m.Score;
        comboText.text = ""; // the big combo counter is shown in the middle of the screen
        messageText.text = ""; // the results screen takes over at day end
    }
}
