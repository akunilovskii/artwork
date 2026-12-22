using System.IO;
using System.Security.Cryptography;
using System.Text;
using Artwork.Core.Services;

namespace Artwork.Win.Services;

internal static class PlayerProfile
{
    private static readonly string Location = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Artwork", "Player.dpapi");

    public static void Remember(PlayerServer? server)
    {
        var data = Encoding.UTF8.GetBytes(server?.ExportConfiguration() ?? "");
        var payload = ProtectedData.Protect(data, null, DataProtectionScope.CurrentUser);
        Directory.CreateDirectory(Path.GetDirectoryName(Location)!);
        File.WriteAllBytes(Location + ".tmp", payload);
        File.Move(Location + ".tmp", Location, true);
    }

    public static PlayerServer? Restore()
    {
        if (!File.Exists(Location)) return null;
        var bytes = ProtectedData.Unprotect(File.ReadAllBytes(Location), null, DataProtectionScope.CurrentUser);
        return bytes.Length == 0 ? null : new PlayerServer("Сохранённый сервер", Encoding.UTF8.GetString(bytes));
    }
}
