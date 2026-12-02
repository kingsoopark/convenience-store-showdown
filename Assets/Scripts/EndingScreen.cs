using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>The ending: shown after the Grand Master of Rude Customers is beaten.</summary>
public class EndingScreen : MonoBehaviour
{
    bool started;
    bool finished;
    GameObject root;
    Image dim;
    TextMeshProUGUI hint;

    void Update()
    {
        var store = StoreManager.Instance;
        if (store == null || !store.DayOver || !store.FinalWon) return;
        if (!started)
        {
            started = true;
            StartCoroutine(Play(store));
            return;
        }
        if (!finished) return;

        if (hint != null) hint.rectTransform.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(Time.unscaledTime * 6f));

        var mouse = Mouse.current;
        var kb = Keyboard.current;
        if (kb != null && kb.rKey.wasPressedThisFrame)
        {
            // a completely fresh start
            Progress.Reset();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
        else if ((mouse != null && mouse.leftButton.wasPressedThisFrame) || (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)))
        {
            store.Restart();   // keep playing: the shop and free mode go on
        }
    }

    IEnumerator Play(StoreManager store)
    {
        root = new GameObject("Ending Canvas");
        root.transform.SetParent(transform, false);
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var dimGo = new GameObject("Dim", typeof(RectTransform), typeof(Image));
        dimGo.transform.SetParent(root.transform, false);
        var drt = dimGo.GetComponent<RectTransform>();
        drt.anchorMin = Vector2.zero; drt.anchorMax = Vector2.one; drt.offsetMin = Vector2.zero; drt.offsetMax = Vector2.zero;
        dim = dimGo.GetComponent<Image>();
        dim.raycastTarget = false;
        dim.color = new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0f);

        // fade the world out
        float t = 0f;
        while (t < 1.2f)
        {
            t += Time.unscaledDeltaTime;
            dim.color = new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, Mathf.Lerp(0f, 0.96f, t / 1.2f));
            yield return null;
        }

        yield return Line("진상 대마왕이 쓰러졌다.", 70f, 250f, Palette.Wall, 1.6f);
        yield return Line("편의점에 평화가 찾아왔다...", 70f, 140f, Palette.Wall, 1.6f);
        yield return Line("알바생의 시급은 그대로지만.", 56f, 40f, Palette.Wall, 2.0f);
        yield return Line("참교육 완료!", 150f, -110f, Palette.Accent, 2.2f, true);

        var stats = Hud.MakeText("EndStats", root.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -260f), TextAlignmentOptions.Center, 38f);
        stats.rectTransform.sizeDelta = new Vector2(1500f, 130f);
        stats.color = Palette.Wall;
        stats.outlineColor = (Color32)Palette.Shadow;
        stats.text = "걸린 날 " + StoreManager.DayNumber + "일   ·   참교육한 진상 " + Progress.TotalKos + "명   ·   쓴 코인 " + Progress.TotalSpent + "\n"
                     + "이 가게의 진짜 영웅은 바로 당신!";
        Sfx.Play(Sfx.Id.Star, 1f, 1.5f);
        yield return Wait(1.2f);

        hint = Hud.MakeText("EndHint", root.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -400f), TextAlignmentOptions.Center, 36f);
        hint.rectTransform.sizeDelta = new Vector2(1700f, 70f);
        hint.color = Palette.Props;
        hint.outlineColor = (Color32)Palette.Shadow;
        hint.text = "클릭: 계속 플레이 (코인 상점 · 자유 모드)     R: 처음부터 다시";
        finished = true;
    }

    IEnumerator Line(string text, float size, float y, Color color, float hold, bool big = false)
    {
        var tmp = Hud.MakeText("EndLine", root.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, y), TextAlignmentOptions.Center, size);
        tmp.rectTransform.sizeDelta = new Vector2(1700f, 200f);
        tmp.color = new Color(color.r, color.g, color.b, 0f);
        tmp.outlineColor = (Color32)Palette.Shadow;
        tmp.text = text;
        Sfx.Play(big ? Sfx.Id.Finisher : Sfx.Id.Select, 0.9f, big ? 1.1f : 1f);

        float t = 0f;
        while (t < 0.5f)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / 0.5f);
            tmp.color = new Color(color.r, color.g, color.b, k);
            tmp.rectTransform.localScale = Vector3.one * (big ? Mathf.Lerp(1.6f, 1f, k) : 1f);
            yield return null;
        }
        yield return Wait(hold - 0.5f);
    }

    static IEnumerator Wait(float seconds)
    {
        float t = 0f;
        while (t < seconds) { t += Time.unscaledDeltaTime; yield return null; }
    }
}
