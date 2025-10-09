using System.Collections.Generic;
using UnityEngine;

public class BuildingViewManager : MonoBehaviour
{
    private List<BuildingController> _buildings = new();

    public List<BuildingController> GetUnbuiltBuildings(BuildingType type)
    {
        List<BuildingController> _buildings = new();

        foreach (BuildingController buildingController in _buildings)
        {
            if (!buildingController.IsMaxLevel && buildingController.BuildingType == type)
                _buildings.Add(buildingController);
        }
        return _buildings;
    }
}
