using UnityEngine;

/// <summary>The clerk's patience meter. Fills while a rude customer provokes; opens the explode option at 50%.</summary>
public class MentalGauge : MonoBehaviour
{
    public static MentalGauge Instance { get; private set; }

    public const float OpenThreshold = 0.5f;

    public float Value { get; private set; }
    public bool Active { get; private set; }

    /// <summary>The bar's caption (it shows the boss's remaining HP in the brawl).</summary>
    public string Label = "인내심";

    public void SetFill(float v)
    {
        Value = Mathf.Clamp01(v);
    }
    public bool AtLimit { get { return Value >= 1f; } }
    public bool CanExplode { get { return Active && Value >= OpenThreshold; } }

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void Begin()
    {
        Active = true;
        Value = 0f;
    }

    public void Add(float amount)
    {
        if (!Active) return;
        Value = Mathf.Min(1f, Value + amount);
    }

    public void End()
    {
        Active = false;
        Value = 0f;
    }
}
