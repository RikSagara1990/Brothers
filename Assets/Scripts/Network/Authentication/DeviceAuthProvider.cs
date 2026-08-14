using Cysharp.Threading.Tasks;
using UnityEngine;

public class DeviceAuthProvider : IAuthProvider
{
    public AuthProviderType ProviderType => AuthProviderType.Device;

    public bool IsAvailable => true;

    public UniTask<AuthResult> SignIn()
    {
        return UniTask.FromResult(new AuthResult
        {
            Provider = AuthProviderType.Device,
            ExternalUserId =  GetDeviceId()
        });
    }

    public UniTask SignOut()
    {
        return UniTask.CompletedTask;
    }

    private string GetDeviceId()
    {
#if UNITY_EDITOR
        // For editor been the same user
        return "UNITY_EDITOR_DEVICE";
#else
        return SystemInfo.deviceUniqueIdentifier;
#endif
    }
}
