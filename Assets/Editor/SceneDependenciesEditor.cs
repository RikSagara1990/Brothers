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
            var listPropertyMonoInitialize = so.FindProperty("_initializeMonoObjects");

            if (listProperty != null && listPropertyMonoInitialize != null)
            {
                var allInitObjects = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
                var foundObjects = new List<GameObject>();
                var foundMonoInitializeObjects = new List<MonoInitialize>();

                foreach (var obj in allInitObjects)
                {
                    if (obj is MonoInitialize monoInitialize)
                    {
                        if (!foundMonoInitializeObjects.Contains(monoInitialize))
                        {
                            if (obj is SettlementController)
                                foundMonoInitializeObjects.Insert(0, monoInitialize);
                            else
                                foundMonoInitializeObjects.Add(monoInitialize);
                        }
                        continue;
                    }
                    if (obj is IInitializeObject)
                    {
                        if (!foundObjects.Contains(obj.gameObject))
                        {
                            foundObjects.Add(obj.gameObject);
                        }
                    }
                }
                listPropertyMonoInitialize.ClearArray();
                for (int i = 0; i < foundMonoInitializeObjects.Count; i++)
                {
                    listPropertyMonoInitialize.InsertArrayElementAtIndex(i);
                    listPropertyMonoInitialize.GetArrayElementAtIndex(i).objectReferenceValue = foundMonoInitializeObjects[i];
                }

                listProperty.ClearArray();
                for (int i = 0; i < foundObjects.Count; i++)
                {
                    listProperty.InsertArrayElementAtIndex(i);
                    listProperty.GetArrayElementAtIndex(i).objectReferenceValue = foundObjects[i];
                }


                so.ApplyModifiedProperties();

                Debug.Log($"Added {foundObjects.Count} GameObjects with IInitializeObject and {foundMonoInitializeObjects.Count} MonoInitializeObject");
            }
            else
            {
                Debug.LogError("Can't find _initializeObjects or _initializeMonoObjects field. Make sure it exists in SceneDependencies class");
            }
        }
    }
}
#endif