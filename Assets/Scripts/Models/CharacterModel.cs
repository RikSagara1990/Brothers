using System.Collections.Generic;
using UnityEngine;

public abstract class CharacterModel : ScriptableObject, IUidObject
{
    [SerializeField] protected string _uid;
    [SerializeField] protected string _uidName;
    [SerializeField] protected Sprite _icon;
    [SerializeField] protected RareType _rare;


    public string UID => _uid;
    public Sprite GetIcon => _icon;
    public string GetUidName => _uidName;
    public RareType GetRareType => _rare;
    public abstract TypeBySquadTurn GetAttackType();
    public abstract TypeBySquadTurn GetTypeBySquadTurn();
}
