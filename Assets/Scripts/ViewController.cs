using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Clerk head turn: Space swings the camera between the counter and the shelf behind.</summary>
public class ViewController : MonoBehaviour
{
    public static ViewController Instance { get; private set; }

    const float CounterPitch = 9f;
    const float ShelfPitch = 6f;
    const float TurnSpeed = 540f;

    Camera cam;
    float yaw;
    float targetYaw;
    float shakeAmp;
    float shakeLeft;
    float shakeDuration = 0.01f;

    /// <summary>Brawl mode: Space is the attack button, so turning around is off.</summary>
    public static bool AllowTurn = true;

    const float BaseFov = 60f;
    float fovKick;

    /// <summary>Punch the field of view inward for a moment (impact "zoom").</summary>
    public void Kick(float degrees)
    {
        fovKick = Mathf.Max(fovKick, degrees);
    }

    /// <summary>Rattle the clerk's view. amplitude is in degrees.</summary>
    public void Shake(float amplitude, float seconds)
    {
        shakeAmp = Mathf.Max(shakeAmp, amplitude);
        shakeLeft = seconds;
        shakeDuration = Mathf.Max(seconds, 0.01f);
    }

    public bool AtShelf { get { return targetYaw > 90f; } }

    void Awake()
    {
        Instance = this;
        cam = Camera.main;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void FaceCounter()
    {
        targetYaw = 0f;
    }

    void Update()
    {
        if (cam == null) return;

        var store = StoreManager.Instance;
        bool dayOver = store != null && store.DayOver;
        if (dayOver) targetYaw = 0f;

        var kb = Keyboard.current;
        // Space is the barrage button during an explosion, so turning around is disabled then.
        bool exploding = ExplosionController.Instance != null && ExplosionController.Instance.Active;
        if (AllowTurn && !dayOver && !exploding && kb != null && kb.spaceKey.wasPressedThisFrame)
        {
            targetYaw = AtShelf ? 0f : 180f;
            Sfx.Play(Sfx.Id.Turn);
        }

        yaw = Mathf.MoveTowardsAngle(yaw, targetYaw, TurnSpeed * Time.deltaTime);
        float k = Mathf.InverseLerp(0f, 180f, Mathf.Abs(Mathf.DeltaAngle(0f, yaw)));
        float pitch = Mathf.Lerp(CounterPitch, ShelfPitch, k);
        Vector3 jitter = Vector3.zero;
        if (shakeLeft > 0f)
        {
            shakeLeft -= Time.deltaTime;
            float fade = Mathf.Clamp01(shakeLeft / shakeDuration);
            jitter = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * shakeAmp * fade;
            if (shakeLeft <= 0f) shakeAmp = 0f;
        }
        cam.transform.rotation = Quaternion.Euler(pitch + jitter.x, yaw + jitter.y, jitter.z);

        fovKick = Mathf.MoveTowards(fovKick, 0f, 40f * Time.unscaledDeltaTime);
        cam.fieldOfView = BaseFov - fovKick;
    }
}
