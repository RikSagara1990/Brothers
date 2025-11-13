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
    public Sprite addCharacterIcon;
    public static float CharacterSpeed = 9;
    public static float SquadSpeedMultiplier = 1f;
    public static int SquadHeroCount = 3;
    public static int SquadViewWarriorTheSameTypeCount = 6;
    public const float SquadLineXDistance = 1f;
    public const float SquadLineZDistance = 1f;
    public const float TalkPause = 0.1f;
    public const int BaseProfessionExpirience = 50;
    public const float WorkerEpicModifier = 1.6f;
    public const float WorkerRareModifier = 1.3f;
    public const float WorkerCommonModifier = 1f;
    public const float BuildingResourceUpdateTIme = 1f;
    public const int MaxWarriorsCount = 100000;

    public int CalculateBuildingTime(int constructionTime, int buildingLevel)
    {
        return (int)Math.Ceiling(constructionTime * Math.Pow(1.2, buildingLevel - 1));
    }

    public int CalculateBuildingCost(int basicCost, int buildingLevel)
    {
        return (int)Math.Ceiling(basicCost * Math.Pow(1.35, buildingLevel - 1));
    }

    public int GetMaxProfessionExperience(int level, RareType rare)
    {
        float workerRareModifier;
        switch (rare)
        {
            case RareType.epic:
                workerRareModifier = WorkerEpicModifier;
                break;
            case RareType.rare:
                workerRareModifier = WorkerRareModifier;
                break;
            default:
                workerRareModifier = WorkerCommonModifier;
                break;
        }

        return (int)(BaseProfessionExpirience * Mathf.Pow(level, 1.8f) * workerRareModifier);
    }

    public int GetMaxTrainTroops(int baseCount, int buildingLv)
    {
        return Mathf.FloorToInt(baseCount * (1 + 0.02f * buildingLv));
    }

    public int GetMaxWarriorCount(int baseCount, int buildingLv)
    {
        if (buildingLv < 1) return 0;

        double soldiers = baseCount * Math.Pow(1.3105, buildingLv - 1);
        return (int)Math.Round(soldiers);
    }
}