using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class UIManager : MonoBehaviour
{
    [SerializeField] private Sprite _woodIcon;
    [SerializeField] private Sprite _foodIcon;
    [SerializeField] private Sprite _copperIcon;
    [SerializeField] private Sprite _ironIcon;
    [SerializeField] private Sprite _goldIcon;
    public ManagerPanelPool ObjectPanelPool;
    public BuilldingPanel BuilldingPanel;
    public DialogPanel DialogPanel;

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

    public void SetOpenedPanel(Transform panel)
    {
        if (_openedPanels.Contains(panel))
            return;

        _openedPanels.Add(panel);
        _inputManager.SetState(GameState.UI);
    }

    public void ClosePanel(Transform panel)
    {
        if (!_openedPanels.Contains(panel))
            return;

        _openedPanels.Remove(panel);
        if (_openedPanels.Count < 1)
            _inputManager.SetState(GameState.Game);
    }



}
