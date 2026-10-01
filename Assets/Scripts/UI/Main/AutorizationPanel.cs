using GoldenBoy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class AutorizationPanel : MonoBehaviour
{
    [Header("Buttons panel")]
    [SerializeField] GameObject _buttonsPanel;
    [SerializeField] Button _googleButton;
    [SerializeField] Button _emailButton;
    [Header("Email panel")]
    [SerializeField] GameObject _emailPanel;
    [SerializeField] TMP_InputField _emailInput;
    [SerializeField] TMP_InputField _passwordInput;
    [SerializeField] Button _enterInEmail;
    [SerializeField] Button _closeEmailPanelButton;
    [SerializeField] Toggle _rememberToggle;
    public bool IsAutorizated = false;
    private ClientManager _clientManager;
    private AuthManager _authManager;

    [Inject]
    public void Construct(ClientManager clientManager, AuthManager authManager)
    {
        _clientManager = clientManager;
        _authManager = authManager;
        //RestoreSession();
    }

    public void Show()
    {
        gameObject.SetActive(true);
        LoadRememberedCredentials();
        _googleButton.SetOnClick(() => SingIn(AuthProviderType.Google));
        _emailButton.SetOnClick(() =>
        {
            _buttonsPanel.SetActive(false);
            _emailPanel.SetActive(true);
        });
        _closeEmailPanelButton.SetOnClick(() =>
        {
            _emailPanel.SetActive(false);
            _buttonsPanel.SetActive(true);
        });
        _enterInEmail.SetOnClick(SignInEmail);
    }


    private async void SingIn(AuthProviderType type)
    {
        Close();
        await _authManager.SignIn(type);
        IsAutorizated = true;
    }

    private async void SignInEmail()
    {
        var email = _emailInput != null ? _emailInput.text : null;
        var password = _passwordInput != null ? _passwordInput.text : null;

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
        {
            Debug.LogWarning("[EmailAuth] Email and password are required.");
            return;
        }

        try
        {
            Close();
            await _authManager.SignInWithEmail(email, password);
            RememberCredentials(email, password);
            IsAutorizated = true;
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[EmailAuth] {ex.Message}");
            Show();
        }
    }

    private void Close()
    {
        gameObject.SetActive(false);
    }

    private void LoadRememberedCredentials()
    {
        if (!EmailCredentialsStore.TryLoad(out var email, out var password))
            return;

        if (_emailInput != null)
            _emailInput.text = email;
        if (_passwordInput != null)
            _passwordInput.text = password;
        if (_rememberToggle != null)
            _rememberToggle.isOn = true;
    }

    private void RememberCredentials(string email, string password)
    {
        if (_rememberToggle != null && _rememberToggle.isOn)
            EmailCredentialsStore.Save(email, password);
        else
            EmailCredentialsStore.Clear();
    }

    // public async void LoginWithGoogle()
    // {
    //     try
    //     {
    //         // 1. Получаем ID-токен от Google
    //         string googleIdToken = await GetGoogleIdToken();

    //         if (string.IsNullOrEmpty(googleIdToken))
    //         {
    //             ShowStatus("Ошибка получения токена Google", true);
    //             OnLoginFailed?.Invoke("Не удалось получить токен Google");
    //             return;
    //         }

    //         ShowStatus("Токен получен, вход на сервер...");

    //         // 2. Авторизация через Nakama с Google токеном
    //         var session = await _clientManager.Client.AuthenticateGoogleAsync(googleIdToken);

    //         // 3. Сохраняем сессию
    //         _clientManager.SetSession(session);
    //         SaveSession(session);

    //         // 4. Подключаем сокет (опционально)
    //         await _clientManager.ConnectSocket();

    //         ShowStatus($"Добро пожаловать! UserId: {session.UserId}", false);
    //         OnLoginSuccess?.Invoke(session.UserId);

    //         // Скрываем панель входа (если есть)
    //         if (loginPanel != null)
    //             loginPanel.SetActive(false);
    //     }
    //     catch (ApiResponseException apiEx)
    //     {
    //         Debug.LogError($"[GoogleAuth] Ошибка Nakama: {apiEx.StatusCode} - {apiEx.Message}");
    //         ShowStatus($"Ошибка сервера: {apiEx.Message}", true);
    //         OnLoginFailed?.Invoke(apiEx.Message);
    //     }
    //     catch (Exception ex)
    //     {
    //         Debug.LogError($"[GoogleAuth] Общая ошибка: {ex.Message}");
    //         ShowStatus($"Ошибка: {ex.Message}", true);
    //         OnLoginFailed?.Invoke(ex.Message);
    //     }
    // }

    // private async UniTask<string> GetGoogleIdToken()
    // {
    //     var tcs = new TaskCompletionSource<string>();

    //     // Настройка Google Sign-In
    //     GoogleSignIn.Configuration = new GoogleSignInConfiguration
    //     {
    //         RequestIdToken = true,
    //         RequestEmail = true,
    //         RequestProfile = true,
    //         WebClientId = googleWebClientId // Должен быть Web Client ID, а не Android/iOS
    //     };

    //     // Запуск авторизации
    //     GoogleSignIn.DefaultInstance.SignIn().ContinueWith(task =>
    //     {
    //         if (task.IsFaulted)
    //         {
    //             tcs.SetException(task.Exception);
    //             return;
    //         }

    //         if (task.IsCanceled)
    //         {
    //             tcs.SetCanceled();
    //             return;
    //         }

    //         var result = task.Result;
    //         if (result != null && !string.IsNullOrEmpty(result.IdToken))
    //         {
    //             tcs.SetResult(result.IdToken);
    //             Debug.Log($"[GoogleAuth] Токен получен. Email: {result.Email}");
    //         }
    //         else
    //         {
    //             tcs.SetResult(null);
    //         }
    //     });

    //     return await tcs.Task;
    // }

    // private void SaveSession(ISession session)
    // {
    //     if (session == null) return;

    //     PlayerPrefs.SetString("nakama.authToken", session.AuthToken);
    //     PlayerPrefs.SetString("nakama.refreshToken", session.RefreshToken);
    //     PlayerPrefs.SetString("nakama.userId", session.UserId);
    //     PlayerPrefs.Save();
    // }

    // private async void RestoreSession()
    // {
    //     var authToken = PlayerPrefs.GetString("nakama.authToken", null);
    //     var refreshToken = PlayerPrefs.GetString("nakama.refreshToken", null);

    //     if (string.IsNullOrEmpty(authToken) || string.IsNullOrEmpty(refreshToken))
    //     {
    //         // Нет сохраненной сессии — показываем панель входа
    //         if (loginPanel != null)
    //             loginPanel.SetActive(true);
    //         return;
    //     }

    //     try
    //     {
    //         var session = Session.Restore(authToken, refreshToken);
    //         if (session == null || session.IsExpired)
    //         {
    //             // Сессия истекла — пробуем обновить
    //             session = await nakamaManager.Client.SessionRefreshAsync(session);
    //         }

    //         nakamaManager.SetSession(session);
    //         SaveSession(session);
    //         await nakamaManager.ConnectSocket();

    //         // Скрываем панель входа
    //         if (loginPanel != null)
    //             loginPanel.SetActive(false);

    //         OnLoginSuccess?.Invoke(session.UserId);
    //         Debug.Log("[GoogleAuth] Сессия успешно восстановлена");
    //     }
    //     catch (Exception ex)
    //     {
    //         Debug.LogWarning($"[GoogleAuth] Не удалось восстановить сессию: {ex.Message}");
    //         // Показываем панель входа
    //         if (loginPanel != null)
    //             loginPanel.SetActive(true);
    //     }
    // }

    // private void ShowStatus(string message, bool isError = false)
    // {
    //     Debug.Log($"[GoogleAuth] {(isError ? "❌" : "✅")} {message}");
    //     if (statusText != null)
    //     {
    //         statusText.text = message;
    //         statusText.color = isError ? Color.red : Color.green;
    //     }
    // }
}
