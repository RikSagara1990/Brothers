using System;
using System.Collections.Generic;
using GoldenBoy.FileLogger;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;

public static class SerializationUtility
{
    public static string DictionaryToJson<TEnum, TValue>(Dictionary<TEnum, TValue> dict)
         where TEnum : Enum
    {
        var settings = new JsonSerializerSettings();
        settings.Converters.Add(new StringEnumConverter());
        settings.Formatting = Formatting.Indented;

        return JsonConvert.SerializeObject(dict, settings);
    }

    public static Dictionary<TEnum, TValue> JsonToDictionary<TEnum, TValue>(string json)
      where TEnum : Enum
    {
        var settings = new JsonSerializerSettings();
        settings.Converters.Add(new StringEnumConverter());

        return JsonConvert.DeserializeObject<Dictionary<TEnum, TValue>>(json, settings);
    }

    public static string WrapJson(this string json, string tagName)
    {
        return $"{{\"{tagName}\": {json}}}";
    }

    public static string UnwrapJson(this string wrappedJson, string tagName)
    {
        if (string.IsNullOrWhiteSpace(wrappedJson))
            return null;

        try
        {
            JObject obj = JObject.Parse(wrappedJson);
            var token = obj[tagName];

            if (token == null)
                return null;

            return token.ToString();
        }
        catch (Exception ex)
        {
            FileLogger.LogError($"Error unpacking JSON: {ex.Message}");
            throw new Exception($"Error unpacking JSON: {ex.Message}", ex);
        }
    }

    public static string ToUnixJson(this DateTime dateTime)
    {
        JsonSerializerSettings settings = new JsonSerializerSettings();
        settings.Converters.Add(new UnixDateTimeConverter());
        settings.Formatting = Formatting.Indented;

        return JsonConvert.SerializeObject(dateTime, settings);
    }

    public static int ToInt(this string intStr)
    {
        if(int.TryParse(intStr, out int result))
            return result;

        FileLogger.LogError($"Can't parse {intStr} to int");
        return 0;
    }
}
