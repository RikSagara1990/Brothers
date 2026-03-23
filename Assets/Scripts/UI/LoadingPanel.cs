using System;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class LoadingPanel : MonoBehaviour
{
    [SerializeField] Image _progressIcon;
    private UIManager _uiManager;

    [Inject]
    public void Construct(UIManager uiManager)
    {
        _uiManager = uiManager;
    }

    public void Show(Action<float> onProgress, Action<string> onComplete)
    {
        gameObject.SetActive(true);
        _uiManager.SetOpenedPanel(transform);
        _progressIcon.fillAmount = 0f;

        onProgress += UpdateProgress;
        onComplete += _ => Close();
    }

    private void UpdateProgress(float progress)
    {
        _progressIcon.fillAmount = progress;
    }

    private void Close()
    {
        gameObject.SetActive(false);
        _uiManager.ClosePanel(transform);
    }
}
