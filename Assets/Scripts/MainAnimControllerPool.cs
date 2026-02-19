using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Zenject;

public class MainAnimControllerPool : MonoBehaviour
{
    [SerializeField] private CharacterAnimController _characterAnimControllersPrefab;
    private HashSet<CharacterAnimController> _freeCharacterAnimControllersPool = new();
    [SerializeField] private Transform _freeControllersParent;
    [SerializeField] private Transform _busyControllersParent;
    [SerializeField] private SquadController _squadControllersPrefab;
    private HashSet<SquadController> _squadControllersPool;
    [SerializeField] private Transform _workerControllersParent;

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

    public WorkerController CreateWorkerController(WorkerModel workerModel, CharacterAnimController characterAnimController = null)
    {
        if (characterAnimController == null)
            characterAnimController = GetFreeCharacterAnimController();

        WorkerController worker = _container.Instantiate<WorkerController>(
               new object[] { workerModel, characterAnimController });

        return worker;
    }

    public HeroController CreateHeroController(HeroModel heroModel, CharacterAnimController characterAnimController = null)
    {
        if (characterAnimController == null)
            characterAnimController = GetFreeCharacterAnimController();

        HeroController hero = _container.Instantiate<HeroController>(
               new object[] { heroModel, characterAnimController });

        return hero;
    }

    public WarriorController CreateWarriorController(WarriorModel warriorModel, int count)
    {
        WarriorController warrior = _container.Instantiate<WarriorController>(
               new object[] { warriorModel, count });

        return warrior;
    }
}
