using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Left click: raycast from the first-person camera and forward to the hit IClickable.</summary>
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

        Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());
        if (Physics.Raycast(ray, out var hit, 30f) && hit.collider.TryGetComponent<IClickable>(out var clickable))
        {
            clickable.OnClicked();
        }
    }
}
