using System.Collections.Generic;
using GoldenBoy.Extension;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class ActionPanel : MonoBehaviour
{
    [SerializeField] RectTransform _rectTransform;
    [SerializeField] Sprite _walkSpite, _attackSpite, _resourceSprite;
    [SerializeField] Image _image;
    [SerializeField] LocalizeText _label;
    [SerializeField] List<Button> _buttons;
    [SerializeField] List<LocalizeText> _buttonLabels;
    [SerializeField] HorizontalLayoutGroup _contentSizeFitter;
    [SerializeField] HorizontalLayoutGroup _horizontalLayoutGroup;
    [SerializeField] Button _hideButton;
    [SerializeField] GameObject _clickEffect;
    [SerializeField] float _clickEffectYOffset = 1f;
    private UIManager _uiManager;

    [Inject]
    public void Construct(SettlementController settlementController, TaskManager taskManager, UIManager uiManager, PlayerData playerData)
    {
        _uiManager = uiManager;
    }
    public void Show(ManagerTerrainGrid.RuntimeNodeData runtimeNode)
    {
        if (!runtimeNode.IsWalkable)
            return;

        Vector3 effectPos = runtimeNode.TerrainNode.WorldPosition;
        effectPos.y += _clickEffectYOffset;
        _clickEffect.transform.position = effectPos;
        _clickEffect.SetActive(true);
        _uiManager.SetOpenedPanel(transform);
        gameObject.SetActive(true);
        _image.sprite = _walkSpite;
        _label.SetUid("ActionPanelMarch");
        for (int i = 1; i < _buttons.Count; i++)
            _buttons[i].gameObject.SetActive(false);
        _buttonLabels[0].SetUid("ActionPanelMarch");
        _buttonLabels[0].SetPreferredSize();
        _buttons[0].SetOnClick(() =>
        {
            Close();
            _uiManager.CharacterPanel.ChooseSquad();
        });
        UpdatePanelSize();
        _hideButton.SetOnClick(() =>
        {
            Close();
        });
    }

    private void UpdatePanelSize()
    {
        _contentSizeFitter.CalculateLayoutInputHorizontal();
        Vector2 size = _rectTransform.sizeDelta;
        size.x = _horizontalLayoutGroup.preferredWidth;
        _rectTransform.sizeDelta = size;
    }

    private void Close()
    {
        _clickEffect.SetActive(false);
        gameObject.SetActive(false);
        _uiManager.ClosePanel(transform);
    }
}
