using UnityEngine;

public class WarriorController : ICharacter
{
    public TypeBySquadTurn TypeBySquadTurn => _warriorModel.TypeBySquadTurn;

    public string UID => _warriorModel.UID;
    public int Count => _count;
    public ICharacterModel CharacterModel => _warriorModel;

    private WarriorModel _warriorModel;
    private int _count;




    #region ICharacter

    public CharacterAnimController GetCharacterViewController()
    {
        throw new System.NotImplementedException();
    }

    public void SetSettlement(SettlementController settlementController)
    {
        throw new System.NotImplementedException();
    }
    #endregion ICharacter

}
