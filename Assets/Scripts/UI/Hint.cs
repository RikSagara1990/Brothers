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
        Vector3 panelPosition = Camera.main.WorldToScreenPoint(_panelObject.GetPanelPosition());
        panelPosition.y += _yOffset;
        transform.parent.position = panelPosition;
    }

    private void Hide()
    {
        if (_animationSequence != null && _animationSequence.IsActive())
            _animationSequence.Kill();

        gameObject.SetActive(false);
         _cameraManager.MovedCamera -= UpdatePosition;
    }

    private void OnDisable()
    {
        CancelInvoke();
    }
}