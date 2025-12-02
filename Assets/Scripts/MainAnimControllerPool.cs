using System.Collections.Generic;
using UnityEngine;

public class MainAnimControllerPool : CharacterAnimControllerPool
{
    [SerializeField] private CharacterAnimController _characterAnimControllersPrefab;
    [SerializeField] private SquadController _squadControllersPrefab;
    [SerializeField] private List<SquadController> _squadControllersPool;

    protected override CharacterAnimController GetDisableCharacterAnimController()
    {
        CharacterAnimController characterAnimController = base.GetDisableCharacterAnimController();

        if (characterAnimController)
            return characterAnimController;

        characterAnimController = Instantiate<CharacterAnimController>(_characterAnimControllersPrefab, this.transform);
        _characterAnimControllersPool.Add(characterAnimController);
        return characterAnimController;
    }

    public override void DisableCharacterAnimController(CharacterAnimController characterAnimController)
    {
        if (!_characterAnimControllersPool.Contains(characterAnimController))
        {
            _characterAnimControllersPool.Add(characterAnimController);
            characterAnimController.transform.SetParent(transform);
        }

        base.DisableCharacterAnimController(characterAnimController);
    }

    public SquadController GetDisableSquadController()
    {
        foreach (SquadController squadControllerFromPool in _squadControllersPool)
        {
            if (!squadControllerFromPool.gameObject.activeSelf)
                return squadControllerFromPool;
        }

        SquadController squadController = Instantiate<SquadController>(_squadControllersPrefab, this.transform);
        _squadControllersPool.Add(squadController);
        return squadController;
    }

    public void DisableSquadController(SquadController squadController)
    {
        if (!_squadControllersPool.Contains(squadController))
        {
            _squadControllersPool.Add(squadController);
            squadController.transform.SetParent(transform);
        }

        squadController.gameObject.SetActive(false);
    }
}
