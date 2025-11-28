using GoldenBoy.Extension;
using UnityEngine;
using UnityEngine.UI;

public class CharacterButton : MonoBehaviour
{
    [SerializeField] private Image _icon;
    [SerializeField] private GameObject _frame;
    [SerializeField] private LocalizeText _name;
    [SerializeField] private LocalizeText _description;
    [SerializeField] private Button _button;

    public void Initialize(ICharacterModel characterModel, string descriptionUid, UnityEngine.Events.UnityAction clickAction, bool isAvailable = true)
    {
        _icon.sprite = characterModel.GetIcon;
        _icon.color = isAvailable ? Color.white : Color.gray;
        _name.SetUid(characterModel.GetUidName);

        _description.SetUid(descriptionUid);
        SetActiveFrame(false);
        _button.SetOnClick(() =>
        {
            SetActiveFrame(true);
            clickAction();
        });
    }

    public void SetDescription(string descriptionUid)
    {
        _description.SetUid(descriptionUid);
    }

    public void SetActiveFrame(bool active)
    {
        _frame.gameObject.SetActive(active);
    }

    public void OnClickInvoke()
    {
        _button.onClick.Invoke();
    }
}
