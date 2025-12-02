using System.Collections.Generic;
using GoldenBoy.FileLogger;
using UnityEngine;
using Zenject;

public class UIManager : MonoBehaviour
{
    [SerializeField] private Sprite _woodIcon;
    [SerializeField] private Sprite _foodIcon;
    [SerializeField] private Sprite _copperIcon;
    [SerializeField] private Sprite _ironIcon;
    [SerializeField] private Sprite _goldIcon;
    [SerializeField] private Sprite _lumberjackIcon;
    [SerializeField] private Sprite _farmerIcon;
    [SerializeField] private Sprite _minerIcon;
    [SerializeField] private Sprite _instructorIcon;
    [SerializeField] private Sprite _doctorIcon;
    [SerializeField] private Sprite _builderIcon;
    [SerializeField] private Sprite _warriorIcon;
    public ManagerPanelPool ObjectPanelPool;
    public BuilldingPanel BuilldingPanel;
    public DialogPanel DialogPanel;
    public CharacterPanel CharacterPanel;
    public ActionPanel ActionPanel;
    private InputManager _inputManager;
    private List<Transform> _openedPanels = new();


    [Inject]
    public void Construct(InputManager inputManager)
    {
        _inputManager = inputManager;
    }

    public Sprite GetResourceSprite(ResourcesEnum type)
    {
        switch (type)
        {
            case ResourcesEnum.wood:
                return _woodIcon;
            case ResourcesEnum.food:
                return _foodIcon;
            case ResourcesEnum.copper:
                return _copperIcon;
            case ResourcesEnum.iron:
                return _ironIcon;
            case ResourcesEnum.gold:
                return _goldIcon;
            default:
                return null;
        }
    }

    public Sprite GetProfessionSprite(Profession profession)
    {
        switch (profession)
        {
            case Profession.Lumberjack:
                return _lumberjackIcon;
            case Profession.Farmer:
                return _farmerIcon;
            case Profession.Miner:
                return _minerIcon;
            case Profession.Instructor:
                return _instructorIcon;
            case Profession.Doctor:
                return _doctorIcon;
            case Profession.Builder:
                return _builderIcon;
            default:
                return null;
        }
    }


    public void SetOpenedPanel(Transform panel)
    {
        FileLogger.Log($"Open panel {panel.name}");
        if (_openedPanels.Contains(panel))
            return;

        _openedPanels.Add(panel);
        _inputManager.SetState(GameState.UI);
    }

    public bool IsOpenedPanel(Transform panel)
    {
        return _openedPanels.Contains(panel);
    }

    public void ClosePanel(Transform panel)
    {
        FileLogger.Log($"Close panel {panel.name}");
        if (!_openedPanels.Contains(panel))
            return;

        _openedPanels.Remove(panel);
        if (_openedPanels.Count < 1)
            _inputManager.SetState(GameState.Game);
    }
}
