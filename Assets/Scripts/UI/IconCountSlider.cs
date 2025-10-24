using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class IconCountSlider : MonoBehaviour
{
    [SerializeField] private Image _icon;
    [SerializeField] private TextMeshProUGUI _tMP;
    [SerializeField] private Slider _slider;

    public void Initialize(Sprite sprite, string label, float value)
    {
        _icon.sprite = sprite;
        _tMP.text = label;
        _slider.value = value;
    }
}
