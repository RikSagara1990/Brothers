using Newtonsoft.Json.Linq;

public class PlayerResource : SerializeObject
{
    public ResourcesEnum Type;
    public int Amount => _value;
    private int _value;

    public void Add(int amount)
    {
        _value += amount;
        SaveData();
    }

    public void Remove(int value)
    {
        _value -= value;
        if (_value < 0)
            _value = 0;

        SaveData();
    }

    #region SerializeObject

    protected override JObject ToJson()
    {
        if (_value < 1)
            return null;

        JObject data = new JObject
        {
            ["value"] = _value
        };

        return data;
    }

    public override string UID => Type.ToString();
    public override void LoadData(string dataStr)
    {
        _value = dataStr.ToInt();
    }

    #endregion SerializeObject
}
