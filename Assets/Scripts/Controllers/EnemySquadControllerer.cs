using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Zenject;

public class EnemySquadControllerer : SquadController, IInitializeObject
{
    [SerializeField] private List<CharacterValue> slotsValue = new();
    [SerializeField] private bool _autoBattle = true;
    private DataManager _dataManager;
    private bool _initialized;

    [Inject]
    public void Construct(DataManager dataManager)
    {
        _dataManager = dataManager;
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
        if (_task == null || _task.GetTaskType != TaskType.SquadReturnTask)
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
        foreach (CharacterBaseController characterBaseController in SlotsCharacters.Values)
            RemoveCharacter(characterBaseController);

        HideView();
        OnDestroy();
    }

    public override string GetUID()
    {
        string uids = "";
        foreach (KeyValuePair<int, CharacterBaseController> slotCharacter in SlotsCharacters)
        {
            uids += $"{slotCharacter.Key}:{slotCharacter.Value.UID},";
        }
        uids += $"Position:{GetGridPosition()}";
        return uids;
    }

    public override void LoadData(JObject data)
    {
        
    } 
}
