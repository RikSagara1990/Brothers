using System.Collections;
using System.Collections.Generic;
using GoldenBoy.Extension;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class DialogPanel : MonoBehaviour
{

    [SerializeField] Image _characterIcon;
    [SerializeField] LocalizeText _textLocalize;
    [SerializeField] LocalizeText _nameLocalize;
    [SerializeField] Button _continueButton;
    [SerializeField] RectTransform _textPanelRt;
    [SerializeField] RectTransform _namePanelRt;

    private Dictionary<string, ICharacterModel> _uidCharacterModelPairs;
    private bool _isContinue = false;
    private UIManager _uiManager;

    [Inject]
    public void Construct(UIManager uiManager)
    {
        _uiManager = uiManager;
    }
    private void GetCharactersForTalk(List<CharacterTalk> dialog)
    {
        _uidCharacterModelPairs = new();
        foreach (CharacterTalk characterTalk in dialog)
        {
            if (_uidCharacterModelPairs.ContainsKey(characterTalk.UidCharacter))
                continue;

            ICharacterModel character = GameModelManager.GetModel<ICharacterModel>(characterTalk.UidCharacter);
            if (character != null)
                _uidCharacterModelPairs.Add(characterTalk.UidCharacter, character);
        }
    }

    public IEnumerator ShowDialog(List<CharacterTalk> dialog)
    {
        _uiManager.SetOpenedPanel(transform);
        gameObject.SetActive(true);
        GetCharactersForTalk(dialog);
        _continueButton.SetOnClick(() => _isContinue = true);
        for (int i = 0; i < dialog.Count; i++)
        {
            CharacterTalk talk = dialog[i];
            if (!_uidCharacterModelPairs.ContainsKey(talk.UidCharacter))
                continue;
            ICharacterModel character = _uidCharacterModelPairs[talk.UidCharacter];
            _characterIcon.SetSpriteAndExpand(character.GetIcon);
            _nameLocalize.SetUid(character.GetUidName);
            _nameLocalize.SetPreferredSize();
            Vector2 sizeNametPanel = _namePanelRt.sizeDelta;
            sizeNametPanel.x = _nameLocalize.GetPreferredWeight();
            _namePanelRt.sizeDelta = sizeNametPanel;
            foreach (string uidText in talk.UidTexts)
            {
                _textLocalize.SetUid(uidText);
                _textLocalize.SetPreferredSize();
                Vector2 sizeTextPanel = _textPanelRt.sizeDelta;
                sizeTextPanel.x = _textLocalize.GetPreferredWeight();
                sizeTextPanel.y = _textLocalize.GetPreferredHeight();
                _textPanelRt.sizeDelta = sizeTextPanel;
                _isContinue = false;

                yield return new WaitForSeconds(GameSettings.TalkPause);
                yield return new WaitUntil(() => _isContinue);
            }
        }
        Close();
    }

    public void Close()
    {
        gameObject.SetActive(false);
        _uiManager.ClosePanel(transform);
    }
}
