using UnityEngine;
using DG.Tweening;
using Zenject;

public class Hint : MonoBehaviour
{
    [SerializeField] private RectTransform rectTransform;
    [SerializeField] private float jumpHeight = 50f;
    [SerializeField] private float _yOffset = 50f;

    private Sequence _animationSequence;
    private IPanelObject _panelObject;
    private Vector3 _targetPos;
    private CameraManager _cameraManager;

    [Inject]
    public void Construct(CameraManager cameraManager)
    {
        _cameraManager = cameraManager;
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

    public void ShowJumpingAnimation()
    {
        rectTransform.localPosition = Vector3.zero;

        if (_animationSequence != null && _animationSequence.IsActive())
            _animationSequence.Kill();

        _animationSequence = DOTween.Sequence();
        _animationSequence.Append(rectTransform.DOLocalMoveY(jumpHeight, 0.5f).SetEase(Ease.OutBack));

        _animationSequence.Append(rectTransform.DOLocalMoveY(0, 0.5f).SetEase(Ease.InBack));
        _animationSequence.SetLoops(-1, LoopType.Yoyo);
        Invoke(nameof(Hide), 5f);
    }

    private void UpdatePosition()
    {
        if (_panelObject != null)
            _targetPos = Camera.main.WorldToScreenPoint(_panelObject.GetPanelPosition());

        Vector3 panelPosition = _targetPos;
        panelPosition.y += _yOffset;
        transform.parent.position = _targetPos;
    }

    private void Hide()
    {
        if (_animationSequence != null && _animationSequence.IsActive())
            _animationSequence.Kill();

        gameObject.SetActive(false);
        if (_panelObject != null)
            _cameraManager.MovedCamera -= UpdatePosition;
    }

    private void OnDisable()
    {
        CancelInvoke();
    }
}