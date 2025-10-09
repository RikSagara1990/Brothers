using UnityEngine;

public class UIManager : MonoBehaviour
{
    [SerializeField] private Sprite _woodIcon;
    [SerializeField] private Sprite _foodIcon;
    [SerializeField] private Sprite _copperIcon;
    [SerializeField] private Sprite _ironIcon;
    [SerializeField] private Sprite _goldIcon;
    public ManagerPanelPool ObjectPanelPool;
    public BuilldingPanel BuilldingPanel;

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


}
