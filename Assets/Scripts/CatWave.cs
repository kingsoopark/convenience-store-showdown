using UnityEngine;

/// <summary>The lucky cat's raised paw: waves back and forth.</summary>
public class CatWave : MonoBehaviour
{
    float baseZ;

    void Start() { baseZ = transform.localEulerAngles.z; }

    void Update()
    {
        var e = transform.localEulerAngles;
        e.z = baseZ + Mathf.Sin(Time.time * 4f) * 22f;
        transform.localEulerAngles = e;
    }
}
