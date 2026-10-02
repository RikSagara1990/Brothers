using static GoldenBoy.Extensions;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Cysharp.Threading.Tasks;
using DG.Tweening;

public class CharacterLinePanel : MonoBehaviour
{
    public Image Icon;
    public RectTransform Root;
    public GameObject EnemyIconGm;
    public Slider HpSlider;
    public TextMeshProUGUI LvText;
    public Button Button;
    public GameObject TargetIconGm;
    public CharacterBaseController CharacterController;
    public RectTransform RectTransform;

    public void Initialize(CharacterBaseController character = null, UnityEngine.Events.UnityAction clickAction = null)
    {
        gameObject.SetActive(character != null);
        if (character == null)
            return;

        CharacterController = character;
        Icon.sprite = character.CharacterModel.GetIcon;
        EnemyIconGm.SetActive(!character.IsPlayerCharacter);
        LvText.text = character.Level.ToString();
        CharacterController.ChangeHealthEvent += (hp) => UpdateHpSlider();
        UpdateHpSlider();
        SetActiveTargetMark(false);

        this.Button.SetOnClick(() =>
        {
            clickAction();
        });
    }

    public async UniTask Hide()
    {
        Root.DOLocalMove(new Vector3(0f, 250f, 0f), 0.5f);
        await UniTask.WaitForSeconds(0.5f);
    }

    public async UniTask Show()
    {
        RectTransform.sizeDelta = Root.sizeDelta;
        Root.DOLocalMove(new Vector3(0f, 0f, 0f), 0.5f);
        await UniTask.WaitForSeconds(0.5f);
    }

    public void SetActiveTargetMark(bool active)
    {
        TargetIconGm.SetActive(active);
    }

    public void OnDisable()
    {
        if (CharacterController == null)
            return;
            
        CharacterController.ChangeHealthEvent -= (hp) => UpdateHpSlider();
        CharacterController = null;
    }

    public void UpdateHpSlider()
    {
        HpSlider.value = 1f - ((float)CharacterController.GetHp / (float)CharacterController.GetMaxHp);
    }
}
