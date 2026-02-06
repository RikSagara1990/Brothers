using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using TMPro;

public class FadeOutRisingObject : MonoBehaviour
{
    [SerializeField] private Image image;
    [SerializeField] private TextMeshProUGUI countText;
    [SerializeField] private float riseHeight = 100f;
    [SerializeField] private float riseDuration = 1f;
    [SerializeField] private float fadeDuration = 0.8f;
    [SerializeField] private Ease riseEase = Ease.OutQuad;
    [SerializeField] Color addingColor = Color.green;
    [SerializeField] Color removingColor = Color.red;
    private Vector3 _initialPosition = Vector3.zero;

    public void OnAwake()
    {
        if (_initialPosition == Vector3.zero)
            _initialPosition = transform.localPosition;
    }

    public void ShowAddingValue(string countStr)
    {
        if (_initialPosition == Vector3.zero)
            _initialPosition = transform.localPosition;

        gameObject.SetActive(true);
        countText.color = addingColor;
        countText.text = countStr;

        transform.DOComplete();

       Vector3 startPos = _initialPosition;
        transform.localPosition = startPos;

        Sequence sequence = DOTween.Sequence();

        sequence.Join(transform.DOLocalMoveY(riseHeight, riseDuration).SetEase(riseEase).From(startPos));

        sequence.OnComplete(() => gameObject.SetActive(false));
    }

    public void ShowRemovingValue(string countStr)
    {
        if (_initialPosition == Vector3.zero)
            _initialPosition = transform.localPosition;

        gameObject.SetActive(true);
        countText.color = removingColor;
        countText.text = countStr;

        transform.DOComplete();

        Vector3 startPos = _initialPosition + Vector3.up * riseHeight;
        transform.localPosition = startPos;

        Sequence sequence = DOTween.Sequence();
        sequence.Join(transform.DOLocalMoveY(_initialPosition.y, riseDuration).SetEase(riseEase).From(startPos));

        sequence.OnComplete(() => gameObject.SetActive(false));
    }
}