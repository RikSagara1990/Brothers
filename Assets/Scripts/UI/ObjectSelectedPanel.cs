using System.Collections.Generic;
using GoldenBoy.Extension;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class ObjectSelectedPanel : MonoBehaviour
{
    [SerializeField] HorizontalLayoutGroup _horizonLayoutGroup;
    [SerializeField] List<Button> _buttons;
    [SerializeField] List<Image> _buttonIcons;
    private ISelectableObject _selectableObject;

    private CameraManager _cameraManager;

    [Inject]
    public void Construct(CameraManager cameraManager)
    {
        _cameraManager = cameraManager;
    }

    public void Show(ISelectableObject selectableObject)
    {
        if (_selectableObject == selectableObject)
            return;

        _selectableObject = selectableObject;
        _selectableObject.ToSelectObject();
        Initialize();
        SetPanelPosition();

        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
            AddListeners();
        }
    }

    public void Hide()
    {
        _selectableObject = null;
        _selectableObject.UnselectObject();
        gameObject.SetActive(false);
        RemoveListeners();
    }

    private void Initialize()
    {
        List<SelectablePanelButtonData> buttonDatas = _selectableObject.GetSelectableButtonData();
        for (int i = 0; i < _buttons.Count; i++)
        {
            if (i < buttonDatas.Count)
            {
                _buttons[i].gameObject.SetActive(true);
                _buttons[i].SetOnClick(() => buttonDatas[i].Action.Invoke());
                _buttonIcons[i].sprite = buttonDatas[i].Icon;
            }
            else
            {
                _buttons[i].gameObject.SetActive(false);
            }
        }
    }

    private void FixedUpdate()
    {
        if (_selectableObject != null && _selectableObject.IsNeedToUpdateSelectedPanelPosition())
            SetPanelPosition();
    }

    private void SetPanelPosition()
    {
        Vector3 screenPosition = Camera.main.WorldToScreenPoint(_selectableObject.GetSelectablePanelPosition());
        transform.position = screenPosition;
    }

    private void AddListeners()
    {
        _cameraManager.MovedCamera += SetPanelPosition;
    }

    private void RemoveListeners()
    {
        _cameraManager.MovedCamera -= SetPanelPosition;
    }
}
