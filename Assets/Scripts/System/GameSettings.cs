using System;
using UnityEngine;
using Zenject;

[CreateAssetMenu(fileName = "GameSettings", menuName = "Installers/GameSettings")]
public class GameSettings : ScriptableObjectInstaller<GameSettings>
{
    public int MaxBuildingLv = 25;
    public Material BuildingPreviewMat;
    public Material BuildingStandartMat;
    public Sprite buildingIcon;
    public static float CharacterSpeed = 9;
    public static float SquadSpeedMultiplier = 1f;
    public static int SquadHeroCount = 3;
    public static int SquadViewWarriorTheSameTypeCount = 6;
    public const float SquadLineXDistance = 1f;
    public const float SquadLineZDistance = 1f;
    public const float TalkPause = 0.1f;

    public int CalculateBuildingTime(int constructionTime, int buildingLevel)
    {
        return (int)Math.Ceiling(constructionTime * Math.Pow(1.2, buildingLevel - 1));
    }

    public int CalculateBuildingCost(int basicCost, int buildingLevel)
    {
        return (int)Math.Ceiling(basicCost * Math.Pow(1.35, buildingLevel - 1));
    }
}