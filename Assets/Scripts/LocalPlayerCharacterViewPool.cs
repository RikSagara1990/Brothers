using System.Collections.Generic;
using UnityEngine;

public class LocalPlayerViewCharacterPool : MonoBehaviour
{
    [SerializeField] private CharacterViewController _characterViewControllersPrefab;
    [SerializeField] private List<CharacterViewController> _characterViewControllersPool = new();
    [SerializeField] private Dictionary<WorkerController, CharacterViewController> _workersViewDictionary = new();
    [SerializeField] private Transform _workerStartPosition = null;

    private bool _isInitialized;

    private void Awake()
    {
        if (!_isInitialized)
            Initialize();
    }

    public Vector3 GetStartPosition()
    {
        return _workerStartPosition.position;
    }

    private void Initialize()
    {
        foreach (CharacterViewController characterViewController in _characterViewControllersPool)
        {
            characterViewController.gameObject.SetActive(false);
        }
        _isInitialized = true;
    }
    public void EnableCharacter(WorkerController workerController, Transform trPosition = null)
    {
        if (!_isInitialized)
            Initialize();

        CharacterViewController characterViewController = GetFreeCharacterVC();
        characterViewController.transform.position = trPosition ? trPosition.position : _workerStartPosition.position;
        characterViewController.SetController(workerController);
        _workersViewDictionary.Add(workerController, characterViewController);
        characterViewController.gameObject.SetActive(true);
    }

    public void DisableCharacter(WorkerController workerController)
    {
        if (!_workersViewDictionary.ContainsKey(workerController))
            return;

        _workersViewDictionary[workerController].gameObject.SetActive(false);
        _workersViewDictionary.Remove(workerController);
    }

    private CharacterViewController GetFreeCharacterVC()
    {
        foreach (CharacterViewController characterViewController in _characterViewControllersPool)
        {
            if (!characterViewController.gameObject.activeSelf)
                return characterViewController;
        }

        CharacterViewController characterVC = Instantiate<CharacterViewController>(_characterViewControllersPrefab, this.transform);
        _characterViewControllersPool.Add(characterVC);
        return characterVC;
    }

    public bool TryGetCharacterViewController(WorkerController workerController, out CharacterViewController characterViewController)
    {
        return _workersViewDictionary.TryGetValue(workerController, out characterViewController);
    }

    public bool IsActiveViewController(WorkerController workerController)
    {
        return _workersViewDictionary.ContainsKey(workerController);
    }
}
