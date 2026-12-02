using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// The title screen (shown when the game starts), the pause menu (Esc) and the controls page.
/// While a menu is open the game is frozen and fight input is ignored (see <see cref="Blocking"/>).
/// </summary>
public class MenuScreen : MonoBehaviour
{
    /// <summary>True while any menu is open: the fight and the store ignore the keyboard.</summary>
    public static bool Blocking { get; private set; }

    static bool titleShown;        // the title appears once per run of the game, not on every new day
    static bool showTitleNext;     // "back to title" reloads the scene and asks for the title again

    enum Mode { None, Title, Pause, Controls }

    class Button
    {
        public RectTransform Rect;
        public Image Bg;
        public TextMeshProUGUI Label;
        public Action Action;
    }

    Mode mode = Mode.None;
    Mode controlsReturn = Mode.Title;
    GameObject root;
    readonly List<Button> buttons = new List<Button>();
    int selected;

    void Start()
    {
        foreach (var arg in Environment.GetCommandLineArgs())
        {
            // test switches skip the title so automated runs go straight into the game
            if (arg == "-notitle" || arg == "-autofight") titleShown = true;
        }
        if (!titleShown || showTitleNext)
        {
            titleShown = true;
            showTitleNext = false;
            Open(Mode.Title);
        }
    }

    void OnDestroy()
    {
        Blocking = false;
    }

    // ------------------------------------------------------------------ open / close
    void Open(Mode next)
    {
        mode = next;
        Blocking = true;
        Time.timeScale = 0f;
        Rebuild();
    }

    void Close()
    {
        mode = Mode.None;
        Blocking = false;
        Time.timeScale = 1f;
        if (root != null) Destroy(root);
        root = null;
        buttons.Clear();
    }

    void Update()
    {
        var kb = Keyboard.current;
        var mouse = Mouse.current;

        if (mode == Mode.None)
        {
            var store = StoreManager.Instance;
            if (kb != null && kb.escapeKey.wasPressedThisFrame && store != null && !store.DayOver) Open(Mode.Pause);
            return;
        }

        Time.timeScale = 0f;   // keep it frozen even if a hit-stop tried to end

        if (kb != null)
        {
            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (mode == Mode.Controls) Open(controlsReturn);
                else if (mode == Mode.Pause) Close();
            }
            if (buttons.Count > 0)
            {
                if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) selected = (selected + 1) % buttons.Count;
                if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) selected = (selected + buttons.Count - 1) % buttons.Count;
                if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) Activate(selected);
            }
        }

        if (mouse != null && mode != Mode.None)
        {
            Vector2 p = mouse.position.ReadValue();
            for (int i = 0; i < buttons.Count; i++)
            {
                if (buttons[i].Rect != null && RectTransformUtility.RectangleContainsScreenPoint(buttons[i].Rect, p, null))
                {
                    if (mouse.delta.ReadValue().sqrMagnitude > 0.01f) selected = i;
                    if (mouse.leftButton.wasPressedThisFrame) { selected = i; Activate(i); break; }
                }
            }
        }

        // highlight the selected button
        for (int i = 0; i < buttons.Count; i++)
        {
            bool on = i == selected;
            buttons[i].Bg.color = on ? Palette.Accent : Palette.Wall;
            buttons[i].Rect.localScale = Vector3.one * (on ? 1.04f + 0.01f * Mathf.Sin(Time.unscaledTime * 8f) : 1f);
        }
    }

    void Activate(int index)
    {
        if (index < 0 || index >= buttons.Count) return;
        Sfx.Play(Sfx.Id.Select, 0.8f, 1f);
        var action = buttons[index].Action;
        if (action != null) action();
    }

    // ------------------------------------------------------------------ building the screens
    void Rebuild()
    {
        if (root != null) Destroy(root);
        buttons.Clear();
        selected = 0;

        root = new GameObject("Menu Canvas");
        root.transform.SetParent(transform, false);
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Panel(root.transform, "Dim", Vector2.zero, new Vector2(4000f, 3000f),
            new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, mode == Mode.Title ? 0.93f : 0.8f));

        switch (mode)
        {
            case Mode.Title: BuildTitle(); break;
            case Mode.Pause: BuildPause(); break;
            case Mode.Controls: BuildControls(); break;
        }
    }

    void BuildTitle()
    {
        var title = Text("Title", new Vector2(0f, 300f), 150f, Palette.Accent, 1700f, 220f);
        title.text = "편의점 참교육";
        var sub = Text("Sub", new Vector2(0f, 175f), 52f, Palette.Wall, 1500f, 90f);
        sub.text = "알바생의 상상 속 격투!";

        Progress.EnsureLoaded();
        bool hasSave = Progress.Day > 1 || Progress.Coins > 0 || Progress.Cleared || Progress.TotalKos > 0;
        float y = 90f;
        const float step = 95f;
        if (hasSave)
        {
            string day = Progress.IsFinalDay ? "최종일" : Progress.Day + "일차";
            AddButton("이어하기  " + day + " / 코인 " + Progress.Coins, y, () => Close());
        }
        else
        {
            AddButton("게임 시작", y, () => Close());
        }
        y -= step;
        AddButton("조작법", y, () => { controlsReturn = Mode.Title; Open(Mode.Controls); });
        y -= step;
        AddSettingButtons(ref y, step);
        if (hasSave)
        {
            AddButton("처음부터 다시 (저장 삭제)", y, () => { Progress.Reset(); Close(); ReloadScene(false); });
            y -= step;
        }
#if !UNITY_WEBGL
        AddButton("종료", y, Quit);   // a web page can't quit; the browser tab is the exit
#endif

        var hint = Text("Hint", new Vector2(0f, -470f), 32f, Palette.Wall, 1500f, 50f);
        hint.text = "방향키 위/아래로 고르고 Enter, 또는 마우스 클릭";
    }

    void BuildPause()
    {
        var title = Text("Title", new Vector2(0f, 290f), 110f, Palette.Accent, 1500f, 160f);
        title.text = "일시정지";
        float y = 150f;
        const float step = 95f;
        AddButton("계속하기", y, Close);
        y -= step;
        AddButton("조작법", y, () => { controlsReturn = Mode.Pause; Open(Mode.Controls); });
        y -= step;
        AddSettingButtons(ref y, step);
        AddButton("타이틀로", y, () => { Close(); ReloadScene(true); });
        y -= step;
#if !UNITY_WEBGL
        AddButton("종료", y, Quit);
#endif
    }

    /// <summary>Music and full-screen switches (shared by the title and the pause menu).</summary>
    void AddSettingButtons(ref float y, float step)
    {
        AddButton("음악: " + (Music.Muted ? "꺼짐" : "켜짐"), y, () => { Music.ToggleMute(); RebuildKeepSelection(); });
        y -= step;
        AddButton("전체 화면: " + (Screen.fullScreen ? "켜짐" : "꺼짐"), y, () =>
        {
            Screen.fullScreenMode = Screen.fullScreen ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow;
            RebuildKeepSelection();
        });
        y -= step;
    }

    void RebuildKeepSelection()
    {
        int keep = selected;
        Rebuild();
        selected = Mathf.Clamp(keep, 0, Mathf.Max(0, buttons.Count - 1));
    }

    void BuildControls()
    {
        Panel(root.transform, "Border", Vector2.zero, new Vector2(1500f, 900f), Palette.Shadow);
        Panel(root.transform, "Card", Vector2.zero, new Vector2(1470f, 870f), Palette.Wall);

        var title = Hud.MakeText("Title", root.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 360f), TextAlignmentOptions.Center, 76f);
        title.rectTransform.sizeDelta = new Vector2(1300f, 110f);
        title.text = "조작법";

        var body = Hud.MakeText("Body", root.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 300f), TextAlignmentOptions.TopLeft, 40f);
        body.rectTransform.pivot = new Vector2(0.5f, 1f);
        body.rectTransform.anchoredPosition = new Vector2(0f, 290f);
        body.rectTransform.sizeDelta = new Vector2(1300f, 600f);
        body.outlineWidth = 0f;
        body.lineSpacing = 12f;
        body.text =
            "<color=#" + ColorUtility.ToHtmlStringRGB(Palette.Props) + ">Z</color>  펀치        " +
            "<color=#" + ColorUtility.ToHtmlStringRGB(Palette.Props) + ">X</color>  킥        " +
            "<color=#" + ColorUtility.ToHtmlStringRGB(Palette.Props) + ">C</color>  무기 (진상마다 약점 무기가 있어요!)\n" +
            "<color=#" + ColorUtility.ToHtmlStringRGB(Palette.Props) + ">방향키 위</color>  진상을 공중으로 띄우기 (뜬 동안 공중 콤보)\n" +
            "<color=#" + ColorUtility.ToHtmlStringRGB(Palette.Props) + ">방향키 아래</color>  공중의 진상을 바닥에 꽂기\n" +
            "<color=#" + ColorUtility.ToHtmlStringRGB(Palette.Props) + ">방향키 좌/우</color>  대시  (WASD도 돼요)\n" +
            "\n" +
            "진상이 머리 위에 빨간 \"!\"를 띄우면 곧 공격해요.\n" +
            "맞기 직전에 <color=#" + ColorUtility.ToHtmlStringRGB(Palette.Props) + ">왼쪽/아래/위</color> 방향키로 피하면 반격 기회!\n" +
            "여러 기술을 섞어 끊김 없이 때릴수록 스타일 랭크가 올라가요!\n" +
            "\n" +
            "<color=#" + ColorUtility.ToHtmlStringRGB(Palette.Props) + ">Tab</color> 콤보표 열기/닫기      " +
            "<color=#" + ColorUtility.ToHtmlStringRGB(Palette.Props) + ">M</color> 음악 켜기/끄기      " +
            "<color=#" + ColorUtility.ToHtmlStringRGB(Palette.Props) + ">Esc</color> 일시정지";

        AddButton("돌아가기", -370f, () => Open(controlsReturn));
    }

    // ------------------------------------------------------------------ actions
    void ReloadScene(bool backToTitle)
    {
        if (backToTitle) showTitleNext = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ------------------------------------------------------------------ small UI helpers
    void AddButton(string label, float y, Action action)
    {
        // a container (hit area + hover scale) holding a dark outline, the colored face and the label
        var box = new GameObject("Button", typeof(RectTransform));
        box.transform.SetParent(root.transform, false);
        var rt = box.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, y);
        rt.sizeDelta = new Vector2(980f, 90f);
        Panel(rt, "Outline", Vector2.zero, new Vector2(996f, 106f), Palette.Shadow);
        var face = Panel(rt, "Face", Vector2.zero, new Vector2(980f, 90f), Palette.Wall);
        var text = Hud.MakeText("Label", rt, new Vector2(0.5f, 0.5f), Vector2.zero, TextAlignmentOptions.Center, 46f);
        text.rectTransform.sizeDelta = new Vector2(940f, 80f);
        text.outlineWidth = 0f;
        text.text = label;
        buttons.Add(new Button { Rect = rt, Bg = face.GetComponent<Image>(), Label = text, Action = action });
    }

    TextMeshProUGUI Text(string name, Vector2 pos, float size, Color color, float width, float height)
    {
        var t = Hud.MakeText(name, root.transform, new Vector2(0.5f, 0.5f), pos, TextAlignmentOptions.Center, size);
        t.rectTransform.sizeDelta = new Vector2(width, height);
        t.color = color;
        t.outlineColor = (Color32)Palette.Shadow;
        t.outlineWidth = 0.3f;
        return t;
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
}
