using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static GoldenBoy.Extension.Extensions;

[CreateAssetMenu(fileName = "New Warrior", menuName = "ScriptableObject/Warrior")]
public class WarriorModel : CharacterModel
{
    [SerializeField] private TypeBySquadTurn _class;
    [SerializeField] private int _rang;
    [SerializeField] private int _buildingRequirementLevel;
    [SerializeField] private int _baseAttack;
    [SerializeField] private int _baseDef;
    [SerializeField] private int _baseHp;
    [SerializeField] private int _baseWeight;
    [SerializeField] private SerializedDictionary<ResourcesEnum, int> _cost;
    [SerializeField] private SerializedDictionary<ResourcesEnum, int> _improveCost;

    public Dictionary<ResourcesEnum, int> GetCost => _cost;
    public int GetRequirementLevel => _buildingRequirementLevel;
    public int Rang => _rang;
}
