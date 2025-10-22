using System.Collections;
using UnityEngine;
using Zenject;
using static GoldenBoy.Extension.Extensions;

public class BuildingController : ObjectState, IPurchasePanelObject
{
    [SerializeField]
    private BuildingModel _buildingModel;
    [SerializeField]
    private BuildingView _buildingView;

    public int GetCurrentLevel => _currentLevel;
    public bool IsInitialized => _initialized;

    public BuildingType BuildingType => _buildingModel.GetBuildingType;
    public string UID => _buildingModel.UID;
    public string GetName => _buildingModel.GetName;
    public string GetDescription => _buildingModel.GetDescription;
    public SerializedDictionary<ResourcesEnum, int> Cost => _buildingModel.GetBaseCost;
    public bool IsMaxLevel => _currentLevel == _gameSettings.MaxBuildingLv;
    public Vector3 GetExitPosition => _buildingView.GetExitPosition;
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
        _buildingView.SetMaterial(_gameSettings.BuildingPreviewMat);
        _cameraManager.ShowPosition(_buildingView.GetViewPosition());
    }

    public void HidePriview()
    {
        _buildingView.SetMaterial(_gameSettings.BuildingStandartMat);
        _buildingView.SetView(_currentLevel, false);
    }

    private void OnEnable()
    {
        StartCoroutine(Initialize());
    }

    private IEnumerator Initialize()
    {
        if (!_buildingModel)
        {
            Debug.LogError("Missing BuildingModel!");
            gameObject.SetActive(false);
            yield break;
        }
        if (!_buildingView)
        {
            Debug.LogError("Missing BuildingView!");
            gameObject.SetActive(false);
            yield break;
        }

        yield return new WaitWhile(() => !ManagerTerrainGrid.IsInitialized);

        SetLevel(_buildingModel.GetBaseLevel, false);
        _initialized = true;
    }


    #region ICostPanelObject
    public Sprite GetPurchaseIcon()
    {
        return _buildingView.GetPrefabForLv(_currentLevel + 1).MainSpriteRendere.sprite;
    }

    public string GetPurchaseNameUid()
    {
        if (_currentLevel == 0)
            return _buildingModel.GetName;

        return $"#{_buildingModel.GetName} #ShortLevel {_currentLevel + 1}";
    }

    public string GetPurchaseDescriptionUid()
    {
        return _buildingModel.GetDescription;
    }

    public SerializedDictionary<ResourcesEnum, int> GetPurchaseCost()
    {
        return _buildingModel.GetBaseCost;
    }
    #endregion ICostPanelObject
}
