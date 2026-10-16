using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static GoldenBoy.Extensions;

[CreateAssetMenu(fileName = "GameConstants", menuName = "ScriptableObject/GameConstants")]
public class GameConstants : ScriptableObject
{
    public const string PathToResources = "GameConstants";
    public const string AssetName = "GameConstants";

    [SerializeField] private int _maxBuildingsLevel = 25;
    [SerializeField] private float _heroCommonMultiply = 0.0175f;
    [SerializeField] private float _heroRareMultiply = 0.05f;
    [SerializeField] private float _heroEpicMultiply = 0.03f;
    [SerializeField] private float _heroTankDefHpCoefficient = 0.75f;
    [SerializeField] private float _heroRangerAtkCoefficient = 0.75f;
    [SerializeField] private float _heroSupportHpDefCoefficient = 0.5f;
    [SerializeField] private float _characterSpeed = 9f;
    [SerializeField] private float _squadCharacterSpeedMultiplier = 0.1f;
    [SerializeField] private int _squadWarriorViewCountForSlot = 5;
    [SerializeField] private float _squadLineXDistance = 5f;
    [SerializeField] private float _squadLineZDistance = 5f;
    [SerializeField] private int _maxBaseProfessionExperience = 50;
    [SerializeField] private float _maxWorkerEpicModifier = 1.6f;
    [SerializeField] private float _maxWorkerRareModifier = 1.3f;
    [SerializeField] private float _maxWorkerCommonModifier = 1f;
    [SerializeField] private float _buildingResourceUpdateTime = 1f;
    [SerializeField] private float _attackTimeInSecond = 2f;
    [SerializeField] private float _professionProductMultiply = 0.5f;
    [SerializeField] private float _buildingResourceLevelMultiply = 1.25f;
    [SerializeField] private float _worldObjectRotationX = 30f;

    public int MaxBuildingsLevel => _maxBuildingsLevel;
    public float HeroCommonMultiply => _heroCommonMultiply;
    public float HeroRareMultiply => _heroRareMultiply;
    public float HeroEpicMultiply => _heroEpicMultiply;
    public float HeroTankDefHpCoefficient => _heroTankDefHpCoefficient;
    public float HeroRangerAtkCoefficient => _heroRangerAtkCoefficient;
    public float HeroSupportHpDefCoefficient => _heroSupportHpDefCoefficient;
    public float CharacterSpeed => _characterSpeed;
    public float SquadCharacterSpeedMultiplier => _squadCharacterSpeedMultiplier;
    public int SquadWarriorViewCountForSlot => _squadWarriorViewCountForSlot;
    public float SquadLineXDistance => _squadLineXDistance;
    public float SquadLineZDistance => _squadLineZDistance;
    public int MaxBaseProfessionExperience => _maxBaseProfessionExperience;
    public float MaxWorkerEpicModifier => _maxWorkerEpicModifier;
    public float MaxWorkerRareModifier => _maxWorkerRareModifier;
    public float MaxWorkerCommonModifier => _maxWorkerCommonModifier;
    public float BuildingResourceUpdateTime => _buildingResourceUpdateTime;
    public float AttackTimeInSecond => _attackTimeInSecond;
    public float ProfessionProductMultiply => _professionProductMultiply;
    public float BuildingResourceLevelMultiply => _buildingResourceLevelMultiply;
    public float WorldObjectRotationX => _worldObjectRotationX;

    public static void ParseData(List<Dictionary<string, object>> data)
    {
#if UNITY_EDITOR
        GameConstants constants = Resources.Load<GameConstants>($"{PathToResources}/{AssetName}");
        if (!constants)
            constants = EditorMethodsWrapper.CreateObjectInstance<GameConstants>(AssetName, PathToResources);

        if (constants == null)
        {
            Debug.LogError("GameConstants: failed to load or create asset");
            return;
        }

        foreach (Dictionary<string, object> row in data)
        {
            if (!row.TryGetValue("Name", out object nameObj))
                continue;

            string name = nameObj?.ToString()?.Trim();
            if (string.IsNullOrEmpty(name) || name.StartsWith("~"))
                continue;

            if (!row.TryGetValue("Value", out object valueObj))
            {
                Debug.LogWarning($"GameConstants: row '{name}' has no Value");
                continue;
            }

            try
            {
                ApplyRow(constants, name, valueObj);
            }
            catch (Exception e)
            {
                Debug.LogError($"GameConstants parse '{name}': {e.Message}");
            }
        }

        EditorUtility.SetDirty(constants);
        AssetDatabase.SaveAssets();
#endif
    }

#if UNITY_EDITOR
    private static void ApplyRow(GameConstants constants, string name, object valueObj)
    {
        switch (name)
        {
            case "Max. Buldings' level":
                constants._maxBuildingsLevel = ToInt(valueObj);
                break;
            case "HeroCommonMultiply":
                constants._heroCommonMultiply = ToFloat(valueObj);
                break;
            case "HeroRareMultiply":
                constants._heroRareMultiply = ToFloat(valueObj);
                break;
            case "HeroEpicMultiply":
                constants._heroEpicMultiply = ToFloat(valueObj);
                break;
            case "heroTankDefHpCoefficient":
                constants._heroTankDefHpCoefficient = ToFloat(valueObj);
                break;
            case "heroRangerAtkCoefficient":
                constants._heroRangerAtkCoefficient = ToFloat(valueObj);
                break;
            case "heroSupportHPDefCoefficient":
                constants._heroSupportHpDefCoefficient = ToFloat(valueObj);
                break;
            case "CharacterSpeed":
                constants._characterSpeed = ToFloat(valueObj);
                break;
            case "SquadCharacterSpeedMultiplier":
                constants._squadCharacterSpeedMultiplier = ToFloat(valueObj);
                break;
            case "SquadWarriorViewCountForSlot":
                constants._squadWarriorViewCountForSlot = ToInt(valueObj);
                break;
            case "SquadLineXDistance":
                constants._squadLineXDistance = ToFloat(valueObj);
                break;
            case "SquadLineZDistance":
                constants._squadLineZDistance = ToFloat(valueObj);
                break;
            case "MaxBaseProfessionExpirience":
                constants._maxBaseProfessionExperience = ToInt(valueObj);
                break;
            case "MaxWorkerEpicModifier":
                constants._maxWorkerEpicModifier = ToFloat(valueObj);
                break;
            case "MaxWorkerRareModifier":
                constants._maxWorkerRareModifier = ToFloat(valueObj);
                break;
            case "MaxWorkerCommonModifier":
                constants._maxWorkerCommonModifier = ToFloat(valueObj);
                break;
            case "BuildingResourceUpdateTIme":
                constants._buildingResourceUpdateTime = ToFloat(valueObj);
                break;
            case "AttackTimeInSecond":
                constants._attackTimeInSecond = ToFloat(valueObj);
                break;
            case "ProfessionProductMultiply":
                constants._professionProductMultiply = ToFloat(valueObj);
                break;
            case "BuildingResourceLevelMultiply":
                constants._buildingResourceLevelMultiply = ToFloat(valueObj);
                break;
            case "WorldObjectRotationX":
                constants._worldObjectRotationX = ToFloat(valueObj);
                break;
            default:
                Debug.LogWarning($"GameConstants: unknown Name '{name}'");
                break;
        }
    }
#endif
}
