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

    void Awake()
    {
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
        taskText.color = Palette.Counter;
        taskText.rectTransform.sizeDelta = new Vector2(1500f, 100f);
        hintText = MakeText("Hint", canvasGo.transform, new Vector2(0f, 0f), new Vector2(40f, 30f), TextAlignmentOptions.BottomLeft, 36f);
        hintText.rectTransform.sizeDelta = new Vector2(900f, 80f);
    }

    static TextMeshProUGUI MakeText(string name, Transform parent, Vector2 anchor, Vector2 pos,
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
        dayText.text = "DAY 1";
        taskText.text = IdleTasks.Instance != null && !m.DayOver ? IdleTasks.Instance.Hint : "";
        hintText.text = m.DayOver ? "" : "SPACE: TURN AROUND";
        timeText.text = minutes + ":" + seconds.ToString("00");
        scoreText.text = "SCORE " + m.Score;
        comboText.text = m.Combo >= 2 ? "COMBO x" + m.Combo : "";
        messageText.text = m.DayOver
            ? "TIME UP\nSCORE " + m.Score + "\n<size=40%>CLICK TO RESTART</size>"
            : "";
    }
}
