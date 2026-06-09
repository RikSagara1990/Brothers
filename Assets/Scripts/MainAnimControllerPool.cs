using System.Collections.Generic;
using System.Linq;
using GoldenBoy.FileLogger;
using UnityEngine;
using Zenject;

public class MainControllerPool : MonoBehaviour
{
    [SerializeField] private CharacterAnimController _characterAnimControllersPrefab;
    [SerializeField] private Transform _freeControllersParent;
    [SerializeField] private Transform _busyControllersParent;
    [SerializeField] private SquadController _squadControllersPrefab;
    [SerializeField] private LineRenderer _pathLinePrefab;
    [SerializeField] private PlayerSquadController _playerSquadControllersPrefab;
    private HashSet<CharacterAnimController> _freeCharacterAnimControllersPool = new();
    private HashSet<SquadController> _freeSquadControllersPool;
    private HashSet<SquadController> _squadControllersPool;
    private Dictionary<List<Vector3>, LineRenderer> _busyPathLinePool = new();
    private HashSet<LineRenderer> _freePathLinePool = new();

    private DiContainer _container;

    [Inject]
    public void Construct(DiContainer container)
    {
        _container = container;
    }

    public CharacterAnimController GetCharacterAnimController(CharacterModel characterModel, CharacterBaseController controller = null)
    {
        CharacterAnimController characterViewController = GetFreeCharacterAnimController();
        characterViewController.Initialize(characterModel, controller);
        return characterViewController;
    }

    private CharacterAnimController GetFreeCharacterAnimController()
    {
        if (_freeCharacterAnimControllersPool.Count > 0)
        {
            CharacterAnimController characterAnimController = _freeCharacterAnimControllersPool.First();
            _freeCharacterAnimControllersPool.Remove(characterAnimController);
            characterAnimController.transform.SetParent(_busyControllersParent, false);
            return characterAnimController;
        }

        CharacterAnimController newCharacterAnimController = _container.InstantiatePrefabForComponent<CharacterAnimController>(_characterAnimControllersPrefab, this.transform);
        newCharacterAnimController.transform.SetParent(_busyControllersParent, false);
        return newCharacterAnimController;
    }

    public PlayerSquadController GetFreePlayerSquadController()
    {
        PlayerSquadController newPlayerSquadController = _container.InstantiatePrefabForComponent<PlayerSquadController>(_playerSquadControllersPrefab, this.transform);
        return newPlayerSquadController;
    }

    public void SetInFreeCharacterAnimControllers(CharacterAnimController characterAnimController)
    {
        if (!_freeCharacterAnimControllersPool.Contains(characterAnimController))
            _freeCharacterAnimControllersPool.Add(characterAnimController);

        characterAnimController.transform.SetParent(_freeControllersParent, false);
    }

    private SquadController GetDisableSquadController()
    {
        return GetObjectFromPool(_squadControllersPool, _squadControllersPrefab);
    }

    private void DisableSquadController(SquadController squadController)
    {
        ReturnToPool(squadController, _squadControllersPool);
    }

    public void DisablePathLine(List<Vector3> path)
    {
        if (!_busyPathLinePool.ContainsKey(path))
            return;

        LineRenderer lineRenderer = _busyPathLinePool[path];
        _freePathLinePool.Add(lineRenderer);
        lineRenderer.gameObject.SetActive(false);
    }

    public void SetPathLine(List<Vector3> path)
    {
        if (_busyPathLinePool.ContainsKey(path))
            return;

        LineRenderer lineRenderer;
        if (_freePathLinePool.Count > 0)
        {
            lineRenderer = _freePathLinePool.First();
            _freePathLinePool.Remove(lineRenderer);
        }
        else
        {
            lineRenderer = Instantiate(_pathLinePrefab, transform);
        }
        SetLineRendererPositions(lineRenderer, path);
    }

    private void SetLineRendererPositions(LineRenderer lineRenderer, List<Vector3> path)
    {
        if (lineRenderer == null)
        {
            FileLogger.LogError("LineRenderer не найден!");
            return;
        }

        lineRenderer.positionCount = path.Count;
        lineRenderer.SetPositions(path.ToArray());
        _busyPathLinePool.Add(path, lineRenderer);
        lineRenderer.gameObject.SetActive(true);
    }

    private T GetObjectFromPool<T>(HashSet<T> pool, T prefab) where T : MonoBehaviour
    {
        if (pool.Count > 0)
        {
            T poolObject = pool.First();
            pool.Remove(poolObject);
            return poolObject;
        }

        return _container.InstantiatePrefabForComponent<T>(prefab, transform);
    }

    private void ReturnToPool<T>(T item, HashSet<T> pool) where T : MonoBehaviour
    {
        if (!pool.Contains(item))
            pool.Add(item);

        item.transform.SetParent(transform);
        item.gameObject.SetActive(false);
    }

    public PlayerCharacterController CreatePlayerCharacterController(CharacterModel characterModel, string uid, CharacterAnimController characterAnimController = null)
    {
        if (characterAnimController == null)
            characterAnimController = GetFreeCharacterAnimController();

        PlayerCharacterController playerCharacter = _container.Instantiate<PlayerCharacterController>(
               new object[] { characterModel, characterAnimController, uid});

        return playerCharacter;
    }

    public CharacterBaseController CreateCharacterController(CharacterModel workerModel, string uid, CharacterAnimController characterAnimController = null)
    {
        if (characterAnimController == null)
            characterAnimController = GetFreeCharacterAnimController();

        CharacterBaseController character = _container.Instantiate<CharacterBaseController>(
               new object[] { workerModel, characterAnimController, uid});

        return character;
    }
}
