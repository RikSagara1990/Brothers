using UnityEngine;

public class BattleCharacterAnimation : CharacterAnimController
{
    [SerializeField] GameObject _highlight;
    public override void SetAction(ActionType actionType)
    {
        if (actionType != ActionType.None)
        {
            if (_showingAction == ActionType.Attack)
                _currentAnimator.SetTrigger(_characterModel.GetAttackType().ToString() + _showingAction.ToString());
            else
                _currentAnimator.SetTrigger(_showingAction.ToString());
        }
    }

    public void SetHighlight(bool active)
    {
        _highlight.SetActive(active);
    }
}
