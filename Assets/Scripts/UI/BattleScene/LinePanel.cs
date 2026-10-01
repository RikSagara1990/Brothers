using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class LinePanel : MonoBehaviour
{
    public List<CharacterLinePanel> CharacterPanels;
    [SerializeField] private RectTransform _rectTransform;
    [SerializeField] private HorizontalLayoutGroup _horizontalLayoutGroup;
    private Dictionary<CharacterBaseController, CharacterLinePanel> PanelsByCharacter = new();

    public void SetLine(List<CharacterBaseController> characterLine)
    {
        PanelsByCharacter.Clear();
        for (int i = 0; i < CharacterPanels.Count; i++)
        {
            if (i < characterLine.Count)
            {
                CharacterPanels[i].Initialize(characterLine[i], null);
                CharacterPanels[i].RectTransform.sizeDelta = CharacterPanels[i].Root.sizeDelta;
                PanelsByCharacter.Add(characterLine[i], CharacterPanels[i]);
            }
            else
            {
                CharacterPanels[i].gameObject.SetActive(false);
            }
        }
        UpdateWidth().Forget();
    }

    private async UniTask UpdateWidth()
    {
        float width = (PanelsByCharacter.Values.Count * CharacterPanels[0].RectTransform.sizeDelta.x) + _horizontalLayoutGroup.padding.left + _horizontalLayoutGroup.padding.right;
        Vector2 currentSize = _rectTransform.sizeDelta;
        _rectTransform.DOSizeDelta(new Vector2(width, currentSize.y), 0.5f);
        await UniTask.WaitForSeconds(0.5f);
    }

    public async UniTask SetPanelInTheEnd(CharacterBaseController characterBaseController)
    {
        CharacterLinePanel characterLinePanel = CharacterPanels.Find(x => x.CharacterController == characterBaseController);
        if (characterLinePanel == null)
            return;

        await characterLinePanel.Hide();
        RectTransform panelRectTransform = characterLinePanel.RectTransform;
        panelRectTransform.DOSizeDelta(new Vector2(0, panelRectTransform.sizeDelta.y), 0.5f);
        await UniTask.WaitForSeconds(0.5f);
    }

    public async UniTask UpdatePositions(List<CharacterBaseController> characterLine)
    {
        for (int i = characterLine.Count - 1; i > -1; i--)
        {
            if (!PanelsByCharacter.ContainsKey(characterLine[i]))
                return;

            CharacterLinePanel characterLinePanel = PanelsByCharacter[characterLine[i]];
            if (i != characterLinePanel.transform.GetSiblingIndex())
            {
                await characterLinePanel.Hide();
                RectTransform panelRectTransform = characterLinePanel.RectTransform;
                panelRectTransform.DOSizeDelta(new Vector2(0, panelRectTransform.sizeDelta.y), 0.5f);
                await UniTask.WaitForSeconds(0.5f);
                characterLinePanel.transform.SetSiblingIndex(i);
                panelRectTransform.DOSizeDelta(new Vector2(characterLinePanel.Root.sizeDelta.x, panelRectTransform.sizeDelta.y), 0.5f);
                await UniTask.WaitForSeconds(0.5f);
                await characterLinePanel.Show();
            }
        }
    }

    public void SetTarget(CharacterBaseController characterBaseController = null)
    {
        foreach (CharacterLinePanel characterLinePanel in CharacterPanels)
        {
            if (characterBaseController == characterLinePanel.CharacterController)
                characterLinePanel.SetActiveTargetMark(true);
            else
                characterLinePanel.SetActiveTargetMark(false);
        }
    }

    public async UniTask Remove(CharacterBaseController characterBaseController)
    {
        if (!PanelsByCharacter.ContainsKey(characterBaseController))
            return;

        CharacterLinePanel characterLinePanel = PanelsByCharacter[characterBaseController];
        await characterLinePanel.Hide();
        RectTransform panelRectTransform = characterLinePanel.RectTransform;
        panelRectTransform.DOSizeDelta(new Vector2(0, panelRectTransform.sizeDelta.y), 0.5f);

        characterLinePanel.OnDestroy();
        PanelsByCharacter.Remove(characterBaseController);

        await UpdateWidth();
        characterLinePanel.gameObject.SetActive(false);
        characterLinePanel.transform.SetAsLastSibling();
    }

    public void UnsubscribePanels()
    {
        foreach (CharacterLinePanel characterLinePanel in PanelsByCharacter.Values)
        {
            characterLinePanel.OnDestroy();
        }
    }
}
