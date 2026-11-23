using UnityEngine;

/// <summary>Idle breathing bob so nothing in frame is statuary.</summary>
public class Wobble : MonoBehaviour
{
    public float amplitude = 0.04f;
    public float frequency = 0.9f;

    Vector3 basePos;
    float phase;

    void Start()
    {
        basePos = transform.localPosition;
        phase = Random.value * 6.2832f;
    }

    void Update()
    {
        float y = Mathf.Sin(Time.time * frequency * 6.2832f + phase) * amplitude;
        transform.localPosition = basePos + Vector3.up * y;
    }
}
