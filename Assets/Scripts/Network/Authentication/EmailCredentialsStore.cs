using System;
using System.IO;
using UnityEngine;

public static class EmailCredentialsStore
{
    private const string FileName = "email_login.json";

    public static void Save(string email, string password)
    {
        var data = new EmailCredentials
        {
            Email = email,
            Password = password
        };
        File.WriteAllText(FilePath(), JsonUtility.ToJson(data));
    }

    public static bool TryLoad(out string email, out string password)
    {
        email = null;
        password = null;
        var path = FilePath();
        if (!File.Exists(path))
            return false;

        try
        {
            var data = JsonUtility.FromJson<EmailCredentials>(File.ReadAllText(path));
            if (data == null || string.IsNullOrWhiteSpace(data.Email) || string.IsNullOrEmpty(data.Password))
                return false;

            email = data.Email;
            password = data.Password;
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public static void Clear()
    {
        var path = FilePath();
        if (File.Exists(path))
            File.Delete(path);
    }

    private static string FilePath()
    {
        return Path.Combine(Application.persistentDataPath, FileName);
    }

    [Serializable]
    private class EmailCredentials
    {
        public string Email;
        public string Password;
    }
}
