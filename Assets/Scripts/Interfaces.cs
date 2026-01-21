using System;
using System.Collections.Generic;
using UnityEngine;

public interface IUidObject
{
    string UID { get; }
}

public interface ICharacter : IUidObject
{
    TypeBySquadTurn TypeBySquadTurn { get; }
    ICharacterModel CharacterModel { get; }
    public CharacterAnimController GetCharacterViewController();
    public void SetSettlement(SettlementController settlementController);
}

public interface ICharacterModel : IUidObject
{
    Sprite GetIcon { get; }
    string GetUidName { get; }
    RareType GetRareType { get; }
    TypeBySquadTurn GetAttackType { get; }
}

public interface ITask : IGetLogInformation
{
    public float GetProgress();
    public bool IsFinished();
    public void UpdateTask();
    public bool IsNeedToUpdateTimerPanel();
    public double GetRemainingTimeInSecond();
    public string GetNameUid();
    public Sprite GetIcon();
    public void StartTask();
    public bool IsStartTask();
    public DateTime GetFinishTime();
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
    public WorldPanelType Type => WorldPanelType.Universal;
}

public interface IInvisibleUpdatingPosButton : IInteractInvisibleButton
{
    public bool IsNeedToUpdatePosition();
}

public interface ISquadPanel : IInvisibleUpdatingPosButton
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
}
