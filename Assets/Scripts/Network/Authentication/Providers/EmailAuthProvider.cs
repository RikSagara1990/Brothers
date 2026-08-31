using System;
using Cysharp.Threading.Tasks;

public class EmailAuthProvider : IAuthProvider
{
    public AuthProviderType ProviderType => AuthProviderType.Email;
    public bool IsAvailable => true;

    private string _email;
    private string _password;

    public void SetCredentials(string email, string password)
    {
        _email = email?.Trim();
        _password = password;
    }

    public UniTask<AuthResult> SignIn()
    {
        if (string.IsNullOrWhiteSpace(_email) || string.IsNullOrEmpty(_password))
            throw new InvalidOperationException("Email and password are required.");

        return UniTask.FromResult(new AuthResult
        {
            Provider = AuthProviderType.Email,
            Email = _email,
            Password = _password
        });
    }

    public UniTask SignOut()
    {
        _email = null;
        _password = null;
        return UniTask.CompletedTask;
    }
}
