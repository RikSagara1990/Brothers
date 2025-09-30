using UnityEngine;

public class BuildingUpdateAnim : MonoBehaviour
{
    [SerializeField]
    private BuildingController _buildingController;
    [SerializeField]
    private float _updateTime, _pauseTime;
    [SerializeField]
    private float _constructionTime;

    private bool _initialized;
    private float _currentTimeToUpdate, _currentTimeForPause;

    private void FixedUpdate()
    {
        if (!_buildingController.IsInitialized || !_initialized)
            return;

        if (_buildingController.GetCurrentLevel < 0)
        {
            if (Time.time > _constructionTime)
            {
                _buildingController.SetLevel(0);
            }
        }
        else
        {
            if (_currentTimeForPause > 0)
            {
                _currentTimeForPause -= Time.fixedDeltaTime;
                return;
            }

            if (_buildingController.IsUpdate())
            {
                if (_currentTimeToUpdate <= 0)
                {
                    _buildingController.SetLevel(_buildingController.GetCurrentLevel + 1);
                    _currentTimeToUpdate = _updateTime;
                    _currentTimeForPause = _pauseTime;
                }
                else
                {
                    _currentTimeToUpdate -= Time.fixedDeltaTime;
                }
            }
            else
            {
                _buildingController.StartUpdate();
                _currentTimeToUpdate = _updateTime;
            }
        }
    }

    private void OnEnable()
    {
        Initialize();
    }

    private void Initialize()
    {
        if (!_buildingController)
        {
            Debug.LogError("Missing BuildingController!");
            return;
        }

        _currentTimeForPause = _pauseTime;
        _initialized = true;
    }
}
