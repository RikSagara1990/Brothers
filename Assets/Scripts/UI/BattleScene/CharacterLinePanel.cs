using static GoldenBoy.Extensions;
using UnityEngine;
using UnityEngine.UI;

public class CharacterLinePanel : MonoBehaviour
{
    public Image Icon;
    public Image SelectedImage;
    public GameObject Bookmark;
    public Image BookmarkIcon;
    public Image FrameIcon;
    public Slider Slider;
    public Button Button;
    public LocalizeText Label;
    public CharacterBaseController CharacterController;
    public bool IsActive => Button.interactable;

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

        CharacterController = character;
        Icon.sprite = character.CharacterModel.GetIcon;
        SelectedImage.ChangeImageAlpha(0);

        if (Label != null)
            Label.SetUid($"#{character.CharacterModel.GetUidName} {CharacterController.Level} #ShortLevel");

        SetBookmark();
        SetHighlight(0, Color.white);
        UpdateHpSlider(); CharacterController.ChangeHealthEvent += (hp) => UpdateHpSlider();

        this.Button.SetOnClick(() =>
        {
            clickAction();
        });
    }
    public void SetHighlight(float intensive, Color color)
    {
        if (SelectedImage.color != color)
            SelectedImage.color = color;

        SelectedImage.ChangeImageAlpha(intensive);
    }

    public void SetHighlight(float intensive)
    {
        SelectedImage.ChangeImageAlpha(intensive);
    }

    public void OnDestroy()
    {
        CharacterController.ChangeHealthEvent -= (hp) => UpdateHpSlider();
        CharacterController = null;
    }

    public void UpdateHpSlider()
    {
        Slider.value = CharacterController.GetHp / CharacterController.GetMaxHp;
    }

    private void SetBookmark()
    {
        if (CharacterController == null || !CharacterController.IsPlayerCharacter)
        {
            Bookmark.SetActive(false);
            return;
        }
        else
        {
            Bookmark.SetActive(true);
            BookmarkIcon.enabled = false;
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
        Button.interactable = true;
    }
}
