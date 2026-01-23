using System;
using System.Collections.Generic;
using UnityEngine;

public class WorldObjectRegistrationManager : MonoBehaviour
{
    public Action<String> RegisterWordObjectEvent;
    public Action<String> UnregisterWordObjectEvent;
    private Dictionary<string, IPanelObject> _registeredWordObjects = new();

    public void RegisterWordObject(IUidObject uidObject, IPanelObject panelObject)
    {
        if (!_registeredWordObjects.ContainsKey(uidObject.UID))
        {
            _registeredWordObjects.Add(uidObject.UID, panelObject);
            RegisterWordObjectEvent?.Invoke(uidObject.UID);
        }
    }

    public void UnregisterWordObject(IUidObject uidObject)
    {
        if (_registeredWordObjects.ContainsKey(uidObject.UID))
        {
            _registeredWordObjects.Remove(uidObject.UID);
            UnregisterWordObjectEvent?.Invoke(uidObject.UID);
        }
    }

    public IPanelObject GetPanelObject(string uidObject)
    {
        if (_registeredWordObjects.TryGetValue(uidObject, out IPanelObject panelObject))
        {
            return panelObject;
        }
        return null;
    }

    public bool IsHaveObject(string uidObject)
    {
        return _registeredWordObjects.ContainsKey(uidObject);
    }
}
