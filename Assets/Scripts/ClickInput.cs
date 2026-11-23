using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Left click: pick the 2D collider under the cursor and forward to its IClickable.</summary>
public class ClickInput : MonoBehaviour
{
    Camera cam;

    void Awake()
    {
        cam = Camera.main;
    }

    void Update()
    {
        var mouse = Mouse.current;
        if (mouse == null || cam == null) return;
        if (!mouse.leftButton.wasPressedThisFrame) return;

        var store = StoreManager.Instance;
        if (store != null && store.DayOver)
        {
            store.Restart();
            return;
        }

        Vector2 world = cam.ScreenToWorldPoint(mouse.position.ReadValue());
        var hit = Physics2D.OverlapPoint(world);
        if (hit != null && hit.TryGetComponent<IClickable>(out var clickable))
        {
            clickable.OnClicked();
        }
    }
}
