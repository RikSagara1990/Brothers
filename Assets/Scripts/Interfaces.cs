
using System.Numerics;
using UnityEngine;

public interface IUidObject
{
    string UID { get; }
}

public interface ITask
{
    public void StartTask();
    public float GetProgress();
    public bool IsFinished();
    public void Finish();
    public void UpdateTask();
}

public interface IPanelObject
{
    public bool IsNeedShowPanel();
    public UnityEngine.Vector3 GetPanelPosition();
}

public interface ITimerPanelObject : IPanelObject
{
    public bool IsNeedToUpdate();
    public void GetUpdateValue(out float progress, out string remainingTime);
    public void GetInitializeValue(out Sprite icon, out string countStr);
}

public interface ISetActiveObject
{
    public void SetActive(bool Active);
}
