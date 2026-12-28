using System.IO;
using System.Security.Cryptography;
using System.Text;
using Artwork.Core.Services;

namespace Artwork.Win.Services;

internal static class PlayerProfile
{
    public static void Remember(PlayerServer? server)
    {
        var data = Encoding.UTF8.GetBytes(server?.SaveProfile() ?? "");
        var payload = ProtectedData.Protect(data, null, DataProtectionScope.CurrentUser);
        Directory.CreateDirectory(AppPaths.Root);
        File.WriteAllBytes(AppPaths.ProxyProfile + ".tmp", payload);
        File.Move(AppPaths.ProxyProfile + ".tmp", AppPaths.ProxyProfile, true);
    }

    public static PlayerServer? Restore()
    {
        if (!File.Exists(AppPaths.ProxyProfile)) return null;
        var bytes = ProtectedData.Unprotect(File.ReadAllBytes(AppPaths.ProxyProfile), null, DataProtectionScope.CurrentUser);
        return bytes.Length == 0 ? null : PlayerServer.RestoreProfile(Encoding.UTF8.GetString(bytes));
    }
}
