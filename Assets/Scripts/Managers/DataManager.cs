using System.Collections.Generic;
using Newtonsoft.Json.Linq;

public class DataManager
{
    Dictionary<string, JObject> _uidData = new Dictionary<string, JObject>();
    private Dictionary<string, JObject> _forServerData = new Dictionary<string, JObject>();
    Dictionary<string, ISerializeObject> _serializeObjectByUid = new Dictionary<string, ISerializeObject>();

    public void SaveData(ISerializeObject serializeObject, JObject newData)
    {
        if (newData == null)
            return;

        if (!_uidData.TryGetValue(serializeObject.UID, out JObject existingData))
        {
            _uidData[serializeObject.UID] = newData;
            MarkDirty(serializeObject.UID, newData);
            return;
        }

        JObject delta = new JObject();
        foreach (var property in newData.Properties())
        {
            if (!JToken.DeepEquals(existingData[property.Name], property.Value))
            {
                existingData[property.Name] = property.Value;
                delta.Add(property.Name, property.Value);
            }
        }

        if (delta.HasValues)
            MarkDirty(serializeObject.UID, delta);
    }

    public JObject LoadData(ISerializeObject serializeObject)
    {
        return _uidData.TryGetValue(serializeObject.UID, out JObject data) ? data : null;
    }

    public void SubscribeSerializeObject(ISerializeObject serializeObject)
    {
        if (!_serializeObjectByUid.ContainsKey(serializeObject.UID))
            _serializeObjectByUid.Add(serializeObject.UID, serializeObject);

        JObject data = LoadData(serializeObject);
        if (data != null)
            serializeObject.LoadData(data);
    }

    public void UnsubscribeSerializeObject(ISerializeObject serializeObject)
    {
        if (_serializeObjectByUid.ContainsKey(serializeObject.UID))
            _serializeObjectByUid.Remove(serializeObject.UID);
    }

    private void MarkDirty(string uid, JObject delta)
    {
        if (!_forServerData.TryGetValue(uid, out JObject existing))
        {
            _forServerData.Add(uid, delta);
            return;
        }

        foreach (var prop in delta.Properties())
            existing[prop.Name] = prop.Value;
    }

    public JObject GetPendingDeltas()
    {
        var result = new JObject();
        foreach (var kvp in _forServerData)
            result[kvp.Key] = kvp.Value;

        return result;
    }

    public void ClearPendingDeltas()
    {
        _forServerData.Clear();
    }
}
