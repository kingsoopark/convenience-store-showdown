using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Mouse for the first-person clerk: click (IClickable), drag (IDraggable), scrub with button held (IScrubbable).
/// </summary>
public class ClickInput : MonoBehaviour
{
    Camera cam;
    IDraggable dragging;
    Plane dragPlane;
    Vector3 dragOffset;
    Vector3 lastScrubPoint;
    bool hasLastScrub;

    void Awake()
    {
        cam = Camera.main;
    }

    void Update()
    {
        var mouse = Mouse.current;
        if (mouse == null || cam == null) return;

        Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());

        if (mouse.leftButton.wasPressedThisFrame)
        {
            var store = StoreManager.Instance;
            if (store != null && store.DayOver)
            {
                store.Restart();
                return;
            }

            hasLastScrub = false;
            if (Physics.Raycast(ray, out var hit, 30f))
            {
                if (hit.collider.TryGetComponent<IClickable>(out var clickable))
                {
                    clickable.OnClicked();
                }
                else if (hit.collider.TryGetComponent<IDraggable>(out var draggable) && draggable.CanDrag)
                {
                    dragging = draggable;
                    dragPlane = new Plane(-cam.transform.forward, draggable.Position);
                    dragOffset = Vector3.zero;
                    if (dragPlane.Raycast(ray, out float enter))
                    {
                        dragOffset = draggable.Position - ray.GetPoint(enter);
                    }
                    draggable.OnDragStart();
                }
            }
        }

        if (mouse.leftButton.isPressed)
        {
            if (dragging != null)
            {
                if (dragPlane.Raycast(ray, out float enter))
                {
                    dragging.OnDrag(ray.GetPoint(enter) + dragOffset);
                }
            }
            else if (Physics.Raycast(ray, out var hit, 30f) && hit.collider.TryGetComponent<IScrubbable>(out var scrubbable))
            {
                if (hasLastScrub) scrubbable.Scrub(Vector3.Distance(hit.point, lastScrubPoint));
                lastScrubPoint = hit.point;
                hasLastScrub = true;
            }
            else
            {
                hasLastScrub = false;
            }
        }

        if (mouse.leftButton.wasReleasedThisFrame && dragging != null)
        {
            dragging.OnDragEnd();
            dragging = null;
        }
    }
}
