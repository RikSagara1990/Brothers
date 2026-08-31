using System;
using Cysharp.Threading.Tasks;
using Nakama;
using Zenject;

public class NakamaAuthService
{
    private readonly ClientManager _clientManager;

    [Inject]
    public NakamaAuthService(ClientManager clientManager)
    {
        _clientManager = clientManager;
    }

    public async UniTask<ISession> Authenticate(AuthResult authResult, bool create = true)
    {
        if (authResult == null)
            throw new ArgumentNullException(nameof(authResult));


        return authResult.Provider switch
        {
            AuthProviderType.Google =>
                await _clientManager.Client.AuthenticateGoogleAsync(token: authResult.IdToken, create: create),

            AuthProviderType.Email =>
                await _clientManager.Client.AuthenticateEmailAsync(
                    email: authResult.Email,
                    password: authResult.Password,
                    create: create),

            AuthProviderType.Device =>
                await _clientManager.Client.AuthenticateDeviceAsync(id: authResult.ExternalUserId, create: create),

            AuthProviderType.Apple =>
            await _clientManager.Client.AuthenticateAppleAsync(token: authResult.IdToken, create: create),

            AuthProviderType.Yandex =>
            throw new NotImplementedException(
                "Yandex authentication will be implemented via Custom Authentication."),

            _ =>
                throw new NotSupportedException(
                    $"Authentication provider '{authResult.Provider}' is not supported.")
        };
    }

    public async UniTask Link(AuthResult authResult)
    {
        if (_clientManager.Session == null)
            throw new InvalidOperationException("No active Nakama session.");

        switch (authResult.Provider)
        {
            case AuthProviderType.Google:
                await _clientManager.Client.LinkGoogleAsync(
                    _clientManager.Session,
                    authResult.IdToken);
                break;

            case AuthProviderType.Email:
                await _clientManager.Client.LinkEmailAsync(
                    _clientManager.Session,
                    authResult.Email,
                    authResult.Password);
                break;

            case AuthProviderType.Apple:
                await _clientManager.Client.LinkAppleAsync(
                    _clientManager.Session,
                    authResult.IdToken);
                break;

            case AuthProviderType.Device:
                await _clientManager.Client.LinkDeviceAsync(
                    _clientManager.Session,
                    authResult.ExternalUserId);
                break;

            case AuthProviderType.Yandex:
                throw new NotImplementedException(
                    "Yandex linking will use a custom RPC.");

            default:
                throw new NotSupportedException(
                    $"Link for provider '{authResult.Provider}' is not supported.");
        }
    }

    public async UniTask Unlink(AuthProviderType provider, string externalId = null, string password = null)
    {
        if (_clientManager.Session == null)
            throw new InvalidOperationException("No active Nakama session.");

        switch (provider)
        {
            case AuthProviderType.Google:
                await _clientManager.Client.UnlinkGoogleAsync(_clientManager.Session, null);
                break;

            case AuthProviderType.Email:
                await _clientManager.Client.UnlinkEmailAsync(
                    _clientManager.Session,
                    externalId,
                    password);
                break;

            case AuthProviderType.Apple:
                await _clientManager.Client.UnlinkAppleAsync(_clientManager.Session, null);
                break;

            case AuthProviderType.Device:
                await _clientManager.Client.UnlinkDeviceAsync(
                    _clientManager.Session,
                    externalId);
                break;

            case AuthProviderType.Yandex:
                throw new NotImplementedException(
                    "Yandex unlink will use a custom RPC.");

            default:
                throw new NotSupportedException(
                    $"Unlink for provider '{provider}' is not supported.");
        }
    }
}
