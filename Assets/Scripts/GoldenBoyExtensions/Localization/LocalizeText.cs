using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using Zenject;

public class LocalizeText : MonoBehaviour
{
    [SerializeField] private string textUid = "";
    [SerializeField] private TextMeshProUGUI textMeshPro;
    [SerializeField] private RectTransform rectTransform;

    private LocalizeManager _localizeManager;
    private bool _isInjected = false;


    [Inject]
    public void Construct(LocalizeManager localizeManager)
    {
        _localizeManager = localizeManager;
        _isInjected = true;
    }

    private void OnEnable()
    {
        if (textMeshPro == null)
            textMeshPro = GetComponent<TextMeshProUGUI>();

        if (_isInjected && _localizeManager != null)
            _localizeManager.m_updateLocalize += UpdateLocalizeText;

        UpdateLocalizeText();
    }

    private void OnDisable()
    {
        if (_isInjected && _localizeManager != null)
            _localizeManager.m_updateLocalize -= UpdateLocalizeText;
    }

    private void UpdateLocalizeText()
    {
        if (!_isInjected || _localizeManager == null || textMeshPro == null)
            return;

        if (textUid.Contains("#"))
            textMeshPro.text = Regex.Replace(textUid, @"#\w+", match =>
            {
                string uid = match.Value.TrimStart('#');
                return _localizeManager.GetLocalizeText(uid);
            });
        else
            textMeshPro.text = _localizeManager.GetLocalizeText(textUid);
        textMeshPro.ForceMeshUpdate();
    }

    /// <summary>
    /// can take text with textUid start from # - #hello #world !
    /// </summary>
    /// <param name="textWithUid"></param>
    public void SetUid(string textWithUid)
    {
        textUid = textWithUid;
        if (_isInjected)
            UpdateLocalizeText();
    }

    public float GetPreferredHeight()
    {
        return Mathf.Ceil(textMeshPro.preferredHeight);
    }

    public float GetPreferredWeight()
    {
        return Mathf.Ceil(textMeshPro.preferredWidth);
    }

    public void SetColor(Color color)
    {
        textMeshPro.color = color;
    }

    public void SetPreferredSize()
    {
        Vector2 preferredSize = new Vector2(GetPreferredWeight(), GetPreferredHeight());
        rectTransform.sizeDelta = preferredSize;
    }

    public TextMeshProUGUI GetTextMeshPro()
    {
        return textMeshPro;
    } 
}
