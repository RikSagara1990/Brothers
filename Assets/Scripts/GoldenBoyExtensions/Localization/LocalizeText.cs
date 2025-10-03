using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using Zenject;

public class LocalizeText : MonoBehaviour
{
    [SerializeField] private string textUid = "";
    [SerializeField] private TextMeshProUGUI textMeshPro;

    private LocalizeManager _localizeManager;
    
    
    [Inject]
    public void Construct(LocalizeManager localizeManager)
    {
        _localizeManager = localizeManager;
    }

    private void OnEnable()
    {
        if (textMeshPro == null)
            textMeshPro = GetComponent<TextMeshProUGUI>();

        if (_localizeManager != null)
            _localizeManager.m_updateLocalize += UpdateLocalizeText;

        UpdateLocalizeText();
    }

    private void OnDisable()
    {
        if (_localizeManager != null)
            _localizeManager.m_updateLocalize -= UpdateLocalizeText;
    }

    private void UpdateLocalizeText()
    {
        if (textUid.Contains("#"))
            textMeshPro.text = Regex.Replace(textUid, @"#\w+", match =>
            {
                string uid = match.Value.TrimStart('#'); 
                return _localizeManager.GetLocalizeText(uid);
            });
        else
            textMeshPro.text = _localizeManager.GetLocalizeText(textUid);
    }
    
    /// <summary>
    /// can take text with textUid start from # - #hello #world !
    /// </summary>
    /// <param name="textWithUid"></param>
    public void SetUid(string textWithUid) 
    {
        textUid = textWithUid;
        UpdateLocalizeText();
    }
}
