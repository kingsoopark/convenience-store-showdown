using UnityEngine;

/// <summary>Drunken sway: rolls the whole customer side to side around their feet while keeping them facing the clerk.</summary>
public class Sway : MonoBehaviour
{
    float phase;

    void Start()
    {
        phase = Random.value * 6.28f;
    }

    void Update()
    {
        float roll = Mathf.Sin(Time.time * 1.7f + phase) * 7f + Mathf.Sin(Time.time * 3.1f + phase * 2f) * 2.5f;
        transform.rotation = Quaternion.Euler(0f, 180f, roll);
    }
}
