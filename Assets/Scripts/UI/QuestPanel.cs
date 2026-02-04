using GoldenBoy.Extension;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class QuestPanel : MonoBehaviour
{
    [SerializeField] private Button _button;
    [SerializeField] private LocalizeText _questText;
    [SerializeField] private Color _questTextComplitedColor;
    [SerializeField] private Color _questTextNormalColor;
    [SerializeField] private Hint _hint;
    [SerializeField] private Button _openQuestsButton;

    private WorldObjectRegistrationManager _wordObjectRegistrationManager;
    private QuestManager _questManager;
    private CameraManager _cameraManager;
    private UIManager _uiManager;

    [Inject]
    public void Construct(WorldObjectRegistrationManager wordObjectRegistrationManager, QuestManager questManager, CameraManager cameraManager, UIManager uiManager)
    {
        _questManager = questManager;
        _wordObjectRegistrationManager = wordObjectRegistrationManager;
        _cameraManager = cameraManager;
        _uiManager = uiManager;
    }

    private void OnEnable()
    {
        _questManager.UpdateFirstQuestEvent += ShowQuest;
        if (_questManager.currentQuests.Count > 0)
            ShowQuest(_questManager.currentQuests[0]);

        _openQuestsButton.SetOnClick(() => _uiManager.QuestsPanel.Show());
    }

    private void OnDisable()
    {
        _questManager.UpdateFirstQuestEvent -= ShowQuest;
    }
    private void ShowQuest(Quest quest)
    {
        if (quest == null)
        {
            _questText.SetUid("");
            return;
        }

        QuestModel questModel = quest.QuestModel;
        _questText.SetUid(questModel.UidText);
        if (quest.IsCompleted())
        {
            _questText.SetColor(_questTextComplitedColor);
        }
        else
        {
            _questText.SetColor(_questTextNormalColor);
        }

        _button.SetOnClick(() =>
        {
            if (quest.IsCompleted() && !quest.IsTakeAward())
                quest.TakeAward();
            else
            {
                foreach (string condition in questModel.Conditions)
                {
                    IPanelObject panelObject = _wordObjectRegistrationManager.GetPanelObject(condition);
                    if (panelObject != null)
                    {
                        _cameraManager.ShowPosition(panelObject.GetPosition());
                        _hint.Show(panelObject);
                    }
                }
            }
        });
    }
}
