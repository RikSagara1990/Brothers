using static GoldenBoy.Extensions;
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
    public PlayerCharacterController CharacterController;
    public bool IsActive => Button.interactable;

    private UIManager _uiManager;

    [Inject]
    public void Construct(UIManager uiManager)
    {
        _uiManager = uiManager;
    }

    public void Initialize(PlayerCharacterController character = null, UnityEngine.Events.UnityAction clickAction = null)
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

        CharacterController = character;
        Icon.sprite = character.CharacterModel.GetIcon;
        SelectedImage.ChangeImageAlpha(0);

        if (Label != null)
            Label.SetUid($"#{character.CharacterModel.GetUidName} {CharacterController.Level} #ShortLevel");

        SetBookmark();

        this.Button.SetOnClick(() =>
        {
            clickAction();
        });
    }

    private void SetBookmark()
    {
        if (CharacterController == null)
        {
            Bookmark.SetActive(false);
            return;
        }

        if (!CharacterController.IsFree)
        {
            Bookmark.SetActive(true);
            if (CharacterController.SquadController != null)
            {
                BookmarkIcon.sprite = _uiManager.GetActionSprite(ActionType.Attack);
            }
            else if (CharacterController.CurrentBuilding != null)
            {
                BookmarkIcon.sprite = _uiManager.GetProfessionSprite(CharacterController.CurrentBuilding.model.GetWorkerProfession);
            }
            else
            {
                ITask task = CharacterController.GetCurrentTask();
                BookmarkIcon.sprite = task.GetIcon();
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
