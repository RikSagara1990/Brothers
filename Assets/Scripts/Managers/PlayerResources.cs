//using Newtonsoft.Json.Linq;

public class PlayerResource //: LoadDataObject
{
    public ResourcesEnum Type;
    public int Amount => _value;
    private int _value;

    public void Add(int amount)
    {
        _value += amount;
    }

    public void Remove(int value)
    {
        _value -= value;
        if (_value < 0)
            _value = 0;
    }

    public void SetValue(int value)
    {
       _value = value; 
    }

    // #region ILoadingDataObject

    // public override string UID => Type.ToString();
    // public override void LoadData(JObject data)
    // {
    //     if (data == null)
    //         return;

    //     _value = data["value"]?.Value<int>() ?? 0;
    // }

    // #endregion ILoadingDataObject
}
