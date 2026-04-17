using System.Collections.Generic;
using Zenject;

public class DataManager
{
    Dictionary<string, Dictionary<string, string>> _sceneUIdData = new Dictionary<string, Dictionary<string, string>>();
    private LoadSceneManager _loadSceneManager;

    [Inject]
    public void Construct(LoadSceneManager loadSceneManager)
    {
        _loadSceneManager = loadSceneManager;
    }

    public void SaveData(ISerializeObject serializeObject, string data)
    {
        if (!_sceneUIdData.ContainsKey(_loadSceneManager.CurrentSceneName))
            _sceneUIdData.Add(_loadSceneManager.CurrentSceneName, new Dictionary<string, string>());

        _sceneUIdData[_loadSceneManager.CurrentSceneName][serializeObject.UID] = data;
    }

    public string GetData(ISerializeObject serializeObject)
    {
        if (_sceneUIdData.ContainsKey(_loadSceneManager.CurrentSceneName) && _sceneUIdData[_loadSceneManager.CurrentSceneName].ContainsKey(serializeObject.UID))
            return _sceneUIdData[_loadSceneManager.CurrentSceneName][serializeObject.UID];

        return string.Empty;
    }
}
