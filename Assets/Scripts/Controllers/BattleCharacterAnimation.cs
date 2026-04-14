using UnityEngine;

public class BattleCharacterAnimation : CharacterAnimController
{
    public override void SetAction(ActionType actionType)
    {
        if (actionType != ActionType.None)
        {
            if (actionType == ActionType.Attack)
                _currentAnimator.SetTrigger(_characterModel.GetAttackType().ToString() + actionType.ToString());
            else
                _currentAnimator.SetTrigger(actionType.ToString());
        }
    }
}
