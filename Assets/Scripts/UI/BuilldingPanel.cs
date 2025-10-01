using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class BuilldingPanel : MonoBehaviour
{
    [Serializable]
    public class BuildingButton
    {
        Button Button;
        Image Icon;

    }
    [SerializeField] List<BuildingButton> buildingButtons = new();
    private PlayerData _playerData;
    private TaskManager _taskManager;
    private UIManager _uiManager;

    [Inject]
    public void Construct(PlayerData playerData, TaskManager taskManager, UIManager uiManager)
    {
        _playerData = playerData;
        _taskManager = taskManager;
        _uiManager = uiManager;
    }
}
