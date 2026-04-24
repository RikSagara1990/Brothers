using System;
using Newtonsoft.Json.Linq;

public class TownComponent : BuildingComponent
{
    public int GetMaxWarriorCount => _maxWarriorCount;
    public Action UpdateMaxWarriorsCount;
    private int _baseWarriorCounts;
    private int _maxWarriorCount;


    private void CalculateMaxWarriorsCount()
    {
        if (_baseWarriorCounts == 0)
            InitializeBaseValues();

        _maxWarriorCount = _gameSettings.GetMaxWarriorCount(_baseWarriorCounts, _currentLevel);
        UpdateMaxWarriorsCount?.Invoke();
    }

    private void InitializeBaseValues()
    {
        string production = _buildingModel.GetProduction;
        if (!string.IsNullOrEmpty(production))
        {
            string[] parts = production.Replace(")", "").Split('(');
            if (parts[0] == "Warriors")
                _baseWarriorCounts = int.Parse(parts[1]);
        }
    }

    #region BuildingComponent

    public override void Enable()
    {
        base.Enable();


        CalculateMaxWarriorsCount();
    }
    public override void Disable()
    {
    }

    public override void SetStartTime(DateTime startTime)
    {
        base.Enable();
    }

    #endregion BuildingComponent

    #region ILoadingDataObject
    public override string UID => _buildingModel.UID + "TownComponent";

    public override void LoadData(JObject data)
    {
    }

    #endregion ILoadingDataObject
}
