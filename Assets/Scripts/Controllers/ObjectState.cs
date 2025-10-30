using UnityEngine;

public abstract class ObjectState : MonoBehaviour
{
    protected State _state;
    public bool IsUpdate() => _state == State.Update;

    protected virtual void ToUpdate()
    {
        _state = State.Update;
    }

    protected virtual void Done()
    {
        _state = State.Done;
    }
}
