using DG.Tweening;
using UnityEngine;

public class UpHideAnimation : MonoBehaviour
{
    [SerializeField] private float riseHeight = 100f;
    [SerializeField] private float riseDuration = 1f;
    [SerializeField] private float fadeDuration = 0.8f;
    [SerializeField] private Ease riseEase = Ease.OutQuad;
    [SerializeField] protected bool _startAnimationWithOnEnable;
    private Vector3 _initialPosition = Vector3.zero;

    public void OnAwake()
    {
        if (_initialPosition == Vector3.zero)
            _initialPosition = transform.localPosition;
    }

    public void OnEnable()
    {
        if (_startAnimationWithOnEnable)
            Show();
    }

    public void Show()
    {
        if (_initialPosition == Vector3.zero)
            _initialPosition = transform.localPosition;

        transform.DOComplete();

        Sequence sequence = DOTween.Sequence();

        sequence.Join(transform.DOLocalMoveY(_initialPosition.y + riseHeight, riseDuration).SetEase(riseEase).From(_initialPosition.y));

        sequence.OnComplete(() => gameObject.SetActive(false));
    }
}
