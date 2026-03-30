using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class EnemySquadControllerer : SquadController
{
    [SerializeField] private List<CharacterValue> slotsValue = new();
    private GameSettings _gameSettings;
    private ManagerTerrainGrid _managerTerrainGrid;
    private PlayerData _playerData;

    [Inject]
    public void Construct(GameSettings gameSettings, ManagerTerrainGrid managerTerrainGrid, PlayerData playerData, UIManager uiManager)
    {
        _gameSettings = gameSettings;
        _managerTerrainGrid = managerTerrainGrid;
        _playerData = playerData;
    }

    public void OnEnable()
    {
        StartCoroutine(Initialize());
    }

    private IEnumerator Initialize()
    {
        yield return new WaitWhile(() => !_managerTerrainGrid.IsInitialized);
        transform.position = _managerTerrainGrid.Vector3ToTerrainPos(transform.position);

        if (slotsValue.Count == 0)
        {
            HideView();
            gameObject.SetActive(false);
            yield return null;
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
}
