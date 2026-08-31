using Cysharp.Threading.Tasks;
using GoldenBoy.FileLogger;
using Nakama;
using Zenject;

public class ClientManager
{
    private NakamaSettings _serverSettings;

    public IClient Client { get; private set; }
    public ISession Session { get; private set; }
    public bool IsConnected => Session != null && !Session.IsExpired;

    //public ISocket Socket { get; private set; }
    //public bool IsSocketConnected => Socket != null && Socket.IsConnected;

    [Inject]
    public void Construct(NakamaSettings serverSettings)
    {
        _serverSettings = serverSettings;
        InitializeClient();
    }
    private void InitializeClient()
    {
        string scheme = _serverSettings.UseSSL ? "https" : "http";
        Client = new Client(
            scheme,
            _serverSettings.ServerAddress,
            _serverSettings.Port,
            _serverSettings.ServerKey,
            UnityWebRequestAdapter.Instance);

        Client.Timeout = 30;
#if UNITY_EDITOR
        Client.Logger = new UnityLogger();
#endif
        FileLogger.Log($"[Nakama] Client created. Address: {scheme}://{_serverSettings.ServerAddress}:{_serverSettings.Port}");
        PingHealthcheck(scheme).Forget();
    }

    private async UniTaskVoid PingHealthcheck(string scheme)
    {
        var url = $"{scheme}://{_serverSettings.ServerAddress}:{_serverSettings.Port}/healthcheck";
        using var request = UnityEngine.Networking.UnityWebRequest.Get(url);
        request.timeout = 10;
        request.useHttpContinue = false;
        await request.SendWebRequest();
        FileLogger.Log(
            $"[Nakama] Healthcheck {url} result={request.result} code={request.responseCode} error={request.error}");
    }

    public void SetSession(ISession session)
    {
        Session = session;
        FileLogger.Log($"[Nakama] Сессия установлена. UserId: {session.UserId}");
    }

    // public async UniTask<bool> ConnectSocket(bool useMainThread = true)
    // {
    //     if (Session == null)
    //     {
    //         FileLogger.LogError("[Nakama] You can't connect socket without active session!");
    //         return false;
    //     }

    //     if (IsSocketConnected)
    //     {
    //         FileLogger.Log("[Nakama] Socket is already connected");
    //         return true;
    //     }

    //     try
    //     {
    //         Socket = Client.NewSocket(useMainThread);
    //         await Socket.ConnectAsync(Session);
    //         FileLogger.Log("[Nakama] Socket connected");
    //         return true;
    //     }
    //     catch (Exception ex)
    //     {
    //         FileLogger.LogError($"[Nakama] Sockect connection error: {ex.Message}");
    //         return false;
    //     }
    // }

    // public async UniTask DisconnectSocket()
    // {
    //     if (Socket != null && Socket.IsConnected)
    //     {
    //         await Socket.CloseAsync();
    //         Socket = null;
    //         FileLogger.Log("[Nakama] Socket disconected");
    //     }
    // }

    public async UniTask Disconnect()
    {
        //await DisconnectSocket();

        if (Session != null)
        {
            await Client.SessionLogoutAsync(Session);
            Session = null;
        }

        FileLogger.Log("[Nakama] Server disconected");
    }
}
