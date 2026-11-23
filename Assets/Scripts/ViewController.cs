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
        if (!dayOver && kb != null && kb.spaceKey.wasPressedThisFrame)
        {
            targetYaw = AtShelf ? 0f : 180f;
        }

        yaw = Mathf.MoveTowardsAngle(yaw, targetYaw, TurnSpeed * Time.deltaTime);
        float k = Mathf.InverseLerp(0f, 180f, Mathf.Abs(Mathf.DeltaAngle(0f, yaw)));
        float pitch = Mathf.Lerp(CounterPitch, ShelfPitch, k);
        cam.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }
}
