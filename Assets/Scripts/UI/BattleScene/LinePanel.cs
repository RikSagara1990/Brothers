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

    public void SetSelected(CharacterBaseController characterBaseController, bool active)
    {
        CharacterLinePanel characterLinePanel = CharacterPanels.Find(x => x.CharacterController == characterBaseController);
        if (characterLinePanel == null)
            return;

        characterLinePanel.SetHighlight(active ? 1 : 0, Color.white);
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
            if (characterLine.Contains(characterLinePanel.CharacterController))
                characterLinePanel.SetHighlight(0.5f, Color.red);
            else
                characterLinePanel.SetHighlight(0, Color.white);
        }
    }
}
