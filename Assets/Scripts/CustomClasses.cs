using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GoldenBoy.Extension.Extensions;

public enum ResourcesEnum
{
    wood = 0, food = 1, copper = 2, iron = 3, gold = 4, seconds = 5
}

public enum RareType
{
    common, rare, epic
}

public enum HeroClass
{
    Tank, Ranged, Support
}

public enum Profession
{
    None, Lumberjack, Farmer, Miner, Instructor, Doctor, Builder
}

public enum GameState
{
    Game, CutScene, UI
}

public enum ActionType
{
    None = 0, Move = 1, Pick = 2, Mining = 3, Fight = 4, Building = 5, SquadMovement = 6
}

public enum BuildingType
{
    Resource, Military, Civil
}

public enum TypeBySquadTurn
{
    Hero = 0, Assault = 1, Tank = 3, Ranged = 4, Worker = 5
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

public class CostWithImageButton : ISetActiveObject
{
    public Button Button;
    public Image Icon;
    public LocalizeText Name;
    public LocalizeText Description;
    public List<ImageWithText> Resources;
    public LocalizeText Time;

    public void Initialize(BuildingController buildingController, UIManager uiManager, UnityEngine.Events.UnityAction clickAction)
    {
        Icon.sprite = buildingController.GetMainSprite;
        bool isHaveBuilding = buildingController.GetCurrentLevel > 0;
        if (isHaveBuilding)
            Name.SetUid(buildingController.GetName);
        else
            Name.SetUid($"#{buildingController.GetName} #ShortLevel {buildingController.GetCurrentLevel + 1}");
        Description.SetUid(buildingController.GetDescription);
        SerializedDictionary<ResourcesEnum, int> cost = buildingController.Cost;
        for (int i = 0; i < Resources.Count; i++)
        {
            bool active = i < cost.Count;
            Resources[i].SetActive(active);
            if (active)
            {
                Resources[i].Image.sprite = uiManager.GetResourceSprite(cost[i].Key);
                Resources[i].Text.text = cost[i].Value.ToCompactString();
            }
        }
        Time.SetUid($"#Time {buildingController.BuildingTimeByMinutes.ToCompactString()}");

        Button.SetOnClick(clickAction);
    }

    public void SetActive(bool Active)
    {
        Button.gameObject.SetActive(Active);
    }
}

[Serializable]
public class CharacterTalk
{
    public string UidCharacter;
    public List<string> UidTexts;
}




