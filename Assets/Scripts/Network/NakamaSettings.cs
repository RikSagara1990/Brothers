using UnityEngine;

[CreateAssetMenu(fileName = "New NakamaSettings", menuName = "ScriptableObject/ServerSettings")]
public class NakamaSettings : ScriptableObject
{
    public const string PathToResources = "ServerSettings";
    [SerializeField] private string _serverAddress = "127.0.0.1";
    [SerializeField] private int _port = 7350;
    [SerializeField] private string _serverKey = "defaultkey";
    [SerializeField] private bool _useSSL = false;

    public string ServerAddress => _serverAddress;
    public int Port => _port;
    public string ServerKey => _serverKey;
    public bool UseSSL => _useSSL;
}
