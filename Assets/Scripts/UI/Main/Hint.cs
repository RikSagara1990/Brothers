using UnityEngine;
using Zenject;

public class Hint : YoyoAnimation
{
    private IPanelObject _panelObject;
    private Vector3 _targetPos;
    private CameraManager _cameraManager;

    [Inject]
    public void Construct(CameraManager cameraManager)
    {
        _cameraManager = cameraManager;
        _animationDuration = 5f;
        _startAnimationWithOnEnable = false;
    }

    public void Show(IPanelObject panelObject)
    {
        _panelObject = panelObject;
        gameObject.SetActive(true);
        UpdatePosition();
        ShowJumpingAnimation();
        _cameraManager.MovedCamera += UpdatePosition;
    }

    public void Show(Vector3 uiPosition)
    {
        _panelObject = null;
        gameObject.SetActive(true);
        _targetPos = uiPosition;
        UpdatePosition();
        ShowJumpingAnimation();
    }

    private void UpdatePosition()
    {
        if (_panelObject != null)
            _targetPos = Camera.main.WorldToScreenPoint(_panelObject.GetPanelPosition());

        Vector3 panelPosition = _targetPos;
        panelPosition.y += _yOffset;
        transform.parent.position = _targetPos;
    }

    protected override void Hide()
    {
        base.Hide();

        if (_panelObject != null)
            _cameraManager.MovedCamera -= UpdatePosition;
    }
}