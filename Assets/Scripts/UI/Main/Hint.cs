using UnityEngine;
using Zenject;

public class Hint : YoyoAnimation
{
    private IPanelObject _panelObject;
    private ISelectableObject _selectableObject;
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
        ClearValue();
        _panelObject = panelObject;
        Show();
        _cameraManager.MovedCamera += UpdatePosition;
    }

    public void Show(ISelectableObject selectableObject)
    {
        ClearValue();
        _selectableObject = selectableObject;
        Show();
        _cameraManager.MovedCamera += UpdatePosition;
    }

    public void Show(Vector3 uiPosition)
    {
        ClearValue();
        _targetPos = uiPosition;
        Show();
    }

    private void Show()
    {
        gameObject.SetActive(true);
        UpdatePosition();
        ShowJumpingAnimation();
    }

    private void ClearValue()
    {
        _selectableObject = null;
        _panelObject = null;
        if (gameObject.activeSelf)
            Hide();
    }

    private void UpdatePosition()
    {
        if (_panelObject != null)
            _targetPos = Camera.main.WorldToScreenPoint(_panelObject.GetPanelPosition());

        if (_selectableObject != null)
            _targetPos = Camera.main.WorldToScreenPoint(_selectableObject.GetSelectablePanelPosition());

        Vector3 panelPosition = _targetPos;
        panelPosition.y += _yOffset;
        transform.position = _targetPos;
    }

    protected override void Hide()
    {
        base.Hide();

        if (_panelObject != null)
            _cameraManager.MovedCamera -= UpdatePosition;
    }
}