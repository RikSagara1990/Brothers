using GoldenBoy.FileLogger;
using UnityEngine;

public class BattleCharacterAnimation : CharacterAnimController
{
    [SerializeField] protected Material _originalMaterial, _fadeMaterial;
    private SkinnedMeshRenderer _skinnedMeshRenderer;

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

    protected override void SetView()
    {
        if (_currentViewName == _characterModel.UID)
            return;
        foreach (Transform child in transform)
        {
            if (child.name == "Armature" || child.name == "PanelPosition")
                continue;

            if (child.name == _characterModel.UID)
            {
                child.gameObject.SetActive(true);
                _currentViewName = _characterModel.UID;
                _skinnedMeshRenderer = child.GetComponent<SkinnedMeshRenderer>();
            }
            else
            {
                child.gameObject.SetActive(false);
            }
        }
        if (_currentViewName != _characterModel.UID)
        {
            Transform randomView = transform.GetChild(Random.Range(1, transform.childCount - 2));
            randomView.gameObject.SetActive(true);
            _currentViewName = randomView.name;
            _skinnedMeshRenderer = randomView.GetComponent<SkinnedMeshRenderer>();
            FileLogger.Log($"Missing characteerView for {_characterModel.UID} in CharacterAnimController {this}", gameObject);
        }
    }

    public void SetFade(bool active)
    {
        if (_skinnedMeshRenderer == null)
            return;
        
        _skinnedMeshRenderer.material = active ? _fadeMaterial : _originalMaterial;
    }
}
