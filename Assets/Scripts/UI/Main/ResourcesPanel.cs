using Zenject;
using TMPro;
using UnityEngine;
using static GoldenBoy.Extensions;
public class ResourcePanel : MonoBehaviour
{
    [SerializeField] private ResourcesEnum _resourceType;
    [SerializeField] private TextMeshProUGUI _textMeshProUGUI;
    [SerializeField] private FadeOutRisingObject _fadeOutRisingObject;
    private PlayerData _playerData;

    [Inject]
    public void Construct(PlayerData playerData)
    {
        _playerData = playerData;

        if (gameObject.activeSelf)
        {
            AddListeners();
            UpdateResourcePanel();
        }
    }

    private void OnEnable()
    {
        AddListeners();
        UpdateResourcePanel();
    }

    private void OnDisable()
    {
        RemoveListeners();
    }

    private void AddListeners()
    {
        if (_playerData == null)
            return;
        _playerData.AddResourcesEvent += ShowAddingResource;
        _playerData.RemoveResourcesEvent += ShowRemovingResource;
    }

    private void RemoveListeners()
    {
        _playerData.AddResourcesEvent -= ShowAddingResource;
        _playerData.RemoveResourcesEvent -= ShowRemovingResource;
    }

    private void ShowAddingResource(ResourcesEnum resource, int count, bool silent)
    {
        if (_resourceType == resource)
        {
            if (!silent)
                _fadeOutRisingObject.ShowAddingValue(count.ToCompactString());

            UpdateResourcePanel();
        }
    }

    private void ShowRemovingResource(ResourcesEnum resource, int count, bool silent)
    {
        if (_resourceType == resource)
        {
            if (!silent)
                _fadeOutRisingObject.ShowRemovingValue(count.ToCompactString());
                
            UpdateResourcePanel();
        }
    }

    private void UpdateResourcePanel()
    {
        if (_playerData == null)
            return;

        _textMeshProUGUI.text = _playerData.GetCurrentResource(_resourceType).ToCompactString();
    }
}
