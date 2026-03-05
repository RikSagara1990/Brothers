using System.Collections;
using System.Collections.Generic;
using GoldenBoy.FileLogger;
using UnityEngine;
using Zenject;

public class CharacterDialog : MonoBehaviour, IInteractPanelObject, IAnimControllerRunner
{
    [SerializeField] private CharacterAnimController _characterAnimController;
    [SerializeField] private CharacterModel _characterModel;
    [SerializeField] private List<CharacterTalk> _dialog;

    private UIManager _uiManager;
    private PlayerData _playerData;
    private GameSettings _gameSettings;
    private MainAnimControllerPool _mainAnimControllerPool;
    private WorldObjectRegistrationManager _worldObjectRegistrationManager;

    [Inject]
    public void Construct(MainAnimControllerPool mainAnimControllerPool, PlayerData playerData, UIManager uiManager, GameSettings gameSettings, WorldObjectRegistrationManager worldObjectRegistrationManager)
    {
        _mainAnimControllerPool = mainAnimControllerPool;
        _uiManager = uiManager;
        _playerData = playerData;
        _gameSettings = gameSettings;
        _worldObjectRegistrationManager = worldObjectRegistrationManager;
        if (_characterModel == null || !_characterAnimController)
        {
            FileLogger.LogError($"Can't Initialize CharacterAnimController on {this} because missing CharacterModel or CharacterAnimController");
            if (_characterAnimController)
                _characterAnimController.Disable();
            gameObject.SetActive(false);
            return;
        }

        worldObjectRegistrationManager.StartCoroutine(InitializationWithWait());
    }

    private IEnumerator InitializationWithWait()
    {
        yield return new WaitWhile(() => !_playerData.IsInitialized());

        if (_playerData.IsHaveCharacterModel(_characterModel) || _dialog.Count == 0)
        {
            _characterAnimController.Disable();
            yield return null;
            gameObject.SetActive(false);
            yield break;
        }

        Initialize();
    }

    public void Initialize()
    {
        _characterAnimController.Initialize(_characterModel, this);
        _characterAnimController.TeleportToPosition(transform.position);
        _worldObjectRegistrationManager.RegisterWordObject(_characterModel, this);
        _uiManager.ObjectPanelPool.AddPanelObject(this);
    }

    #region IAnimControllerRunner
    public void ClearAnimController(CharacterAnimController characterAnimController)
    {
        if (_characterAnimController != characterAnimController)
            return;

        _characterAnimController = null;
    }
    #endregion IAnimControllerRunner

    #region IInteractPanelObject
    public void Interact()
    {
        StartCoroutine(Interaction());
    }

    public IEnumerator Interaction()
    {
        yield return null;

        _uiManager.ObjectPanelPool.RemovePanelObject(this);

        if (_dialog != null)
            yield return StartCoroutine(_uiManager.DialogPanel.ShowDialog(_dialog));

        if (_characterModel.GetTypeBySquadTurn() == TypeBySquadTurn.Worker && _characterModel is CharacterModel workerModel)
        {
            PlayerCharacterController character = _mainAnimControllerPool.CreateCharacterController(workerModel, _characterAnimController);
            CharacterAnimController characterAnimController = character.EnableView();
            if (characterAnimController != _characterAnimController)
                characterAnimController.TeleportToPosition(transform.position);

            _playerData.AddCharacter(character);
        }
    }

    public bool IsNeedShowPanel()
    {
        return _dialog != null;
    }

    public Vector3 GetPanelPosition()
    {
        return _characterAnimController.GetPanelPosition();
    }

    public Vector3 GetPosition()
    {
        return _characterAnimController.transform.position;
    }

    public Sprite GetPanelIcon()
    {
        return _gameSettings.addCharacterIcon;
    }

    public bool IsActive => gameObject.activeSelf;
    #endregion IInteractPanelObject
}
