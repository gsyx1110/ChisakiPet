using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace ChisakiPet.App.Infrastructure;

public sealed class DeepSeekApiKeyStore
{
    private readonly string _path = Path.Combine(AppPaths.SettingsDirectory, "deepseek-api-key.bin");

    public bool HasKey => File.Exists(_path);

    public void Save(string apiKey)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return;
        }

        Directory.CreateDirectory(AppPaths.SettingsDirectory);
        var plaintext = Encoding.UTF8.GetBytes(apiKey.Trim());
        var protectedBytes = ProtectedData.Protect(plaintext, null, DataProtectionScope.CurrentUser);
        File.WriteAllBytes(_path, protectedBytes);
        CryptographicOperations.ZeroMemory(plaintext);
    }

    public string? Load()
    {
        if (!File.Exists(_path))
        {
            return null;
        }

        var protectedBytes = File.ReadAllBytes(_path);
        var plaintext = ProtectedData.Unprotect(protectedBytes, null, DataProtectionScope.CurrentUser);
        try
        {
            return Encoding.UTF8.GetString(plaintext);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plaintext);
        }
    }
}
