using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CreateAssetMenu(fileName = "TerrainLayerTypes", menuName = "A*/TerrainLayerTypes")]

public class TerrainLayerTypes : ScriptableObject
{
    #region CustomClasses
    [System.Serializable]
    public class TerrainNodeType
    {
        public float cost;
        public bool IsWalkable;
        public Material ViewMaterial;
    }
    #endregion CustomClasses

    [System.Serializable]
    public struct TerrainLayerTypePair
    {
        public TerrainNodeType NodeType;
        public TerrainLayer[] Layers;
    }

    public const string TerrainLayerTypesPath = "AStar/TerrainLayerTypes";

    public List<string> errors = new List<string>();

    [SerializeField] private List<TerrainLayerTypePair> _layerTypes = new();
    private static TerrainLayerTypes _cachedRef;
    private bool _initialized;
    private Dictionary<TerrainLayer, TerrainNodeType> _layerTypesDict = new();

    public static List<string> ForceInit()
    {
        Load();
        if (!_cachedRef)
        {
            List<string> errors = new List<string>();
            errors.Add($"Missin file in {TerrainLayerTypes.TerrainLayerTypesPath}");
            Debug.LogError(errors[0]);
            return errors;
        }

        _cachedRef._initialized = false;
        _cachedRef.errors = _cachedRef.Init();
        return _cachedRef.errors;
    }

    public static bool IsHaveTerrainLayerTypesInResource()
    {
        if (_cachedRef)
            return true;

        Load();
        return _cachedRef;
    }

    private static TerrainLayerTypes Load()
    {
        if (_cachedRef)
            return _cachedRef;

        _cachedRef = Resources.Load<TerrainLayerTypes>(TerrainLayerTypesPath);
        return _cachedRef;
    }

    private List<string> Init()
    {
        if (_initialized)
            return null;

        _initialized = true;
        _layerTypesDict = new Dictionary<TerrainLayer, TerrainNodeType>();

        errors.Clear();
        if (_layerTypes.Count == 0)
            errors.Add("Layer Types is Empty!");

        for (int i = 0; i < _layerTypes.Count; i++)
            {
                if (_layerTypes[i].Layers == null || _layerTypes[i].NodeType == null)
                {
                    errors.Add($"[TerrainLayerTypes] Null value encountered in the layer pairs definition at index {i}!");
                    continue;
                }

                for (int j = 0; j < _layerTypes[i].Layers.Length; j++)
                {
                    if (_layerTypesDict.ContainsKey(_layerTypes[i].Layers[j]))
                    {
                        errors.Add($"[TerrainLayerTypes] Layer {_layerTypes[i].Layers[j]} defined multiple times!");
                        continue;
                    }

                    _layerTypesDict.Add(_layerTypes[i].Layers[j], _layerTypes[i].NodeType);
                }
            }

        foreach (string errorsStr in errors)
            Debug.LogError(errorsStr);

        return errors;
    }

    public static TerrainNodeType GetNodeTypeForLayer(TerrainLayer layer)
    {
        Load();
        if (!_cachedRef)
            return null;

        _cachedRef.Init();

        if (!_cachedRef._layerTypesDict.ContainsKey(layer))
            return null;
        return _cachedRef._layerTypesDict[layer];
    }
}

#if UNITY_EDITOR
[CustomEditor(typeof(TerrainLayerTypes))]
public class TerrainLayerTypesEditor : Editor
{
    private TerrainLayerTypes TerrainLayerTypes;

    private void OnEnable()
    {
        TerrainLayerTypes = (TerrainLayerTypes)target;
    }
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EditorGUILayout.Space();
        if (GUILayout.Button("Validate"))
        {
            TerrainLayerTypes.ForceInit();
        }

        if (TerrainLayerTypes.errors.Count > 0)
        {
            GUIStyle statusStyle = new GUIStyle(EditorStyles.label);
            statusStyle.normal.textColor = Color.red;
            foreach (string errorStr in TerrainLayerTypes.errors)
            {
                GUILayout.Label(errorStr, statusStyle);
            }
        }
    }
}
#endif
