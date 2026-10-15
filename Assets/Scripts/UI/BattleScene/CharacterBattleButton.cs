using static GoldenBoy.Extensions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class CharacterBattlePanel : MonoBehaviour
{
    [SerializeField] Button _button;
    [SerializeField] RectTransform _rectTransform;
    [SerializeField] UpHideAnimation _attackValueAnim;
    [SerializeField] TextMeshProUGUI _attackValueText;
    [SerializeField] Image _highlightPositionSprite;
    [SerializeField] Image _healthImage;

    private CharacterBaseController _characterBaseController;
    private BattleUiManager _battleUiManager;

    [Inject]
    public void Construct(BattleUiManager battleUiManager)
    {
        _battleUiManager = battleUiManager;
    }

    public void Initialize(CharacterBaseController characterBaseController)
    {
        this.gameObject.SetActive(true);
        _characterBaseController = characterBaseController;
        transform.position = _characterBaseController.CharacterAnimController.transform.GetChild(0).position;
        SetActiveHightLight(false);
        SetButtonActive(false);
        UpdateHealth(0);
        _characterBaseController.ChangeHealthEvent += UpdateHealth;
        _healthImage.gameObject.SetActive(false);
        _button.SetOnClick(() => _battleUiManager.SelectTargetCharacter(characterBaseController));
    }

    public void SetActiveHightLight(bool active)
    {
        _highlightPositionSprite.enabled = active;
    }

    public void SetButtonActive(bool active)
    {
         _button.enabled = active;
    }

    private void UpdateHealth(int value)
    {
        //_healthImage.fillAmount = (float)_characterBaseController.GetHp / _characterBaseController.GetMaxHp;
        if(value != 0)
        {
            _attackValueText.text = value.ToString();
            if(value > 0)
                _attackValueText.color = Color.green;
            else
                _attackValueText.color = Color.red;
            _attackValueAnim.gameObject.SetActive(true);
        }
    }

    public Vector3 GetUpPosition()
    {
        return new Vector3(transform.position.x, transform.position.y  + _rectTransform.sizeDelta.y, transform.position.z);
    }
}
