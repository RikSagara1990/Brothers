using System;
using System.Collections.Generic;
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
            if (newValue == null)
            {
                delta.Remove(key);
                return;
            }
            if (!JToken.DeepEquals(token, JToken.FromObject(newValue)))
                delta[key] = JToken.FromObject(newValue);
        }
        else
        {
            if (newValue != null)
                delta[key] = JToken.FromObject(newValue);
            else
            {
                delta.Remove(key);
            }
        }
    }

    public static bool GetJobjectByKey(this JObject data, string key, out JObject jobject)
    {
        if (data[key] == null)
        {
            jobject = null;
            return false;
        }
        jobject = data[key] as JObject;
        return true;
    }
    public static bool GetJObjectByKeys(this JObject data, List<string> keys, out JObject jobject)
    {
        jobject = null;
        JObject dataPart = data;
        for (int i = 0; i < keys.Count; i++)
        {
            if (!dataPart.GetJobjectByKey(keys[i], out dataPart))
            {
                return false;
            }
        }
        jobject = dataPart;
        return true;
    }
}
