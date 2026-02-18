using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class MainAnimControllerPool : CharacterAnimControllerPool
{
    [SerializeField] private CharacterAnimController _characterAnimControllersPrefab;
    [SerializeField] private SquadController _squadControllersPrefab;
    [SerializeField] private List<SquadController> _squadControllersPool;
    [SerializeField] private Transform _workerControllersParent;

    private DiContainer _container;

    [Inject]
    public void Construct(DiContainer container)
    {
        _container = container;
    }

    protected override CharacterAnimController GetDisableCharacterAnimController()
    {
        CharacterAnimController characterAnimController = base.GetDisableCharacterAnimController();

        if (characterAnimController)
            return characterAnimController;

        characterAnimController = Instantiate<CharacterAnimController>(_characterAnimControllersPrefab, this.transform);
        _characterAnimControllersPool.Add(characterAnimController);
        return characterAnimController;
    }

    public override void DisableCharacterAnimController(CharacterAnimController characterAnimController)
    {
        if (!_characterAnimControllersPool.Contains(characterAnimController))
        {
            _characterAnimControllersPool.Add(characterAnimController);
            characterAnimController.transform.SetParent(transform);
        }

        base.DisableCharacterAnimController(characterAnimController);
    }

    public SquadController GetDisableSquadController()
    {
        return GetObjectFromPool(_squadControllersPool, _squadControllersPrefab);
    }

    public void DisableSquadController(SquadController squadController)
    {
        ReturnToPool(squadController, _squadControllersPool);
    }

    private T GetObjectFromPool<T>(List<T> pool, T prefab) where T : MonoBehaviour
    {
        foreach (T item in pool)
        {
            if (!item.gameObject.activeSelf)
                return item;
        }

        T newItem = Instantiate(prefab, transform);
        pool.Add(newItem);
        return newItem;
    }

    private void ReturnToPool<T>(T item, List<T> pool) where T : MonoBehaviour
    {
        if (!pool.Contains(item))
            pool.Add(item);

        item.transform.SetParent(transform);
        item.gameObject.SetActive(false);
    }

    public WorkerController CreateWorkerController(WorkerModel workerModel, CharacterAnimController characterAnimController = null)
    {
        if (characterAnimController == null)
            characterAnimController = GetDisableCharacterAnimController();

        WorkerController worker = _container.Instantiate<WorkerController>(
               new object[] { workerModel, characterAnimController });

        return worker;
    }

    public HeroController CreateWorkerController(WorkerModel workerModel, CharacterAnimController characterAnimController = null)
    {
        if (characterAnimController == null)
            characterAnimController = GetDisableCharacterAnimController();

        WorkerController worker = _container.Instantiate<WorkerController>(
               new object[] { workerModel, characterAnimController });

        return worker;
    }
}
