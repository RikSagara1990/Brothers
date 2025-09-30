using System;
using UnityEngine;

public class BuildingController : ObjectState
{
    [SerializeField]
    private BuildingModel _buildingModel;
    [SerializeField]
    private BuildingView _buildingView;

    public int GetCurrentLevel => _currentLevel;
    public bool IsInitialized => _initialized;

    private int _currentLevel = -1;
    private bool _initialized;
    private WorkerController _currentWorker;

    public void StartConstruction(int Level)
    {

    }

    public void StartUpdate()
    {
        Debug.Log("StartUpdate");
        ToUpdate();
    }

    protected override void ToUpdate()
    {
        base.ToUpdate();

        _buildingView.ShowDust();
    }

    public void SetLevel(int Level, bool PlayAnimation = true)
    {
        base.Done();
        _currentLevel = Level;
        _buildingView.SetView(Level, PlayAnimation);
    }

    private void OnEnable()
    {
        Initialize();
    }

    private void Initialize()
    {
        if (!_buildingModel)
        {
            Debug.LogError("Missing BuildingModel!");
            return;
        }
        if (!_buildingView)
        {
            Debug.LogError("Missing BuildingView!");
            return;
        }

        SetLevel(_buildingModel.GetBaseLevel, false);
        _initialized = true;
    }
}
