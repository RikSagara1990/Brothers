using System.Collections.Generic;
using UnityEngine;

public class BattleSceneDependencies : SceneDependencies
{
    [SerializeField] private List<CharacterAnimController> _characterAnimControllersSquad1;
    [SerializeField] private List<CharacterAnimController> _characterAnimControllersSquad2;

    public void SetBattle(ManualAttackTask manualAttackTask)
    {
        SquadController squad1 = Random.Range(0, 1) == 0 ? manualAttackTask.playerSquad : manualAttackTask.enemySquad;
    }

    private void SetChharacterAnimControllers(SquadController squad, List<CharacterAnimController> animControllers)
    {
        for (int i = 0; i < animControllers.Count; i++)
        {
            if (squad.SlotsCharacters.ContainsKey(i))
            {
                animControllers[i].Initialize(squad.SlotsCharacters[i].CharacterModel, squad.SlotsCharacters[i]);
            }
            else
            {
                animControllers[i].Disable();
            }
        }
    }
}
