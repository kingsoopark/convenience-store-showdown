using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>A product on the customers' side shelves. A drunk customer knocks them off; restocking puts them back.</summary>
public class ShelfProduct : MonoBehaviour
{
    public static readonly List<ShelfProduct> All = new List<ShelfProduct>();

    public static int FallenCount
    {
        get
        {
            int n = 0;
            foreach (var p in All) if (p != null && p.fallen) n++;
            return n;
        }
    }

    bool fallen;
    Vector3 homePos;
    Quaternion homeRot;

    void Awake()
    {
        homePos = transform.position;
        homeRot = transform.rotation;
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    /// <summary>Knock a few random standing products off the shelves.</summary>
    public static void KnockDown(int count)
    {
        var standing = All.FindAll(p => p != null && !p.fallen);
        for (int i = 0; i < count && standing.Count > 0; i++)
        {
            int k = Random.Range(0, standing.Count);
            standing[k].Fall();
            standing.RemoveAt(k);
        }
    }

    public static void RestoreAll()
    {
        foreach (var p in new List<ShelfProduct>(All))
        {
            if (p != null && p.fallen) p.Restore();
        }
    }

    void Fall()
    {
        fallen = true;
        StopAllCoroutines();
        StartCoroutine(FallRoutine());
    }

    IEnumerator FallRoutine()
    {
        // Tumbles toward the counter side and settles on the floor.
        Vector3 v = new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(0.5f, 2f), Random.Range(-2.5f, -0.8f));
        Vector3 spin = Random.insideUnitSphere * 540f;
        const float floorY = 0.15f;
        while (transform.position.y > floorY)
        {
            v.y -= 12f * Time.deltaTime;
            transform.position += v * Time.deltaTime;
            transform.Rotate(spin * Time.deltaTime);
            yield return null;
        }
        var p = transform.position;
        p.y = floorY;
        transform.position = p;
        transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), Random.value < 0.5f ? 90f : 0f);
    }

    void Restore()
    {
        StopAllCoroutines();
        fallen = false;
        transform.position = homePos;
        transform.rotation = homeRot;
    }
}
