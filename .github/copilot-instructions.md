# Artwork

Read the project README for setup, test commands and recovery limits.

- Target .NET 10 and Windows. Keep the WPF shell, XAML views and view models in Artwork.Win. Keep metadata, matching, playlist and proxy logic in Artwork.Core.
- Use the existing CommunityToolkit.Mvvm commands and dependency injection. Share WPF styles across skins and keep presentation changes out of the playback queue.
- Run Artwork.Tests as a console application. Use synthetic inputs and fake HTTP responses for automated tests. The optional music and Xray checks require a configured Windows machine.
- Keep music files, account data, WebView2 profiles and VPN credentials local. Never include them in commits or build artifacts.
- Verify layout changes in both Эфир and Фонотека on Windows.
