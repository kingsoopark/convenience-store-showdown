using TMPro;
using UnityEngine;

/// <summary>A comic-book impact word ("WHAP!") that pops, rises and fades at a world position.</summary>
public class FloatingWord : MonoBehaviour
{
    Transform cam;
    TextMeshPro text;
    float age;
    float life;
    Vector3 start;
    float tilt;

    public static void Spawn(string word, Vector3 position, Color color, float seconds = 0.5f, float size = 1f)
    {
        var go = new GameObject("Word");
        go.transform.position = position;
        var fw = go.AddComponent<FloatingWord>();
        fw.cam = Camera.main != null ? Camera.main.transform : null;
        fw.life = seconds;
        fw.start = position;
        fw.tilt = Random.Range(-12f, 12f);

        var tmp = go.AddComponent<TextMeshPro>();
        tmp.text = word;
        tmp.fontSize = 6f * size;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.outlineColor = (Color32)Palette.Shadow;
        tmp.outlineWidth = 0.35f;
        tmp.rectTransform.sizeDelta = new Vector2(4f, 1.2f);
        tmp.textWrappingMode = TextWrappingModes.NoWrap;   // long words ("10 콤보!") must stay on one line
        tmp.overflowMode = TextOverflowModes.Overflow;
        fw.text = tmp;
    }

    void LateUpdate()
    {
        age += Time.deltaTime;
        if (age >= life)
        {
            Destroy(gameObject);
            return;
        }

        float k = age / life;
        if (cam != null)
        {
            transform.rotation = Quaternion.LookRotation(transform.position - cam.position) * Quaternion.Euler(0f, 0f, tilt);
        }
        transform.position = start + Vector3.up * (0.5f * k);

        float pop = k < 0.2f ? Mathf.Lerp(0.3f, 1.25f, k / 0.2f) : Mathf.Lerp(1.25f, 1f, Mathf.Clamp01((k - 0.2f) / 0.2f));
        transform.localScale = Vector3.one * 0.2f * pop;

        var c = text.color;
        c.a = k < 0.7f ? 1f : Mathf.Clamp01((1f - k) / 0.3f);
        text.color = c;
    }
}
