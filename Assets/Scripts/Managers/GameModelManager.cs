using UnityEngine;
using System.Collections.Generic;

public static class GameModelManager
{
    private static readonly Dictionary<System.Type, Dictionary<string, IUidObject>> _modelsCache =
           new Dictionary<System.Type, Dictionary<string, IUidObject>>();

    private static readonly Dictionary<System.Type, List<IUidObject>> _allModelsCache =
        new Dictionary<System.Type, List<IUidObject>>();

    private static bool _isInitialized = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        if (_isInitialized) return;

        PreloadAllModels();
        _isInitialized = true;
    }

    private static void PreloadAllModels()
    {
        Debug.Log("Preloading all game models...");

        PreloadModels<CharacterModel>(CharacterModel.PathToResources);
        PreloadModels<BuildingModel>(BuildingModel.PathToResources);
        PreloadModels<LootModel>(LootModel.PathToResources);
        PreloadModels<QuestModel>(QuestModel.PathToResources);
        Debug.Log("All models preloaded successfully!");
    }

    private static void PreloadModels<T>(string folderPath) where T : ScriptableObject, IUidObject
    {
        var models = Resources.LoadAll<T>(folderPath);
        var type = typeof(T);

        if (!_modelsCache.ContainsKey(type))
        {
            _modelsCache[type] = new Dictionary<string, IUidObject>();
            _allModelsCache[type] = new List<IUidObject>();
        }

        foreach (var model in models)
        {
            if (model != null && !string.IsNullOrEmpty(model.UID))
            {
                _modelsCache[type][model.UID] = model;
                _allModelsCache[type].Add(model);
            }
        }

        Debug.Log($"Preloaded {models.Length} {type.Name}s");
    }

    public static T GetModel<T>(string uid) where T : class, IUidObject
    {
        if (!_isInitialized)
            Initialize();

        var type = typeof(T);

        if (type == typeof(IUidObject))
        {
            foreach (var kvp in _modelsCache)
            {
                if (kvp.Value.TryGetValue(uid, out var model))
                {
                    return model as T;
                }
            }
        }
        else if (typeof(CharacterModel).IsAssignableFrom(type))
        {
            foreach (var kvp in _modelsCache)
            {
                if (typeof(CharacterModel).IsAssignableFrom(kvp.Key) && kvp.Value.TryGetValue(uid, out var model))
                {
                    return model as T;
                }
            }
        }
        else
        {
            if (_modelsCache.TryGetValue(type, out var modelsDict) && modelsDict.TryGetValue(uid, out var model))
            {
                return model as T;
            }
        }


        Debug.LogError($"{type.Name} with UID '{uid}' not found!");
        return null;
    }

    public static List<T> GetAllModels<T>() where T : class, IUidObject
    {
        if (!_isInitialized)
            Initialize();

        var type = typeof(T);
        if (_allModelsCache.TryGetValue(type, out var models))
        {
            return models.ConvertAll(x => x as T);
        }

        return new List<T>();
    }

    public static int GetModelCount<T>() where T : class, IUidObject
    {
        if (!_isInitialized)
            Initialize();

        var type = typeof(T);
        if (_modelsCache.ContainsKey(type))
            return _modelsCache[type].Count;

        return 0;
    }

#if UNITY_EDITOR
    [UnityEditor.MenuItem("Tools/Game Models/Print Stats")]
    private static void PrintStatsMenu()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("This command works only in Play Mode!");
            return;
        }

        Debug.Log(GetStats());
    }

    [UnityEditor.MenuItem("Tools/Game Models/Reload All Models")]
    private static void ReloadModelsMenu()
    {
        ReloadAllModels();
    }
#endif

    public static void ReloadAllModels()
    {
        _modelsCache.Clear();
        _allModelsCache.Clear();
        _isInitialized = false;
        Initialize();
        Debug.Log("Models reloaded!");
    }

    public static string GetStats()
    {
        var stats = "Game Models Stats:\n";
        foreach (var kvp in _modelsCache)
        {
            stats += $"{kvp.Key.Name}: {kvp.Value.Count} models\n";
        }
        return stats;
    }
}
