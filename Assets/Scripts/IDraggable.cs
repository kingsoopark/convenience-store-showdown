using UnityEngine;

public interface IDraggable
{
    bool CanDrag { get; }
    Vector3 Position { get; }
    void OnDragStart();
    void OnDrag(Vector3 worldPoint);
    void OnDragEnd();
}
