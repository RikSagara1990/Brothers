using UnityEngine;
using Zenject;

public class RecourcesPanel : MonoBehaviour
{

    private InputManager _inputManager;

    [Inject]
    public void Construct(InputManager inputManager)
    {
        _inputManager = inputManager;
        _inputManager.ChangeStateEvent += UpdatePanels;
    }

    public void UpdatePanels(GameState gameState)
    {
        if (gameState == GameState.Game)
        {
            gameObject.SetActive(true);
            return;
        }

        gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        _inputManager.ChangeStateEvent -= UpdatePanels;
    }
}
