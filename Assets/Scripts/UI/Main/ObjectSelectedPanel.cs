using System.Collections.Generic;
using static GoldenBoy.Extensions;
using UnityEngine;
using UnityEngine.UI;
using Zenject;
using TMPro;

public class ObjectSelectedPanel : MonoBehaviour
{
    [SerializeField] List<Button> _buttons;
    [SerializeField] List<Image> _buttonIcons;
    [SerializeField] List<TextMeshProUGUI> _buttonTexts;
    private ISelectableObject _selectableObject;
    private CameraManager _cameraManager;

    [Inject]
    public void Construct(CameraManager cameraManager)
    {
        _cameraManager = cameraManager;
    }

    public bool IsOpen(ISelectableObject selectableObject = null)
    {
        if (selectableObject == null)
            return gameObject.activeSelf;

        return selectableObject == _selectableObject;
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
        _selectableObject.UnselectObject();
        _selectableObject = null;
        gameObject.SetActive(false);
        RemoveListeners();
    }

    private void Initialize()
    {
        List<SelectablePanelButtonData> buttonDatas = _selectableObject.GetSelectableButtonData();
        if (buttonDatas == null)
            return;

        for (int i = 0; i < _buttons.Count; i++)
        {
            if (i < buttonDatas.Count)
            {
                SelectablePanelButtonData buttonData = buttonDatas[i];
                _buttons[i].gameObject.SetActive(true);
                _buttons[i].SetOnClick(() =>
                {
                    buttonData.Action.Invoke();
                    StartCoroutine(InvokeWithPause(() => Hide()));
                });
                _buttonIcons[i].sprite = buttonData.Icon;
                _buttonTexts[i].text = buttonData.Text ?? null;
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
        if (_selectableObject == null)
            return;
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
