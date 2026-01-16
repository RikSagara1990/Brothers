using UnityEngine;

public abstract class CharacterTaskRunner : MonoBehaviour
{
    protected ITask _task;
    public virtual void SetAction(ActionType actionType) { }
    public virtual string GetUID() { return gameObject.name; }
    public virtual void LookTo(Vector3 direction) { }
    protected virtual void HideView() { }

    public virtual bool IsLookToVector(Vector3 vector3)
    {
        Vector3 viewPosition = transform.position;
        Vector3 currentForward = transform.forward;
        Vector3 directionToNext = (vector3 - viewPosition).normalized;
        float angle = Vector3.Angle(currentForward, directionToNext);
        return angle == 0;
    }

    public virtual void SetPositionWithRotation(Vector3 vector3)
    {
        if (!IsLookToVector(vector3))
        {
            Vector3 direction = (vector3 - transform.position).normalized;
            LookTo(direction);
        }
        transform.position = vector3;
    }

    public virtual Vector3 GetPosition()
    {
        return transform.position;
    }


    public virtual void SetTask(ITask task)
    {
        if (task == null)
            return;

        _task = task;
    }

    public virtual void RemoveTask(ITask task)
    {
        if (_task != task)
            return;

        _task = null;
    }

    public bool IsHaveTask()
    {
        return _task != null;
    }

    public bool IsHaveTask(ITask task)
    {
        return _task == task;
    }
}
