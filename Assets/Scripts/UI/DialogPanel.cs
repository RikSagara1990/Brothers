using System.Collections;
using System.Collections.Generic;
using GoldenBoy.Extension;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class DialogPanel : MonoBehaviour
{

    [SerializeField] Image _characterIcon;
    [SerializeField] LocalizeText _textLocalize;
    [SerializeField] LocalizeText _nameLocalize;
    [SerializeField] Button _continueButton;
    [SerializeField] Image _textBackground;
    [SerializeField] RectTransform _textPanelRt;
    [SerializeField] Image _nameBackground;
    [SerializeField] RectTransform _namePanelRt;

    private Dictionary<string, CharacterModel> _uidCharacterModelPairs;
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

            CharacterModel character = GameModelManager.GetModel<CharacterModel>(characterTalk.UidCharacter);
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
            CharacterModel character = _uidCharacterModelPairs[talk.UidCharacter];
            _characterIcon.SetSpriteAndExpand(character.GetIcon);
            _nameLocalize.SetUid(character.GetUidName);
            _nameLocalize.SetPreferredSize();
            _nameBackground.SetNativeSize();
            Vector2 sizeNametPanel = _namePanelRt.sizeDelta;
            float namePW = _nameLocalize.GetPreferredWeight();
            if (namePW > sizeNametPanel.x)
            {
                sizeNametPanel.x = namePW;
                _namePanelRt.sizeDelta = sizeNametPanel;
            }
            foreach (string uidText in talk.UidTexts)
            {
                _textLocalize.SetUid(uidText);
                _textLocalize.SetPreferredSize();
                _textBackground.SetNativeSize();
                Vector2 sizeTextPanel = _textPanelRt.sizeDelta;
                float textPW = _textLocalize.GetPreferredWeight();
                if (textPW > sizeTextPanel.x)
                    sizeTextPanel.x = textPW;
                float textPH = _textLocalize.GetPreferredHeight();
                if (textPH > sizeTextPanel.y)
                    sizeTextPanel.y = textPH;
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
