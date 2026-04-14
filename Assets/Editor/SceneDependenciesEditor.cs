#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.Collections.Generic;

[CustomEditor(typeof(SceneDependencies), true)]
public class SceneDependenciesEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        if (GUILayout.Button("Find All IInitializeObject", GUILayout.Height(30)))
        {
            var sceneDeps = (SceneDependencies)target;

            var so = new SerializedObject(sceneDeps);
            var listProperty = so.FindProperty("_initializeObjects");

            if (listProperty != null)
            {
                var allInitObjects = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
                var foundObjects = new List<GameObject>();

                foreach (var obj in allInitObjects)
                {
                    if (obj is IInitializeObject)
                    {
                        if (!foundObjects.Contains(obj.gameObject))
                        {
                            if (obj is SettlementController)
                                foundObjects.Insert(0, obj.gameObject);
                            else
                                foundObjects.Add(obj.gameObject);
                        }
                    }
                }

                listProperty.ClearArray();

                for (int i = 0; i < foundObjects.Count; i++)
                {
                    listProperty.InsertArrayElementAtIndex(i);
                    listProperty.GetArrayElementAtIndex(i).objectReferenceValue = foundObjects[i];
                }

                so.ApplyModifiedProperties();

                Debug.Log($"Added {foundObjects.Count} GameObjects with IInitializeObject");
            }
            else
            {
                Debug.LogError("Can't find _initializeObjects field. Make sure it exists in SceneDependencies class");
            }
        }
    }
}
#endif