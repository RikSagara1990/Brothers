using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using static GoldenBoy.Extensions;
using GoldenBoy.FileLogger;
using UnityEngine;
using Zenject;
using Newtonsoft.Json.Linq;

public class PlayerSquadController : SquadController, IInteractPanelObject, ISendDataObject
{
    public event Action<Sprite> ChangeStateEvent;
    public override bool IsPlayerSquad => true;
    public bool IsOnBridgehead => _isOnBridgehead;
    private SquadPanel _squadPanel;
    private TaskManager _taskManager;
    private bool _isOnBridgehead = true;
    private ServiceRegistry _serviceRegistry;
    private PlayerData _playerData;
    private JObject _data;

    [Inject]
    public void Construct(
        TaskManager taskManager,
        ServiceRegistry serviceRegistry,
        PlayerData playerData)
    {
        _taskManager = taskManager;
        _serviceRegistry = serviceRegistry;
        _playerData = playerData;
    }

    #region CharacterTaskRunner
    public override void RemoveTask(ITask task)
    {
        base.RemoveTask(task);
        if (IsOnBridgehead)
            ChangeStateEvent?.Invoke(_uiManager.HomeIcon);
        else
            ChangeStateEvent?.Invoke(_uiManager.OutsideIcon);
    }

    public override Vector3 GetPosition()
    {
        if (_active)
            return transform.position;

        if (IsHaveTask())
            return transform.position;

        else if (_serviceRegistry.Has<SettlementController>())
            return _serviceRegistry.Get<SettlementController>().characterBridgehead.transform.position;

        return Vector3.zero;
    }
    #endregion CharacterTaskRunner

    #region ISelectableObject

    public override List<SelectablePanelButtonData> GetSelectableButtonData()
    {
        if (_task != null && _task.GetTaskType == TaskType.ManualAttackTask)
            return null;

        List<SelectablePanelButtonData> buttonDatas = new();
        if (_task == null || _task.GetTaskType != TaskType.SquadReturnTask)
        {
            buttonDatas.Add(new SelectablePanelButtonData
            {
                Icon = _uiManager.OutsideIcon,
                Action = ToReturn
            });
        }
        return buttonDatas;
    }

    #endregion ISelectableObject

    public override void SetTask(ITask task)
    {
        base.SetTask(task);
        ChangeStateEvent?.Invoke(task.GetIcon());
    }

    public override void Create(Dictionary<int, CharacterBaseController> slotsCharactersPair)
    {
        base.Create(slotsCharactersPair);
        FileLogger.Log($"Create player squad : {GetUID()}", gameObject);
        SetSquadPanel();
    }

    public override void UpdateSquad()
    {
        base.UpdateSquad();
        if (_squadPanel == null)
            SetSquadPanel();
        else
            _squadPanel.UpdateHeroIcons();
    }

    private void SetSquadPanel()
    {
        if (_squadPanel != null)
            return;

        foreach (SquadPanel squadPanel in _uiManager.SquadPanels)
        {
            if (squadPanel.gameObject.activeSelf == false)
            {
                _squadPanel = squadPanel;
                _squadPanel.Initialize(this);
                ChangeStateEvent?.Invoke(GetPanelIcon());
                return;
            }
        }
    }

    protected override void UpdateStats()
    {
        base.UpdateStats();

        if (_currentHealth <= 0)
        {
            HideView();
            SetOnBridgehead();
        }
    }

    public override void SetPositionWithRotation(Vector3 vector3)
    {
        if (IsOnBridgehead)
        {
            if (_serviceRegistry.Has<SettlementController>())
            {
                CharacterBridgehead bridgehead = _serviceRegistry.Get<SettlementController>().characterBridgehead;
                foreach (CharacterBaseController character in SlotsCharacters.Values)
                {
                    if (character.GetHp > 0)
                        bridgehead.RemoveCharacter(character);
                }
            }
            _isOnBridgehead = false;
        }
        base.SetPositionWithRotation(vector3);
    }

    public void SetOnBridgehead()
    {
        _isOnBridgehead = true;

        if (_serviceRegistry.Has<SettlementController>())
        {
            CharacterBridgehead bridgehead = _serviceRegistry.Get<SettlementController>().characterBridgehead;
            foreach (CharacterBaseController character in SlotsCharacters.Values)
            {
                if (character.GetHp > 0)
                    bridgehead.SetCharacter(character);
            }
        }
        ChangeStateEvent?.Invoke(GetPanelIcon());
    }

    public override void HideView()
    {
        base.HideView();

        if (_serviceRegistry.Has<SettlementController>())
        {
            CharacterBridgehead bridgehead = _serviceRegistry.Get<SettlementController>().characterBridgehead;
            foreach (CharacterBaseController character in SlotsCharacters.Values)
            {
                if (character.GetHp < 1)
                    continue;
                bridgehead.SetCharacter(character);
            }
        }
    }

    public override void ShowView(Transform positionTr = null)
    {
        if (_serviceRegistry.Has<SettlementController>())
        {
            SettlementController settlementController = _serviceRegistry.Get<SettlementController>();
            CharacterBridgehead bridgehead = settlementController.characterBridgehead;
            foreach (KeyValuePair<int, CharacterBaseController> slotCharacter in SlotsCharacters)
            {
                settlementController.RemoveCharacterAsSettlement(slotCharacter.Value);
                bridgehead.RemoveCharacter(slotCharacter.Value);
                slotCharacter.Value.SetSquad(slotCharacter.Key, this);
            }
        }
        _isOnBridgehead = false;

        base.ShowView(positionTr);
    }

    private void ToReturn()
    {
        if (IsHaveTask() && _task.GetTaskType == TaskType.SquadReturnTask)
            return;

        if (IsHaveTask())
            RemoveTask(_task);

        if (!_serviceRegistry.Has<SettlementController>())
            return;

        CharacterBridgehead bridgehead = _serviceRegistry.Get<SettlementController>().characterBridgehead;
        List<Vector3> path = _managerTerrainGrid.GetPathOnVectors(GetPosition(), bridgehead.transform.position, false);
        _taskManager.CreateSquadReturnTask(path, this);
        StartCoroutine(InvokeWithPause(() => _uiManager.ObjectPanelPool.RemovePanelObject(this)));
    }

    public override void StartBattle()
    {
        base.StartBattle();
        if (_task != null && _task.GetTaskType == TaskType.ManualAttackTask)
        {
            _uiManager.ObjectPanelPool.RemovePanelObject(this);
            _uiManager.ObjectPanelPool.AddPanelObject((IInteractPanelObject)this);
        }
    }

    public override WorldPanelType Type => _isInBattle && _task != null && _task.GetTaskType == TaskType.ManualAttackTask ? WorldPanelType.Universal : WorldPanelType.Squad;

    public override void FinishBattle()
    {
        base.FinishBattle();
        if (_task != null && _task.GetTaskType == TaskType.ManualAttackTask)
        {
            _uiManager.ObjectPanelPool.RemovePanelObject((IInteractPanelObject)this);
            _uiManager.ObjectPanelPool.AddPanelObject(this);
        }
    }

    public Sprite GetPanelIcon()
    {
        if (_task != null)
            return _task.GetIcon();

        return IsOnBridgehead ? _uiManager.HomeIcon : _uiManager.OutsideIcon;
        //return _uiManager.GetActionSprite(ActionType.Attack);
    }

    public override void Interact()
    {
        if (_task != null && _task.GetTaskType == TaskType.ManualAttackTask)
        {
            ManualAttackTask manualAttackTask = (ManualAttackTask)_task;
            manualAttackTask.enemySquad.SetAction(ActionType.None);
            manualAttackTask.playerSquad.SetAction(ActionType.None);
            _loadSceneManager.StartCombatAsync((ManualAttackTask)_task).Forget();
        }
        else
        {
            base.Interact();
        }
    }

    public override bool IsNeedShowPanel()
    {
        if (_task != null && _task.GetTaskType == TaskType.ManualAttackTask)
            return true;

        return base.IsNeedShowPanel();
    }

    public override Vector3 GetPanelPosition()
    {
        if (_task != null && _task.GetTaskType == TaskType.ManualAttackTask && _isInBattle)
            return transform.position + Vector3.down * 2f;

        return base.GetPanelPosition();
    }

    public override string GetUID()
    {
        return "PlayerSquad" + _playerData.Squads.IndexOf(this);
    }

    public override void RemoveCharacter(CharacterBaseController character)
    {
        base.RemoveCharacter(character);
        SendData();
    }

    public override void SetCharacter(int slot, CharacterBaseController character = null)
    {
        base.SetCharacter(slot, character);
        SendData();
    }

    #region ILoadingDataObject
    public override void LoadData(JObject data)
    {
        if (data == null)
            return;

        _data = data;

        for (int i = 0; i < 5; i++)
        {
            if (data[i.ToString()] != null)
            {
                string characterUid = data[i.ToString()].Value<string>();
                PlayerCharacterController character = _playerData.GetCharacter(characterUid);
                base.SetCharacter(i, character);
            }
        }

        if (data["position"] != null)
        {
            JArray posArray = data["position"] as JArray;
            Vector3 finishPos = new Vector3(posArray[0].Value<float>(), 0, posArray[1].Value<float>());
            if (_managerTerrainGrid.IsInitialized)
                finishPos = _managerTerrainGrid.Vector3ToTerrainPos(finishPos);
            ShowView();
            transform.position = finishPos;
            ChangeStateEvent?.Invoke(_uiManager.OutsideIcon);
        }

        base.LoadData(data);
    }

    #endregion ILoadingDataObject
    #region ISendDataObject
    public void SendData()
    {
        JObject delta = new JObject();
        for (int i = 0; i < 5; i++)
        {
            SlotsCharacters.TryGetValue(i, out CharacterBaseController character);
            SerializationUtility.CheckAndAddDelta(_data, delta, i.ToString(), character?.UID);

            if ((_data == null || _data[i.ToString()] == null) && character == null)
                continue;
        }

        if (delta.HasValues)
            _playerData.SendData(this, delta);
    }
    #endregion ISendDataObject
}
