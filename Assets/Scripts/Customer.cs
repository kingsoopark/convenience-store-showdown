using UnityEngine;

/// <summary>A customer walking in, waiting in line, being served, and leaving.</summary>
public class Customer : MonoBehaviour
{
    public enum State { Walking, Waiting, Leaving }

    public State state { get; private set; }
    public System.Action<Customer> Arrived;
    public float checkoutStart;
    public CustomerKind Kind;
    public bool IsRude { get { return Kind != CustomerKind.Normal; } }
    public Transform Body;

    const float Speed = 6f;
    Vector3 target;

    public void WalkTo(Vector3 point)
    {
        target = point;
        state = State.Walking;
    }

    public void Leave(Vector3 exitPoint)
    {
        target = exitPoint;
        state = State.Leaving;
    }

    void Update()
    {
        if (state == State.Waiting) return;

        transform.position = Vector3.MoveTowards(transform.position, target, Speed * Time.deltaTime);
        if ((transform.position - target).sqrMagnitude > 0.0001f) return;

        if (state == State.Leaving)
        {
            Destroy(gameObject);
        }
        else
        {
            state = State.Waiting;
            Arrived?.Invoke(this);
        }
    }
}
