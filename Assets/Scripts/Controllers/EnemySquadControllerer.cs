using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Zenject;

public class EnemySquadControllerer : SquadController, IInitializeObject
{
    [SerializeField] private List<CharacterValue> slotsValue = new();
    [SerializeField] private bool _autoBattle = true;
    private GameSettings _gameSettings;
    private ManagerTerrainGrid _managerTerrainGrid;
    private PlayerData _playerData;
    private bool _initialized;

    [Inject]
    public void Construct(GameSettings gameSettings, ManagerTerrainGrid managerTerrainGrid, PlayerData playerData)
    {
        _gameSettings = gameSettings;
        _managerTerrainGrid = managerTerrainGrid;
        _playerData = playerData;
    }

    public async UniTask Initialize()
    {
        if (_initialized)
            return;

        await UniTask.WaitWhile(() => !_managerTerrainGrid.IsInitialized);
        transform.position = _managerTerrainGrid.Vector3ToTerrainPos(transform.position);

        if (slotsValue.Count == 0)
        {
            HideView();
            gameObject.SetActive(false);
            _initialized = true;
            return;
        }

        Dictionary<int, CharacterBaseController> slotsCharactersPair = new();
        for (int i = 0; i < slotsValue.Count; i++)
        {
            if (slotsValue[i].Model != null && slotsValue[i].Level != 0)
            {
                CharacterBaseController heroController = _mainAnimControllerPool.CreateCharacterController(slotsValue[i].Model);
                slotsCharactersPair.Add(i, heroController);
            }
        }

        Create(slotsCharactersPair);
        ShowView();
        _initialized = true;
    }

    public override List<SelectablePanelButtonData> GetSelectableButtonData()
    {
        List<SelectablePanelButtonData> buttonDatas = new();
        if (_task == null || _task.GetNameUid() != "SquadReturn")
        {
            buttonDatas.Add(new SelectablePanelButtonData
            {
                Icon = _uiManager.GetActionSprite(ActionType.Attack),
                Action = () => _uiManager.ActionPanel.Show(this)
                //Action = () =>_uiManager.SquadChoosePanel.Show(this)
            });
        }
        return buttonDatas;
    }

    protected override void UpdateStats()
    {
        base.UpdateStats();

        if (_currentHealth <= 0)
            SetDestroyed();
    }

    public void SetDestroyed()
    {
        _playerData.enemyDestroyedDataPairs.Add(GetUID());
        foreach (CharacterBaseController characterBaseController in SlotsCharacters.Values)
            RemoveCharacter(characterBaseController);
            
        HideView();
    }
}
