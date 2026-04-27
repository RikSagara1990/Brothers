using System;
using System.Collections.Generic;

public class WorldObjectRegistrationManager
{
    public Action<string, QuestAction> ObjectUidWithActionEvent;
    private Dictionary<string, IPanelObject> _registeredWordObjects = new();
    private Dictionary<string, ResourceObject> _resourceByUid = new();
    private Dictionary<string, PlayerCharacterController> _playerCharactersByUid = new();

    public void RegisterWordObject(IUidObject uidObject, IPanelObject panelObject)
    {
        if (!_registeredWordObjects.ContainsKey(uidObject.UID))
            _registeredWordObjects.Add(uidObject.UID, panelObject);

        ObjectUidWithActionEvent?.Invoke(uidObject.UID, QuestAction.Registered);
    }

    public void UnregisterWordObject(IUidObject uidObject)
    {
        if (_registeredWordObjects.ContainsKey(uidObject.UID))
            _registeredWordObjects.Remove(uidObject.UID);
    }

    public IPanelObject GetPanelObject(string uidObject)
    {
        if (_registeredWordObjects.TryGetValue(uidObject, out IPanelObject panelObject))
        {
            return panelObject;
        }
        return null;
    }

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
            default:
                if (_registeredWordObjects.TryGetValue(uidObject, out IPanelObject panelObject))
                    return panelObject as T;
                break;
        }
        return null;
    }

    public void RegisterationObject<T>(T uidObject) where T : class, IUidObject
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
        }
    }

    public void SetEventInRegisterWordObject(IUidObject uidObject, QuestAction questAction)
    {
        ObjectUidWithActionEvent?.Invoke(uidObject.UID, questAction);
    }

    public void RegisterObject(ResourceObject resourceObject)
    {
        if (!_resourceByUid.ContainsKey(resourceObject.UID))
            _resourceByUid.Add(resourceObject.UID, resourceObject);

        RegisterWordObject(resourceObject, resourceObject);
    }

    public void RegisterObject(PlayerCharacterController playerCharacter)
    {
        if (!_playerCharactersByUid.ContainsKey(playerCharacter.UID))
            _playerCharactersByUid.Add(playerCharacter.UID, playerCharacter);
    }

    public void UnregisterObject(ResourceObject resourceObject)
    {
        if (_resourceByUid.ContainsKey(resourceObject.UID))
            _resourceByUid.Remove(resourceObject.UID);

        UnregisterWordObject(resourceObject);
    }

    public void UnregisterObject(PlayerCharacterController playerCharacter)
    {
        if (_playerCharactersByUid.ContainsKey(playerCharacter.UID))
            _playerCharactersByUid.Remove(playerCharacter.UID);
    }
}
