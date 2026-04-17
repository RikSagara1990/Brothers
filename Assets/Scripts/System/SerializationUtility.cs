using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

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

    public static string WrapJson(this string json, string tagName)
    {
        return $"{{\"{tagName}\": {json}}}";
    }
}
