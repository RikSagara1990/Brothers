using System;
using Cysharp.Threading.Tasks;
using GooglePlayGames;
using GooglePlayGames.BasicApi;

public class GooglePlayGamesAuthProvider : IAuthProvider
{
    public AuthProviderType ProviderType => AuthProviderType.Google;
    public bool IsAvailable
    {
        get
        {
#if UNITY_ANDROID
            return true;
#else
            return false; 
#endif
        }
    }

    public async UniTask<AuthResult> SignIn()
    {
#if !UNITY_ANDROID
        throw new PlatformNotSupportedException( "Google Play Games authentication is only supported on Android.");
#else
        var tcs = new UniTaskCompletionSource<AuthResult>();

        PlayGamesPlatform.Instance.Authenticate(status =>
        {
            if (status != SignInStatus.Success)
            {
                tcs.TrySetException(
                    new Exception($"Google Play Games authentication failed. Status: {status}"));
                return;
            }

            PlayGamesPlatform.Instance.RequestServerSideAccess(false, serverAuthCode =>
            {
                if (string.IsNullOrEmpty(serverAuthCode))
                {
                    tcs.TrySetException(new Exception("Google Play Games returned an empty server auth code."));
                    return;
                }
                tcs.TrySetResult(new AuthResult
                {
                    Provider = AuthProviderType.Google,
                    IdToken = serverAuthCode
                });
            });
        });
        return await tcs.Task;
#endif
    }
    public UniTask SignOut()
    {
        return UniTask.CompletedTask;
    }
}
