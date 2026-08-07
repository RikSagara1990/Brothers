using System.Collections.Generic;
using GoldenBoy.FileLogger;
using UnityEngine;
using Zenject;

public class UIManager : MonoBehaviour
{
    [Header("CanvasUi")]
    public RectTransform CanvasUiRectTr;
    [Header("Resource icons")]
    [SerializeField] private Sprite _woodIcon;
    [SerializeField] private Sprite _foodIcon;
    [SerializeField] private Sprite _copperIcon;
    [SerializeField] private Sprite _ironIcon;
    [SerializeField] private Sprite _goldIcon;
    [Header("Profession icons")]
    [SerializeField] private Sprite _lumberjackIcon;
    [SerializeField] private Sprite _farmerIcon;
    [SerializeField] private Sprite _minerIcon;
    [SerializeField] private Sprite _instructorIcon;
    [SerializeField] private Sprite _doctorIcon;
    [SerializeField] private Sprite _builderIcon;
    [SerializeField] private Sprite _warriorIcon;
    [Header("Action icons")]
    [SerializeField] private Sprite _moveIcons;
    [SerializeField] private Sprite _pickIcons;
    [SerializeField] private Sprite _miningIcons;
    [SerializeField] private Sprite _fightIcons;
    [SerializeField] private Sprite _buildingIcons;
    [Header("Squad stat icons")]
    public Sprite HomeIcon;
    public Sprite OutsideIcon;
    public Sprite SquadReturnIcon;
    [Header("Build selected icons")]
    public Sprite BuildingUpgradeIcon;
    [Header("Selected effect")]
    [SerializeField] private GameObject _clickEffect;
    [SerializeField] private float _clickEffectYOffset = 1f;
    [Header("Style")]
    public Color textColorNormalWhite;
    public Color textColorNormalBlack;
    public Color textColorWarning;
    [Space]
    public ManagerPanelPool ObjectPanelPool;
    public BuildingPanel BuilldingPanel;
    public DialogPanel DialogPanel;
    public CharactersPanel CharactersPanel;
    public ActionPanel ActionPanel;
    public List<SquadPanel> SquadPanels;
    public ObjectSelectedPanel ObjectSelectedPanel;
    public QuestsPanel QuestsPanel;
    public BuildUpdatePanel BuildUpdatePanel;
    public SquadChoosePanel SquadChoosePanel;
    public LoadingPanel LoadingPanel;
    public AutorizationPanel AutorizationPanel;
    public Hint Hint;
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

    public Sprite GetActionSprite(ActionType action)
    {
        switch (action)
        {
            case ActionType.Move:
                return _moveIcons;
            case ActionType.Pick:
                return _pickIcons;
            case ActionType.Mining:
                return _miningIcons;
            case ActionType.Attack:
                return _fightIcons;
            case ActionType.Building:
                return _buildingIcons;
            case ActionType.SquadMovement:
                return _moveIcons;
            default:
                return null;
        }
    }


    public void SetOpenedPanel(Transform panel)
    {
        FileLogger.Log($"Open panel {panel.name}", panel.gameObject);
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
        FileLogger.Log($"Close panel {panel.name}", panel.gameObject);
        if (!_openedPanels.Contains(panel))
            return;

        _openedPanels.Remove(panel);
        if (_openedPanels.Count < 1)
            _inputManager.SetState(GameState.Game);
    }

    public void ClickEffectSetActive(bool active)
    {
        _clickEffect.SetActive(active);
    }

    public void ClickEffectSetPosition(Vector3 position)
    {
        position.y += _clickEffectYOffset;
        _clickEffect.transform.position = position;
    }
}
