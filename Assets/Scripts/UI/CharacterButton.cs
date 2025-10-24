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

    public void Initialize(WorkerController workerController, UIManager uiManager, UnityEngine.Events.UnityAction clickAction)
    {
        _icon.sprite = workerController.CharacterModel.GetIcon;
        _name.SetUid(workerController.CharacterModel.GetUidName);
        _description.SetUid(workerController.GetCurrentTaskUid());
        SetActiveFrame(false);
        _button.SetOnClick(() =>
        {
            SetActiveFrame(true);
            clickAction();
        });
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
