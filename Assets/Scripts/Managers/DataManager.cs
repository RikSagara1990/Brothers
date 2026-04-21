using System.Collections.Generic;
using Zenject;

public class DataManager
{
    Dictionary<string, string> _uidData = new Dictionary<string, string>();
    Dictionary<string, ISerializeObject> _serializeObjectByUid = new Dictionary<string, ISerializeObject>();

    public void SaveData(ISerializeObject serializeObject)
    {
        if (!_uidData.ContainsKey(serializeObject.UID))
            _uidData.Add(serializeObject.UID, serializeObject.ToJson());

        TryAddSerializeObject(serializeObject);

        _uidData[serializeObject.UID] = serializeObject.ToJson();
    }

    public string GetData(ISerializeObject serializeObject)
    {
        if (_uidData.ContainsKey(serializeObject.UID))
            serializeObject.FromJson(_uidData[serializeObject.UID]);

        TryAddSerializeObject(serializeObject);

        return null;
    }

    public void TryAddSerializeObject(ISerializeObject serializeObject)
    {
        if (!_serializeObjectByUid.ContainsKey(serializeObject.UID))
            _serializeObjectByUid.Add(serializeObject.UID, serializeObject);
    }

    public void RemoveSerializeObject(ISerializeObject serializeObject)
    {
        if (_serializeObjectByUid.ContainsKey(serializeObject.UID))
            _serializeObjectByUid.Remove(serializeObject.UID);
    }
}
