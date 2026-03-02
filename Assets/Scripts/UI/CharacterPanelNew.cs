using GoldenBoy.Extension;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class CharacterPanelNew : MonoBehaviour
{
    public Image Icon;
    public Image SelectedImage;
    public GameObject Bookmark;
    public Image BookmarkIcon;
    public Button Button;
    public LocalizeText Label;
    public RectTransform RectTransform;
    public CharacterBaseController CharacterBaseController;
    public bool IsActive => Button.interactable;

    private UIManager _uiManager;

    [Inject]
    public void Construct(UIManager uiManager)
    {
        _uiManager = uiManager;
    }

    public void Initialize(CharacterBaseController character = null, UnityEngine.Events.UnityAction clickAction = null)
    {
        if (character == null)
        {
            Hide();
            return;
        }
        else
        {
            Show();
        }

        CharacterBaseController = character;
        Icon.sprite = character.CharacterModel.GetIcon;
        SelectedImage.ChangeImageAlpha(0);

        if (character.TypeBySquadTurn == TypeBySquadTurn.Hero && character is HeroController heroController)
        {
            Label.SetUid($"#{character.CharacterModel.GetUidName} {heroController.Level} #ShortLevel");
            if (heroController.squadController == null)
            {
                Bookmark.SetActive(false);
            }
            else
            {
                Bookmark.SetActive(true);
                BookmarkIcon.sprite = _uiManager.GetActionSprite(ActionType.Attack);
            }
        }
        else
        {
            Label.SetUid(character.CharacterModel.GetUidName);
            if (character.TypeBySquadTurn == TypeBySquadTurn.Worker && character is WorkerController workerController)
            {
                if (workerController.CurrentBuilding != null)
                {
                    Bookmark.SetActive(true);
                    BookmarkIcon.sprite = _uiManager.GetProfessionSprite(workerController.CurrentBuilding.model.GetWorkerProfession);
                }
                else
                {
                    Bookmark.SetActive(false);
                }
            }
            else
            {
                Bookmark.SetActive(false);
            }
        }


        this.Button.SetOnClick(() =>
        {
            clickAction();
        });
    }

    public void Hide()
    {
        foreach (Transform child in transform)
            child.gameObject.SetActive(false);
        Button.interactable = false;
    }

    public void Show()
    {
        foreach (Transform child in transform)
            child.gameObject.SetActive(true);
        Button.interactable = true;
    }
}
