using System.Security.Cryptography;
using System.Text;

namespace WordFlow.Services;

public sealed class ProtectedSecretService
{
    public string Protect(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "";
        }

        var bytes = Encoding.UTF8.GetBytes(value);
        var protectedBytes = ProtectedData.Protect(bytes, null, DataProtectionScope.CurrentUser);
        return Convert.ToBase64String(protectedBytes);
    }

    public string Unprotect(string protectedValue)
    {
        if (string.IsNullOrWhiteSpace(protectedValue))
        {
            return "";
        }

        try
        {
            var bytes = Convert.FromBase64String(protectedValue);
            var unprotectedBytes = ProtectedData.Unprotect(bytes, null, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(unprotectedBytes);
        }
        catch
        {
            return "";
        }
    }
}
