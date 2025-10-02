using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum ResourcesEnum
{
    wood = 0, food = 1, copper = 2, iron = 3, gold = 4
}

public enum RareType
{
    common, rare, epic
}

public enum Profession
{
    None, Lumberjack, Farmer, Miner, Instructor, Doctor, Builder
}

public enum GameState
{
    Game, CutScene
}

public enum ActionType
{
    None = 0, Move = 1, Pick = 2, Mining = 3, Fight = 4, Building = 5, SquadMovement = 6
}

public enum BuildingType
{
    Resource, Military, Civil
}

public class ImageWithText
{
    public Image Image;
    public TextMeshProUGUI Text;

    public void SetActive(bool active)
    {
        Transform parent = Image.transform.parent;
        if (Image.transform.IsChildOf(parent) && Text.transform.IsChildOf(parent))
            parent.gameObject.SetActive(active);
        else
        {
            Image.gameObject.SetActive(active);
            Text.gameObject.SetActive(active);
        }
    }
}




