using System.Collections;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using GoldenBoy.FileLogger;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Zenject;

public class CharacterDialog : MonoInitialize, IInteractPanelObject, IAnimControllerRunner, ISendDataObject
{
    [SerializeField] private CharacterAnimController _characterAnimController;
    [SerializeField] private CharacterModel _characterModel;
    [SerializeField] private List<CharacterTalk> _dialog;

    private string _gotCharacterUid;
    private UIManager _uiManager;
    private PlayerData _playerData;
    private GameSettings _gameSettings;
    private MainControllerPool _mainAnimControllerPool;

    [Inject]
    public void Construct(MainControllerPool mainAnimControllerPool, PlayerData playerData, UIManager uiManager, GameSettings gameSettings)
    {
        _mainAnimControllerPool = mainAnimControllerPool;
        _uiManager = uiManager;
        _playerData = playerData;
        _gameSettings = gameSettings;
        if (_characterModel == null)
        {
            FileLogger.LogError($"Can't Initialize CharacterAnimController on {this} because missing CharacterModel");
            gameObject.SetActive(false);
            return;
        }
    }

    public override async UniTask Initialize()
    {
        await UniTask.WaitWhile(() => !_playerData.IsLoadedData);

        if (_playerData.IsOpenCharacterModel(_characterModel) || _dialog.Count == 0)
        {
            _characterAnimController.Disable();
            gameObject.SetActive(false);
            return;
        }

        if (!_characterAnimController)
            _characterAnimController = _mainAnimControllerPool.GetCharacterAnimController(_characterModel, null);
        _characterAnimController.Initialize(_characterModel, this);
        _characterAnimController.TeleportToPosition(transform.position);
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

        if (!_playerData.IsOpenCharacterModel(_characterModel))
        {
            _gotCharacterUid = _playerData.AddCharacter(_characterModel, null, _characterAnimController.transform.position);
            SendData();
        }
        _characterAnimController.Disable();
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

    #region ISendDataObject
    public string UID => _gotCharacterUid;
    public void SendData()
    {
        JObject data = new JObject
        {
            ["level"] = 1,
            ["model"] = _characterModel.UID
        };
        _playerData.SendData(this, data);
    }

    public SendDataKey GetDataKey() => SendDataKey.characters;
    #endregion ISendDataObject
}
