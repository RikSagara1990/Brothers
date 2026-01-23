using Zenject;
using TMPro;
using UnityEngine;
using GoldenBoy.Extension;
public class ResourcePanel : MonoBehaviour
{
    [SerializeField] ResourcesEnum resourceType;
    [SerializeField] TextMeshProUGUI textMeshProUGUI;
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
        _playerData.AddResourcesEvent += CheckChangedResource;
        _playerData.RemoveResourcesEvent += CheckChangedResource;
    }

    private void RemoveListeners()
    {
        if (_playerData == null)
            return;
        _playerData.AddResourcesEvent -= CheckChangedResource;
        _playerData.RemoveResourcesEvent -= CheckChangedResource;
    }

    private void CheckChangedResource(ResourcesEnum resource, int count)
    {
        if (resource == resourceType)
            UpdateResourcePanel();
    }

    private void UpdateResourcePanel()
    {
        if (_playerData == null)
            return;

        textMeshProUGUI.text = _playerData.GetCurrentResource(resourceType).ToCompactString();
    }
}
