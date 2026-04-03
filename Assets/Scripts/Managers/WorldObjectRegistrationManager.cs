using System;
using System.Collections.Generic;
using UnityEngine;

public class WorldObjectRegistrationManager
{
    public Action<string, QuestAction> ObjectUidWithActionEvent;
    private Dictionary<string, IPanelObject> _registeredWordObjects = new();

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

    public void SetEventInRegisterWordObject(IUidObject uidObject, QuestAction questAction)
    {
        ObjectUidWithActionEvent?.Invoke(uidObject.UID, questAction);
    }
}
