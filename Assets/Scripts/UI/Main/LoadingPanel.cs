using System;
using GoldenBoy.FileLogger;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class LoadingPanel : MonoBehaviour
{
    [SerializeField] Image _progressIcon;
    [SerializeField] TextMeshProUGUI _log;
    private UIManager _uiManager;
    private LoadSceneManager _loadSceneManager;

    [Inject]
    public void Construct(UIManager uiManager, LoadSceneManager loadSceneManager)
    {
        _uiManager = uiManager;
        _loadSceneManager = loadSceneManager;
    }

    public void Show()
    {
        gameObject.SetActive(true);
        _uiManager.SetOpenedPanel(transform);
        _progressIcon.fillAmount = 0f;

        _loadSceneManager.OnLoadingProgress += UpdateProgress;
        FileLogger.LastLog += ShowLog;
        _loadSceneManager.OnLoadingComplete += _ => Close();
    }

    private void UpdateProgress(float progress)
    {
        _progressIcon.fillAmount = progress;
    }

    private void ShowLog(string log)
    {
        _log.text = log;
    }

    private void Close()
    {
        gameObject.SetActive(false);
        _uiManager.ClosePanel(transform);

        _loadSceneManager.OnLoadingProgress -= UpdateProgress;
        FileLogger.LastLog -= ShowLog;
        _loadSceneManager.OnLoadingComplete -= _ => Close();
    }
}
