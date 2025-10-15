using UnityEngine;

public class MainAnimControllerPool : CharacterAnimControllerPool
{
    [SerializeField] private CharacterAnimController _characterAnimControllersPrefab;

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
}
