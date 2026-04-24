using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

public class MilitaryYardComponent : BuildingComponent, IInteractPanelObject
{
    [SerializeField] private Sprite _icon;
    private KeyValuePair<TypeBySquadTurn, int> _production;
    private List<WarriorModel> _warriors;
    public int Level => _currentLevel;
    public List<WarriorModel> WarriorModels => _warriors;
    public TownComponent TowmComponent => _settlement.towmComponent;

    public int GetMaxTrainCount()
    {
        return _gameSettings.GetMaxTrainTroops(_production.Value, _buildingController.GetCurrentLevel);
    }

    public void SetTask(TrainTask task)
    {
        _buildingController.SetTask(task);
    }

    public void RemoveTask(TrainTask task)
    {
        if (!IsHaveTask(task))
            return;

        _buildingController.RemoveTask(task);
    }

    public bool IsHaveTask(TrainTask task)
    {
        return _buildingController.IsHaveTask(task);
    }

    #region BuildingComponent

    public override void Enable()
    {
        base.Enable();

        if( GoldenBoy.Extensions.TryStringToEnumCount<TypeBySquadTurn>(_buildingModel.GetProduction, out TypeBySquadTurn resourcesType, out int count))
        {
            
        }
        _production = new KeyValuePair<TypeBySquadTurn, int>(resourcesType, count);
        _warriors = GameModelManager.GetAllModels<WarriorModel>();
        for (int i = 0; i < _warriors.Count; i++)
        {
            if (_warriors[i].GetTypeBySquadTurn() != _production.Key)
            {
                _warriors.RemoveAt(i);
                i--;
            }
        }

        _uiManager.ObjectPanelPool.AddPanelObject(this);
    }

    public override void Disable()
    {
        _uiManager.ObjectPanelPool.RemovePanelObject(this);
    }

    public override void SetStartTime(DateTime startTime)
    {
    }
    #endregion BuildingComponent

    #region IInteractPanelObject
    public Vector3 GetPanelPosition()
    {
        return _buildingController.GetPanelPosition();
    }

    public Vector3 GetPosition()
    {
        return transform.position;
    }

    public void Interact()
    {
        //_uiManager.CharacterPanel.Show(this);
    }

    public bool IsNeedShowPanel()
    {
        return true;
    }

    public Sprite GetPanelIcon()
    {
        return _icon;
    }

    public bool IsActive => _currentLevel > 0;
    #endregion IInteractPanelObject

    #region ILoadingDataObject
    public override string UID => _buildingModel.UID + "MilitaryYardComponent";

    public override void LoadData(JObject data)
    {
    }
    #endregion ILoadingDataObject
}
