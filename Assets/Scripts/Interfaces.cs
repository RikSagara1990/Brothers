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
    public PanelType GetPanelType();
    public bool IsNeedShowPanel();
    public UnityEngine.Vector3 GetPanelPosition();
}

public interface IInvisibleUpdatingPosButton : IInteractInvisibleButton
{
    public bool IsNeedToUpdatePosition();
}

public interface ITimerPanelObject : IPanelObject
{
    public bool IsNeedToUpdate();
    public void GetUpdateValue(out float progress, out string remainingTime);
    public string GetInitializeLabel();
    public Sprite GetPanelIcon();
}

public interface SquadHealthPanel : IPanelObject
{
    public bool IsNeedToUpdate();
    public string GetInitializeLabel();
    public Sprite GetPanelIcon();
    public Action UpdateValueAction(float progress);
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
