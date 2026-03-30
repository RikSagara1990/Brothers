using System.Collections.Generic;
using UnityEngine;

public class SceneDependencies : MonoBehaviour
{
    [SerializeField] private List<InitializeObject> _initializeObjects = new List<InitializeObject>();
    [SerializeField] private string _gridName;
    private int _initializingIndex = 0;

    public void Initialize()
    {
        for (int i = 0; i < _initializeObjects.Count; i++)
        {
            _initializeObjects[i].Initialize();
        }
    }
}
