using UnityEngine;
using Zenject;
using static GoldenBoy.Extension.Extensions;

public class BuildingController : ObjectState
{
    [SerializeField]
    private BuildingModel _buildingModel;
    [SerializeField]
    private BuildingView _buildingView;

    public int GetCurrentLevel => _currentLevel;
    public bool IsInitialized => _initialized;

    public BuildingType BuildingType => _buildingModel.GetBuildingType;
    public Sprite GetMainSprite => _buildingView.GetMainSpriteForLv(_currentLevel);
    public string UID => _buildingModel.UID;
    public string GetName => _buildingModel.GetName;
    public string GetDescription => _buildingModel.GetDescription;
    public SerializedDictionary<ResourcesEnum, int> Cost => _buildingModel.GetBaseCost;
    public int BuildingTimeByMinutes => _buildingModel.GetBaseBuildingTimeByMinutes;
    public bool IsMaxLevel => _currentLevel == _gameSettings.MaxBuildingLv;
    private CameraManager _cameraManager;
    private int _currentLevel = 0;
    private bool _initialized;
    private WorkerController _currentWorker;
    private GameSettings _gameSettings;

    [Inject]
    public void Construct(CameraManager cameraManager, GameSettings gameSettings)
    {
        _cameraManager = cameraManager;
        _gameSettings = gameSettings;
    }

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

    public void ShowPreview()
    {
        _buildingView.SetView(_currentLevel + 1, false);
        _cameraManager.ShowPosition(_buildingView.GetViewPosition());
    }

    public void HidePriview()
    {
        _buildingView.SetView(_currentLevel, false);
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

    // private SerializedDictionary<ResourcesEnum, int> GetCost()
    // {

    // }
}
