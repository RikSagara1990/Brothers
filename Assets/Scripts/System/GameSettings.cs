using UnityEngine;
using Zenject;

[CreateAssetMenu(fileName = "GameSettings", menuName = "Installers/GameSettings")]
public class GameSettings : ScriptableObjectInstaller<GameSettings>
{
    public int MaxBuildingLv = 25;
    public Material BuildingPreviewMat;
    public Material BuildingStandartMat;
    public static float CharacterSpeed = 9;
    public static float SquadSpeedMultiplier = 1f;
    public static int SquadHeroCount = 3;
    public static int SquadViewWarriorTheSameTypeCount = 6;
    public const float SquadLineXDistance = 1f;
    public const float SquadLineZDistance = 1f;
    public const float TalkPause = 0.1f;
}