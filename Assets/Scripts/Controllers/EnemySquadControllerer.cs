using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEngine;

public class EnemySquadControllerer : SquadController
{
    [SerializeField] string Uid;
    [SerializeField] private List<CharacterValue> slotsValue = new();
    [SerializeField] private bool _autoBattle = true;
    [SerializeField] private string _battleSceneUid;

    public string BattleScene => _battleSceneUid;

    public override async UniTask Initialize()
    {
        if (_isInitialized)
            return;

        await UniTask.WaitWhile(() => !_managerTerrainGrid.IsInitialized);
        transform.position = _managerTerrainGrid.Vector3ToTerrainPos(transform.position);
        JObject data = _worldObjectRegistrationManager.GetData(this);
        if (data != null)
        {
            LoadData(data);
            return;
        }

        Dictionary<int, CharacterBaseController> slotsCharactersPair = new();
        for (int i = 0; i < slotsValue.Count; i++)
        {
            if (slotsValue[i].Model != null && slotsValue[i].Level != 0)
            {
                string characterUid = $"{slotsValue[i].Model.UID}_{i}";
                CharacterBaseController heroController = _mainAnimControllerPool.CreateCharacterController(slotsValue[i].Model, characterUid);
                heroController.SetLevel(slotsValue[i].Level);
                slotsCharactersPair.Add(i, heroController);
            }
        }

        Create(slotsCharactersPair);
        ShowView();
    }

    public override void Create(Dictionary<int, CharacterBaseController> slotsCharactersPair)
    {
        _worldObjectRegistrationManager.RegistrationObject(this);
        base.Create(slotsCharactersPair);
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
        Destroy(this);
    }

    public override string GetUID()
    {
        if (!string.IsNullOrEmpty(Uid))
            return Uid;

        string uids = "";
        foreach (KeyValuePair<int, CharacterBaseController> slotCharacter in SlotsCharacters)
        {
            uids += $"{slotCharacter.Key}:{slotCharacter.Value.CharacterModel.UID}_{slotCharacter.Value.Level},";
        }
        return uids;
    }

    public override void LoadData(JObject data)
    {
        if (data != null)
        {
            bool isDead = data["dead"].Value<bool>();
            if (isDead)
            {
                SetDestroyed();
                base.LoadData(data);
                return;
            }

            if (data["slots"] != null)
            {
                Dictionary<int, CharacterBaseController> slotsCharactersPair = new();
                for (int i = 0; i < 5; i++)
                {
                    slotsValue.Add(new CharacterValue());
                    if (data[i.ToString()] != null)
                    {
                        JObject slotData = data[i.ToString()] as JObject;
                        string modelUid = slotData["model"].Value<string>();
                        int characterLevel = slotData["lv"].Value<int>();
                        CharacterModel model = GameModelManager.GetModel<CharacterModel>(modelUid);
                        string characterUid = $"{modelUid}_{i}";
                        CharacterBaseController heroController = _mainAnimControllerPool.CreateCharacterController(model, characterUid);
                        heroController.SetLevel(characterLevel);
                        slotsCharactersPair.Add(i, heroController);

                        slotsValue[i].Model = model;
                        slotsValue[i].Level = characterLevel;
                    }
                }
                Create(slotsCharactersPair);
            }
            ShowView();
            base.LoadData(data);
        }
        else
        {
            base.LoadData(data);
            return;
        }
    }
}
