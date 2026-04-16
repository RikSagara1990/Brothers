using System.Collections.Generic;
using UnityEngine;

public class LinePanel : MonoBehaviour
{
    public List<CharacterLinePanel> CharacterPanels;

    public void SetLine(List<CharacterBaseController> characterLine)
    {
        for (int i = 0; i < CharacterPanels.Count; i++)
        {
            if (i < characterLine.Count)
            {
                CharacterPanels[i].Initialize(characterLine[i], null);
            }
            else
            {
                CharacterPanels[i].gameObject.SetActive(false);
            }
        }
    }

    public void UpdatePositions(List<CharacterBaseController> characterLine)
    {
        for (int i = 0; i < CharacterPanels.Count; i++)
        {
            int index = characterLine.IndexOf(CharacterPanels[i].CharacterController);
            if (index != CharacterPanels[i].transform.GetSiblingIndex())
                CharacterPanels[i].transform.SetSiblingIndex(index);
        }
    }

    public void SetSelected(CharacterBaseController characterBaseController, bool active)
    {
        CharacterLinePanel characterLinePanel = CharacterPanels.Find(x => x.CharacterController == characterBaseController);
        if (characterLinePanel == null)
            return;

        characterLinePanel.SetHighlight(active ? 1 : 0.2f);
    }

    public void Remove(CharacterBaseController characterBaseController)
    {
        CharacterLinePanel characterLinePanel = CharacterPanels.Find(x => x.CharacterController == characterBaseController);
        if (characterLinePanel == null)
            return;

        characterLinePanel.gameObject.SetActive(false);
        characterLinePanel.transform.SetAsLastSibling();
    }

    public void SetHighlight(List<CharacterBaseController> characterLine)
    {
        foreach (CharacterLinePanel characterLinePanel in CharacterPanels)
        {
            if (characterLinePanel.gameObject.activeSelf == false || characterLinePanel.CharacterController == null)
                continue;

            Color color = characterLinePanel.CharacterController.IsPlayerCharacter ? Color.green : Color.red;
            float intensive = characterLine.Contains(characterLinePanel.CharacterController) ? 0.5f : 0.2f;
            characterLinePanel.SetHighlight(intensive, color);
        }
    }
}
