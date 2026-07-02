using System.Security.Cryptography;
using System.Text;

namespace CsvMailSender.Utils;

public static class DpapiUtil
{
    public static string Protect(string plainText)
    {
        if (string.IsNullOrWhiteSpace(plainText))
        {
            return string.Empty;
        }

        var bytes = Encoding.UTF8.GetBytes(plainText);
        var protectedBytes = ProtectedData.Protect(bytes, null, DataProtectionScope.CurrentUser);
        return Convert.ToBase64String(protectedBytes);
    }

    public static string Unprotect(string cipherText)
    {
        if (string.IsNullOrWhiteSpace(cipherText))
        {
            return string.Empty;
        }

        var bytes = Convert.FromBase64String(cipherText);
        var unprotectedBytes = ProtectedData.Unprotect(bytes, null, DataProtectionScope.CurrentUser);
        return Encoding.UTF8.GetString(unprotectedBytes);
    }

    public static bool TryUnprotect(string cipherText, out string plainText)
    {
        try
        {
            plainText = Unprotect(cipherText);
            return true;
        }
        catch
        {
            plainText = string.Empty;
            return false;
        }
    }
}
