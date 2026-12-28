using System.IO;

namespace Artwork.Win.Services;

internal static class AppPaths
{
    public static readonly string Root = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Artwork");
    public static readonly string Settings = Path.Combine(Root, "settings.json");
    public static readonly string ProxyProfile = Path.Combine(Root, "Player.dpapi");
    public static readonly string VkBrowser = Path.Combine(Root, "VKProxyProfile");
    public static readonly string YouTubeBrowser = Path.Combine(Root, "YouTubePreview");
    public static readonly string VkQueue = Path.Combine(Root, "MotherlandBest.json");
    public static readonly string Thumbnails = Path.Combine(Root, "MotherlandCovers.json");
    public static readonly string Catalog = Path.Combine(Root, "Motherland.sqlite");
}
