using TMPro;
using UnityEngine;

/// <summary>A billboarded world-space speech bubble that fades away after a moment.</summary>
public class SpeechBubble : MonoBehaviour
{
    Transform cam;
    float life;

    public static SpeechBubble Create(Transform parent, string text, Vector3 localPos, float seconds)
    {
        var go = new GameObject("Bubble");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = Vector3.one * 0.75f;
        var bubble = go.AddComponent<SpeechBubble>();
        bubble.life = seconds;
        bubble.cam = Camera.main != null ? Camera.main.transform : null;

        Prim.Make(PrimitiveType.Cube, go.transform, "Outline", Palette.Shadow, new Vector3(0f, 0f, 0.02f), new Vector3(2.7f, 0.8f, 0.02f));
        Prim.Make(PrimitiveType.Cube, go.transform, "Fill", Palette.Wall, Vector3.zero, new Vector3(2.6f, 0.7f, 0.02f));

        var textGo = new GameObject("Text");
        textGo.transform.SetParent(go.transform, false);
        textGo.transform.localPosition = new Vector3(0f, 0f, -0.02f);
        var tmp = textGo.AddComponent<TextMeshPro>();
        tmp.text = text;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = Palette.Shadow;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 1f;
        tmp.fontSizeMax = 3.4f;
        tmp.rectTransform.sizeDelta = new Vector2(2.45f, 0.6f);
        return bubble;
    }

    void LateUpdate()
    {
        if (cam != null)
        {
            transform.rotation = Quaternion.LookRotation(transform.position - cam.position);
        }

        life -= Time.deltaTime;
        if (life <= 0f) Destroy(gameObject);
    }
}
