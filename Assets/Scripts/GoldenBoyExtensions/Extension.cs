using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Zenject;
using Random = UnityEngine.Random;

namespace GoldenBoy
{
    public static class Extensions
    {
        [Serializable]
        public class MinMaxInt
        {
            public int Min;
            public int Max;

            private MinMaxInt() { }

            public MinMaxInt(int val)
            {
                Min = val;
                Max = val;
            }

            public MinMaxInt(int min, int max)
            {
                Min = min;
                Max = max;
            }

            public int LerpValue(float t)
            {
                return Mathf.RoundToInt(Mathf.Lerp(Min, Max, t));
            }

            public int GetRandom()
            {
                return Random.Range(Min, Max + 1);
            }

            public static bool TryParse(string s, out MinMaxInt range)
            {
                char separator = '-';
                string[] split = s.Split(separator);

                if (split.Length == 0)
                {
                    range = default;
                    return false;
                }

                if (split.Length == 1)
                {
                    bool success = int.TryParse(split[0], out int i);
                    if (!success)
                    {
                        range = default;
                        return false;
                    }

                    range = new MinMaxInt(i);
                    return true;
                }

                if (split.Length == 2)
                {
                    bool success = int.TryParse(split[0], out int min);
                    if (!success)
                    {
                        range = default;
                        return false;
                    }

                    success = int.TryParse(split[1], out int max);
                    if (!success)
                    {
                        range = default;
                        return false;
                    }

                    range = new MinMaxInt(min, max);
                    return true;
                }

                range = default;
                return false;
            }
        }

        [Serializable]
        public class SerializedDictionary<TKey, TValue> : Dictionary<TKey, TValue>, ISerializationCallbackReceiver
        {
            [SerializeField]
            private List<TKey> keys = new();
            [SerializeField]
            private List<TValue> values = new();

            public void OnBeforeSerialize()
            {
                keys.Clear();
                values.Clear();

                foreach (KeyValuePair<TKey, TValue> pair in this)
                {
                    keys.Add(pair.Key);
                    values.Add(pair.Value);
                }
            }

            public void OnAfterDeserialize()
            {
                this.Clear();

                if (keys.Count != values.Count)
                {
                    Debug.LogError("Keys count not equlas to values count");
                    return;
                }

                for (int i = 0; i < keys.Count; i++)
                {
                    this.Add(keys[i], values[i]);
                }
            }

            public KeyValuePair<TKey, TValue> this[int index]
            {
                get
                {
                    if (index < 0 || index >= keys.Count)
                        throw new ArgumentOutOfRangeException(nameof(index));

                    return new KeyValuePair<TKey, TValue>(keys[index], values[index]);
                }
            }
        }

        // To override default behavior with week starting from Sunday
        public static int DayOfWeekToInt(DayOfWeek dayOfWeek)
        {
            switch (dayOfWeek)
            {
                case DayOfWeek.Monday:
                    return 0;
                case DayOfWeek.Tuesday:
                    return 1;
                case DayOfWeek.Wednesday:
                    return 2;
                case DayOfWeek.Thursday:
                    return 3;
                case DayOfWeek.Friday:
                    return 4;
                case DayOfWeek.Saturday:
                    return 5;
                case DayOfWeek.Sunday:
                    return 6;
                default:
                    return 0;
            }
        }

        public static void SetOnClick(this Button button, UnityAction action)
        {
            button.ClearOnClick();
            button.onClick.AddListener(action);
        }

        public static void ClearOnClick(this Button button)
        {
            button.onClick.RemoveAllListeners();
        }

        public static void SetOnSelected(this Selectable selectable, UnityAction<BaseEventData> action)
        {
            EventTrigger eventTrigger = selectable.GetComponent<EventTrigger>();
            if (!eventTrigger)
                eventTrigger = selectable.gameObject.AddComponent<EventTrigger>();
            EventTrigger.Entry entry = new EventTrigger.Entry();
            entry.eventID = EventTriggerType.Select;
            entry.callback.AddListener(action);
            eventTrigger.triggers.RemoveAll(x => x.eventID == EventTriggerType.Select);
            eventTrigger.triggers.Add(entry);
        }

        public static void SetOnDeselected(this Selectable selectable, UnityAction<BaseEventData> action)
        {
            EventTrigger eventTrigger = selectable.GetComponent<EventTrigger>();
            if (!eventTrigger)
                eventTrigger = selectable.gameObject.AddComponent<EventTrigger>();
            EventTrigger.Entry entry = new EventTrigger.Entry();
            entry.eventID = EventTriggerType.Deselect;
            entry.callback.AddListener(action);
            eventTrigger.triggers.RemoveAll(x => x.eventID == EventTriggerType.Deselect);
            eventTrigger.triggers.Add(entry);
        }


        public static void SetOnHovered(this Selectable selectable, UnityAction<BaseEventData> action)
        {
            EventTrigger eventTrigger = selectable.GetComponent<EventTrigger>();
            if (!eventTrigger)
                eventTrigger = selectable.gameObject.AddComponent<EventTrigger>();
            EventTrigger.Entry entry = new EventTrigger.Entry();
            entry.eventID = EventTriggerType.PointerEnter;
            entry.callback.AddListener(action);
            eventTrigger.triggers.RemoveAll(x => x.eventID == EventTriggerType.PointerEnter);
            eventTrigger.triggers.Add(entry);
        }

        public static void SetOnUnhovered(this Selectable selectable, UnityAction<BaseEventData> action)
        {
            EventTrigger eventTrigger = selectable.GetComponent<EventTrigger>();
            if (!eventTrigger)
                eventTrigger = selectable.gameObject.AddComponent<EventTrigger>();
            EventTrigger.Entry entry = new EventTrigger.Entry();
            entry.eventID = EventTriggerType.PointerExit;
            entry.callback.AddListener(action);
            eventTrigger.triggers.RemoveAll(x => x.eventID == EventTriggerType.PointerExit);
            eventTrigger.triggers.Add(entry);
        }

        public static void SetOnValueChanged(this Slider slider, UnityAction<float> action)
        {
            slider.onValueChanged.RemoveAllListeners();
            slider.onValueChanged.AddListener(action);
        }

        public static int GetTimeInSeconds(string timeInStr)
        {
            if (string.IsNullOrEmpty(timeInStr))
                return 0;

            int totalSeconds = 0;

            string[] timeParts = timeInStr.Split(',', System.StringSplitOptions.RemoveEmptyEntries);

            foreach (string part in timeParts)
            {
                string trimmedPart = part.Trim();
                if (string.IsNullOrEmpty(trimmedPart))
                    continue;

                int openBracketIndex = trimmedPart.IndexOf('(');
                int closeBracketIndex = trimmedPart.IndexOf(')');

                if (openBracketIndex == -1 || closeBracketIndex == -1 || closeBracketIndex <= openBracketIndex)
                    continue;

                string timeType = trimmedPart.Substring(0, openBracketIndex).Trim().ToLower();
                string valueStr = trimmedPart.Substring(openBracketIndex + 1, closeBracketIndex - openBracketIndex - 1).Trim();

                if (!int.TryParse(valueStr, out int value) || value < 0)
                    continue;

                totalSeconds += timeType switch
                {
                    "seconds" => value,
                    "minutes" => value * 60,
                    "hours" => value * 3600,
                    "days" => value * 86400,
                    _ => 0
                };
            }

            return totalSeconds;
        }

        public static int ToInt(object value)
        {
            return Mathf.RoundToInt(ToFloat(value));
        }

        public static float ToFloat(object value)
        {
            switch (value)
            {
                case null:
                    return 0f;
                case float f:
                    return f;
                case double d:
                    return (float)d;
                case int i:
                    return i;
                case long l:
                    return l;
                default:
                    if (float.TryParse(value.ToString(), System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture, out float parsed))
                        return parsed;
                    throw new FormatException($"cannot parse number from '{value}'");
            }
        }

        public static Dictionary<TEnum, int> StringToDictionaryEnumCount<TEnum>(string inputString) where TEnum : struct, Enum
        {
            var result = new Dictionary<TEnum, int>();

            if (string.IsNullOrWhiteSpace(inputString))
                return result;

            var entries = inputString.Split(',', StringSplitOptions.RemoveEmptyEntries);

            foreach (var entry in entries)
            {
                if (TryStringToEnumCount<TEnum>(entry, out TEnum enumType, out int count))
                {
                    result[enumType] = result.TryGetValue(enumType, out int currentValue) ? currentValue + count : count;
                }
            }

            return result;
        }

        public static bool TryStringToEnumCount<TEnum>(string enumCountStr, out TEnum enumType, out int count) where TEnum : struct, Enum
        {
            enumType = default;
            count = 0;
            var cleanEntry = enumCountStr.Trim();
            var match = Regex.Match(cleanEntry, @"^([a-zA-Z_][a-zA-Z0-9_]*)\((\d+)\)$");

            if (!match.Success)
                return false;

            var enumName = match.Groups[1].Value.Trim();
            var countStr = match.Groups[2].Value;

            if (!int.TryParse(countStr, out int amount) || amount < 0)
                return false;

            if (enumName.Equals("minutes", StringComparison.OrdinalIgnoreCase))
            {
                enumName = "seconds";
                amount *= 60;
            }
            else if (enumName.Equals("hours", StringComparison.OrdinalIgnoreCase))
            {
                enumName = "seconds";
                amount *= 3600;
            }

            count = amount;
            return Enum.TryParse<TEnum>(enumName, true, out enumType);
        }

        public static T ParseEnum<T>(string value) where T : struct, Enum
        {
            if (string.IsNullOrEmpty(value))
                throw new ArgumentException("Value cannot be null or empty", nameof(value));

            if (Enum.TryParse<T>(value, true, out T result))
                return result;

            throw new ArgumentException($"Value '{value}' is not a valid {typeof(T).Name}");
        }

        public static string ToCompactString(this int number)
        {
            if (number >= 1000000)
                return (number / 1000000f).ToString("0.##") + "m";
            else if (number >= 1000)
                return (number / 1000f).ToString("0.##") + "k";
            else
                return number.ToString();
        }

        public static string ToTimeString(this int seconds)
        {
            if (seconds < 0)
                return "00:00:00";

            int hours = seconds / 3600;
            int minutes = (seconds % 3600) / 60;
            int remainingSeconds = seconds % 60;

            return $"{hours:D2}:{minutes:D2}:{remainingSeconds:D2}";
        }

        public static void ChangeImageAlpha(this Image image, float alpha)
        {
            Color color = image.color;
            if (color.a == alpha)
                return;

            color.a = alpha;
            image.color = color;
        }

        public static void ChangeImageBlack(this Image image, float blackPercent)
        {
            float t = Mathf.Clamp01(blackPercent);
            Color targetColor = Color.Lerp(Color.white, Color.black, t);
            image.CrossFadeColor(targetColor, 0f, true, true);
        }

        public static List<T> AdjustObjectCount<T>(List<T> objects, int desiredCount, DiContainer container = null, T prefab = null, Transform parent = null) where T : Component
        {
            List<T> returnObjects = new(objects);

            if (parent == null && objects.Count > 0)
                parent = objects[0].transform.parent;

            int currentCount = returnObjects.Count;

            if (currentCount > desiredCount)
            {
                for (int i = desiredCount; i < currentCount; i++)
                {
                    if (returnObjects[i] != null)
                    {
                        returnObjects[i].gameObject.SetActive(false);
                        returnObjects.RemoveAt(i);
                        currentCount--;
                        i--;
                    }
                }
            }
            else if (currentCount < desiredCount)
            {
                T objectPrefab = prefab;
                if (objectPrefab == null && objects.Count > 0)
                    objectPrefab = objects[0];

                if (objectPrefab == null)
                {
                    Debug.LogError("Cannot create new objects - no prefab provided and no existing objects to copy!");
                    return returnObjects;
                }

                for (int i = currentCount; i < desiredCount; i++)
                {
                    T newObj = container != null ?
                        container.InstantiatePrefabForComponent<T>(objectPrefab, parent) :
                        UnityEngine.Object.Instantiate(objectPrefab, parent);
                    newObj.gameObject.SetActive(true);
                    returnObjects.Add(newObj);
                    objects.Add(newObj);
                }
            }

            for (int i = 0; i < desiredCount && i < returnObjects.Count; i++)
            {
                if (returnObjects[i] != null)
                    returnObjects[i].gameObject.SetActive(true);
            }

            return returnObjects;
        }

        public static List<T> GetComponentsInChildrenOnly<T>(this Transform parent) where T : Component
        {
            List<T> components = new List<T>();

            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                T[] childComponents = child.GetComponentsInChildren<T>(true);
                components.AddRange(childComponents);
            }

            return components;
        }
        public static List<int> ReduceListProportionally(int maxSum, List<int> numbers)
        {
            if (numbers == null || numbers.Count == 0)
                return new List<int>();

            long currentSum = numbers.Sum(x => (long)x);
            if (currentSum <= maxSum)
                return new List<int>(numbers);

            double reductionFactor = (double)maxSum / currentSum;
            var reducedNumbers = new List<int>();
            long newSum = 0;

            for (int i = 0; i < numbers.Count; i++)
            {
                int reducedNumber = (int)Math.Floor(numbers[i] * reductionFactor);
                reducedNumbers.Add(reducedNumber);
                newSum += reducedNumber;
            }

            long remaining = maxSum - newSum;

            if (remaining > 0)
            {
                var fractionalParts = new List<(int Index, double Fraction)>();
                for (int i = 0; i < numbers.Count; i++)
                {
                    double fractionalPart = numbers[i] * reductionFactor - reducedNumbers[i];
                    fractionalParts.Add((i, fractionalPart));
                }
                var indicesToIncrease = fractionalParts
                    .OrderByDescending(x => x.Fraction)
                    .Take((int)remaining)
                    .Select(x => x.Index)
                    .ToList();

                foreach (int index in indicesToIncrease)
                {
                    reducedNumbers[index]++;
                }
            }

            return reducedNumbers;
        }

        public static void SetSpriteAndExpand(this Image image, Sprite sprite, float scale = 1f)
        {
            if (image == null || sprite == null) return;

            image.sprite = sprite;
            if (sprite != null)
            {
                Vector2 originalSize = sprite.rect.size;
                image.rectTransform.sizeDelta = originalSize * scale;
            }
        }

        public static IEnumerator InvokeWithPause(Action action)
        {
            yield return null;
            action?.Invoke();
        }

        public static IEnumerator InvokeWithTime(Action action, float time)
        {
            yield return new WaitForSeconds(time);
            action?.Invoke();
        }

        public static float FloatToDecibels(this float value)
        {
            return Mathf.Log10(value) * 20;
        }

        public static float DecibelsToLinear(this float value)
        {
            return Mathf.Pow(10, value / 20f);
        }


        public static class EditorMethodsWrapper
        {
            public static T CreateObjectInstance<T>(string assetName, string pathFromResources) where T : ScriptableObject
            {
#if UNITY_EDITOR
                try
                {
                    string targetPath = $"Assets/Resources/{pathFromResources}/{assetName}.asset";

                    string directory = System.IO.Path.GetDirectoryName(targetPath);
                    if (!System.IO.Directory.Exists(directory))
                    {
                        System.IO.Directory.CreateDirectory(directory);
                    }

                    T existingAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<T>(targetPath);
                    if (existingAsset != null)
                    {
                        return existingAsset;
                    }

                    T newAsset = ScriptableObject.CreateInstance<T>();
                    UnityEditor.AssetDatabase.CreateAsset(newAsset, targetPath);
                    UnityEditor.AssetDatabase.SaveAssets();
                    UnityEditor.AssetDatabase.Refresh();

                    return UnityEditor.AssetDatabase.LoadAssetAtPath<T>(targetPath);

                }
                catch (System.Exception e)
                {
                    Debug.LogError($"Error creating asset: {e.Message}");
                    return null;
                }
#else
        return null;
#endif
            }
        }
    }
}