using UnityEngine;
using DG.Tweening;

public class YoyoAnimation : MonoBehaviour
{

    [SerializeField] private RectTransform rectTransform;
    [SerializeField] private float jumpHeight = 50f;
    [SerializeField] protected float _yOffset = 50f;
    [SerializeField] protected bool _startAnimationWithOnEnable;
    [SerializeField] protected float _animationDuration = 0;
    [SerializeField] private float _speed = 0.5f;
    [Tooltip("0 - is infinite loop")]

    private Sequence _animationSequence;

    public void OnEnable()
    {
        if (_startAnimationWithOnEnable)
            ShowJumpingAnimation();
    }

    public void ShowJumpingAnimation()
    {
        rectTransform.localPosition = Vector3.up * _yOffset;

        if (_animationSequence != null && _animationSequence.IsActive())
            _animationSequence.Kill();

        _animationSequence = DOTween.Sequence();
        _animationSequence.Append(rectTransform.DOLocalMoveY(jumpHeight, _speed).SetEase(Ease.OutBack));

        _animationSequence.Append(rectTransform.DOLocalMoveY(_yOffset, _speed).SetEase(Ease.InBack));
        _animationSequence.SetLoops(-1, LoopType.Yoyo);

        if(_animationDuration > 0)
        {
            Invoke(nameof(Hide), _animationDuration);
        }
    }

    protected virtual void Hide()
    {
        if (_animationSequence != null && _animationSequence.IsActive())
            _animationSequence.Kill();

        gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        CancelInvoke();
    }
}
