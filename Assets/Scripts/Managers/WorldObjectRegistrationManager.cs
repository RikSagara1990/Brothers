using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

public class WorldObjectRegistrationManager : LoadDataObject
{
    public override string UID => "WorldObjects";
    public Action<string, QuestAction> ObjectUidWithActionEvent;
    private Dictionary<string, ResourceObject> _resourceByUid = new();
    private Dictionary<string, PlayerCharacterController> _playerCharactersByUid = new();
    private Dictionary<string, BuildingController> _buildingsByUid = new();
    private Dictionary<string, SquadController> _squadByUid = new();
    private Dictionary<string, JObject> _objectData;

    public T GetObject<T>(string uidObject) where T : class, IUidObject
    {
        switch (typeof(T).Name)
        {
            case nameof(PlayerCharacterController):
                if (_playerCharactersByUid.TryGetValue(uidObject, out PlayerCharacterController character))
                    return character as T;
                break;

            case nameof(ResourceObject):
                if (_resourceByUid.TryGetValue(uidObject, out ResourceObject resource))
                    return resource as T;
                break;

            case nameof(BuildingController):
                if (_buildingsByUid.TryGetValue(uidObject, out BuildingController building))
                    return building as T;
                break;
            default:
                return null;
        }
        return null;
    }

    public void RegistrationObject<T>(T uidObject) where T : class, IUidObject
    {
        switch (uidObject)
        {
            case PlayerCharacterController character:
                if (!_playerCharactersByUid.ContainsKey(character.UID))
                    _playerCharactersByUid.Add(character.UID, character);
                break;

            case ResourceObject resourceObject:
                if (!_resourceByUid.ContainsKey(resourceObject.UID))
                    _resourceByUid.Add(resourceObject.UID, resourceObject);
                break;
            case BuildingController buildingController:
                if (!_buildingsByUid.ContainsKey(buildingController.UID))
                    _buildingsByUid.Add(buildingController.UID, buildingController);
                break;
            case SquadController squadController:
                if (!_squadByUid.ContainsKey(squadController.UID))
                    _squadByUid.Add(squadController.UID, squadController);
                break;
        }
    }

    public void UnregistrationObject<T>(T uidObject) where T : class, IUidObject
    {
        switch (uidObject)
        {
            case PlayerCharacterController character:
                if (_playerCharactersByUid.ContainsKey(character.UID))
                    _playerCharactersByUid.Remove(character.UID);
                break;

            case ResourceObject resourceObject:
                if (_resourceByUid.ContainsKey(resourceObject.UID))
                    _resourceByUid.Remove(resourceObject.UID);
                break;
            case BuildingController buildingController:
                if (_buildingsByUid.ContainsKey(buildingController.UID))
                    _buildingsByUid.Remove(buildingController.UID);
                break;
        }
    }

    public void SetEventInRegistredObject(IUidObject uidObject, QuestAction questAction)
    {
        ObjectUidWithActionEvent?.Invoke(uidObject.UID, questAction);
    }

    public override void LoadData(JObject data)
    {
        if (data == null)
        {
            _objectData.Clear();
            return;
        }

        if (data.TryGetValue("enemies", out var enemiesToken))
        {
            if (enemiesToken is JObject enemiesObj)
                foreach (var prop in enemiesObj.Properties())
                {
                    JObject enemyData = prop.Value as JObject;
                    _objectData.Add(prop.Name, enemyData);
                    _squadByUid.TryGetValue(prop.Name, out SquadController squadController);
                    if(squadController != null)
                    squadController.LoadData(enemyData);
                }
        }
    }
}
