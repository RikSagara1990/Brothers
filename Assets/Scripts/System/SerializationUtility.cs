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
        return JsonConvert.SerializeObject(dateTime, _unixSettings);
    }

    public static DateTime FromUnixJson(this string jsonDateTime)
    {
        if (string.IsNullOrEmpty(jsonDateTime))
            return DateTime.MinValue;

        return JsonConvert.DeserializeObject<DateTime>(jsonDateTime, _unixSettings);
    }

    public static int ToInt(this string intStr)
    {
        if (int.TryParse(intStr, out int result))
            return result;

        FileLogger.LogError($"Can't parse {intStr} to int");
        return 0;
    }

    private static readonly JsonSerializerSettings _unixSettings = new JsonSerializerSettings
    {
        Converters = { new UnixDateTimeConverter() },
        Formatting = Formatting.Indented
    };
}
