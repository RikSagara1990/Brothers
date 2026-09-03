
using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Zenject;

public class AuthManager
{
    private readonly Dictionary<AuthProviderType, IAuthProvider> _providers;
    public event Action<AuthProviderType> OnSignInStarted;
    public event Action<AuthProviderType> OnSignInCompleted;
    public event Action<AuthProviderType, Exception> OnSignInFailed;
    public event Action OnSignOut;
    private readonly ClientManager _clientManager;
    private readonly NakamaAuthService _nakamaAuthService;
    private DataManager _dataManager;


    [Inject]
    public AuthManager(
        List<IAuthProvider> providers,
        ClientManager clientManager,
        NakamaAuthService nakamaAuthService,
        DataManager dataManager)
    {
        _clientManager = clientManager;
        _nakamaAuthService = nakamaAuthService;
        _dataManager = dataManager;

        _providers = new Dictionary<AuthProviderType, IAuthProvider>();

        foreach (var provider in providers)
            _providers[provider.ProviderType] = provider;
    }

    public bool IsAvailable(AuthProviderType providerType)
    {
        return _providers.TryGetValue(providerType, out var provider)
               && provider.IsAvailable;
    }
    public async UniTask SignIn(AuthProviderType providerType)
    {
        if (!_providers.TryGetValue(providerType, out var provider))
            throw new InvalidOperationException($"Provider '{providerType}' is not registered.");

        if (!provider.IsAvailable)
            throw new InvalidOperationException($"Provider '{providerType}' is not available.");

        OnSignInStarted?.Invoke(providerType);

        try
        {
            var authResult = await provider.SignIn();

            var session = await _nakamaAuthService.Authenticate(authResult);

            _clientManager.SetSession(session);
            await _dataManager.LoadFromNakamaAsync();

            OnSignInCompleted?.Invoke(providerType);
        }
        catch (Exception ex)
        {
            OnSignInFailed?.Invoke(providerType, ex);
            throw;
        }
    }

    public async UniTask SignInWithEmail(string email, string password)
    {
        if (!_providers.TryGetValue(AuthProviderType.Email, out var provider)
            || provider is not EmailAuthProvider emailProvider)
            throw new InvalidOperationException("Email provider is not registered.");

        emailProvider.SetCredentials(email, password);
        await SignIn(AuthProviderType.Email);
    }

    public async UniTask SignOut(AuthProviderType providerType)
    {
        if (_providers.TryGetValue(providerType, out var provider))
            await provider.SignOut();

        await _clientManager.Disconnect();

        OnSignOut?.Invoke();
    }

    public IReadOnlyCollection<IAuthProvider> GetProviders()
    {
        return _providers.Values;
    }
}
