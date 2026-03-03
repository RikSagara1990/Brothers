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
            Label.SetUid($"#{character.CharacterModel.GetUidName} {heroController.Level} #ShortLevel");
        else
            Label.SetUid(character.CharacterModel.GetUidName);

        SetBookmark();


        this.Button.SetOnClick(() =>
        {
            clickAction();
        });
    }

    private void SetBookmark()
    {
        if (CharacterBaseController == null)
        {
            Bookmark.SetActive(false);
            return;
        }

        if (CharacterBaseController.TypeBySquadTurn == TypeBySquadTurn.Hero && CharacterBaseController is HeroController heroController)
        {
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
        else if (CharacterBaseController.TypeBySquadTurn == TypeBySquadTurn.Worker && CharacterBaseController is WorkerController workerController)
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
        SetBookmark();
        Button.interactable = true;
    }
}
