using System;
using Newtonsoft.Json.Linq;

public static class SerializationUtility
{
    public static DateTime FromUnixTimestamp(this long timestamp)
    {
        return DateTimeOffset.FromUnixTimeSeconds(timestamp).UtcDateTime;
    }

    public static long ToUnixTimestamp(this DateTime dateTime)
    {
        return new DateTimeOffset(dateTime).ToUnixTimeSeconds();
    }

    public static void CheckAndAddDelta(JObject oldData, JObject delta, string key, object newValue)
    {
        if (oldData != null && oldData.TryGetValue(key, out var token))
        {
            if (!JToken.DeepEquals(token, JToken.FromObject(newValue)))
                delta[key] = JToken.FromObject(newValue);
        }
        else
        {
            if (newValue != null)
                delta[key] = JToken.FromObject(newValue);
        }
    }
}
