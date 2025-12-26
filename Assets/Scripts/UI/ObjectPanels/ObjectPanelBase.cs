using UnityEngine;
using Zenject;

public abstract class ObjectPanelBase<T> : MonoBehaviour where T : IPanelObject
{
    protected CameraManager _cameraManager;
    protected UIManager _uiManager;

    [Inject]
    public void Construct(CameraManager cameraManager, UIManager uiManager)
    {
        _cameraManager = cameraManager;
        _uiManager = uiManager;
    }

    public abstract void Initialize(T panelObject);
    public abstract PanelType GetPanelType();
}
