using System.Collections.Generic;
using UnityEngine;

public class CharacterAnimControllerPool : MonoBehaviour
{
    [SerializeField] protected List<CharacterAnimController> _characterAnimControllersPool = new();

    private bool _isInitialized;
    private void Awake()
    {
        if (!_isInitialized)
            Initialize();
    }

    private void Initialize()
    {
        foreach (CharacterAnimController characterViewController in _characterAnimControllersPool)
        {
            characterViewController.gameObject.SetActive(false);
        }
        _isInitialized = true;
    }
    public CharacterAnimController GetCharacterAnimController(CharacterModel characterModel, CharacterBaseController controller = null)
    {
        if (!_isInitialized)
            Initialize();

        CharacterAnimController characterViewController = GetDisableCharacterAnimController();
        characterViewController.Initialize(characterModel, controller);
        return characterViewController;
    }

    protected virtual CharacterAnimController GetDisableCharacterAnimController()
    {
        foreach (CharacterAnimController characterAnimController in _characterAnimControllersPool)
        {
            if (!characterAnimController.gameObject.activeSelf)
                return characterAnimController;
        }

        return null;
    }

    public virtual void DisableCharacterAnimController(CharacterAnimController characterAnimController)
    {
        characterAnimController.gameObject.SetActive(false);
    }
}
