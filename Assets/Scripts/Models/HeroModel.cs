using UnityEngine;

[CreateAssetMenu(fileName = "New Hero", menuName = "ScriptableObject/Hero")]
public class HeroModel : CharacterModel
{
    [SerializeField] private CharacterClass _class;
    [SerializeField] private int _baseAttack;
    [SerializeField] private int _baseDef;
    [SerializeField] private int _baseHp;
    [SerializeField] private int _squadCount;
    
    public int GetBaseSquadCount => _squadCount;
}
