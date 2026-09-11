using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEngine;

public interface IUidObject
{
    string UID { get; }
}

public interface IAnimControllerRunner
{
    public void ClearAnimController(CharacterAnimController characterAnimController);
}

public interface ITaskRunner
{
    public void SetAction(ActionType actionType);
    public string GetUID();
    public void LookTo(Vector3 direction);
    public void HideView();
    public bool IsLookToVector(Vector3 vector3);
    public void SetPositionWithRotation(Vector3 vector3);
    public Vector3 GetPosition();
    public void SetTask(ITask task);
    public void RemoveTask(ITask task);
    public bool IsHaveTask(ITask task = null);
    public void SetPath(List<Vector3> pathPoints);
}

public interface ITask : IGetLogInformation, ISendDataObject, ILoadingDataObject, IToJson
{
    public float GetProgress();
    public bool IsFinished();
    public void UpdateTask();
    public bool IsNeedToUpdateTimerPanel();
    public double GetRemainingTimeInSecond();
    public TaskType GetTaskType { get; }
    public Sprite GetIcon();
    public void StartTask();
    public bool IsStartTask();
    public DateTime GetFinishTime();
    public void UnloadingData();
    public bool IsLoadingData();
    public void SetData(JObject data);
}

public interface ISelectableObject
{
    public bool IsNeedToUpdateSelectedPanelPosition();
    public List<SelectablePanelButtonData> GetSelectableButtonData();
    public Vector3 GetSelectablePanelPosition();
    public void ToSelectObject();
    public void UnselectObject();
}

public interface IPanelObject
{
    public bool IsNeedShowPanel();
    public UnityEngine.Vector3 GetPanelPosition();
    public UnityEngine.Vector3 GetPosition();
    public WorldPanelType Type => WorldPanelType.Universal;
    public bool IsActive { get; }

}

public interface IInvisibleUpdatingPosButton : IInteractInvisibleButton
{
    public bool IsNeedToUpdatePosition();
}

public interface ISquadWorldPanel : IInvisibleUpdatingPosButton
{
    public List<Sprite> GetSquadIcon();
    public Vector3 GetHealthPanelPosition();
    public float GetHealthPercent();
    event Action ChangeHealthEvent;
    event Action StartBattleEvent;
    event Action FinishBattleEvent;
    public bool IsShowHealthPanel();
    public new WorldPanelType Type => WorldPanelType.Squad;
}

public interface ITimerPanelObject : IPanelObject
{
    public bool IsNeedToUpdate();
    public void GetUpdateValue(out float progress, out string remainingTime);
    public string GetInitializeLabel();
    public Sprite GetPanelIcon();
}

public interface IInteractInvisibleButton : IPanelObject, ISelectableObject
{
    public void Interact();
    public Vector2 GetButtonSize();
}

public interface IInteractPanelObject : IPanelObject
{
    public void Interact();
    public Sprite GetPanelIcon();
}

public interface ICustomInteractPanel : IInteractPanelObject
{
    public bool IsNeedToUpdate();
    public string GetLabel();
}

public interface IOccupiedNodeObject : ITerrainNodeObject
{
    public List<Vector2Int> GetLocalOccupiedGridPositios();
    public void SetLocalOccupiedGridPositios(List<Vector2Int> positions);
    public Vector3 GetParentPosition();
}

public interface IGetLogInformation
{
    public string GetLogInfo();
}

public interface IPurchasePanelObject
{
    public Sprite GetPurchaseIcon();
    public string GetPurchaseNameUid();
    public string GetPurchaseDescriptionUid();
    public Dictionary<ResourcesEnum, int> GetPurchaseCost();
    public List<KeyValuePair<IPurchasePanelObject, int>> GetLockNameRequirements();
}

[SerializeField]
public interface IInitializeObject
{
    public UniTask Initialize();
}

public interface ILoadingDataObject : IUidObject
{
    public void LoadData(JObject data);
}

public interface ISendDataObject : IUidObject
{
    public void SendData();
    public SendDataKey GetDataKey();
}

public interface ISendChildDataObject : IUidObject
{
    public void SendData(ISendDataObject sendDataObject, JObject data);
}

public interface IToJson
{
    public JObject ToJson();
}

public interface IFromJson
{
    public void FromJson(JObject data);
}

public interface IAuthProvider
{
    AuthProviderType ProviderType { get; }
    bool IsAvailable { get; }
    UniTask<AuthResult> SignIn();
    UniTask SignOut();
}
