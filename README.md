# Artwork

Artwork is a WPF music toolkit for Windows. Scan & Artwork handles local MP3 tags and covers. YouTube Music matches local files to a selected playlist and requires configured Google credentials. Motherland runs independently of those features.

## Motherland

Open Motherland in the sidebar or start the executable with `--motherland`. The lower pane loads [the community library](https://vk.ru/audios-34035188) in WebView2. Sign in to VK there. Chrome, direct WebView2 and proxied WebView2 use separate sessions.

Use **Import loaded tracks** to capture the rows VK has rendered. Scroll down inside VK and import again to extend the list. Reopen VK and import the top of the default list to pick up recent additions. For the archive, choose **по дате добавления** in VK. The importer treats that view as oldest first and the default as newest first. VK does not display an exact timestamp per row. Manual reordering and gaps between separately loaded ranges can affect chronology. Other sort modes are rejected.

**All tracks** starts with the oldest saved entries. Toggle **Newest first** to reverse. Double-click a loaded, playable row or use the arrows. **Skip** and **Favorite** record the choice locally and advance to the next playable row. **Reset** removes the choice. The app remembers the selected track, not the audio position. Native VK autoplay follows VK’s own order. The app does not download audio, upload favorites or change a remote playlist.

Playback requires a loaded VK row. Disabled tracks remain searchable through the Unavailable filter. Reimport after changing servers to update availability. The importer uses VK audio IDs where visible and an artist/title fallback for disabled rows. Identically named versions can be ambiguous. A change to the VK interface may require updating the page adapter.

## Optional player proxy

Install Happ for Windows from the official WinGet package `Happ.Happ`. Keep the system VPN off. Paste a trusted HTTPS subscription or one VLESS URI into **Link**, choose **Load VLESS**, select a server, then **Connect VK**. The subscription request goes to the provider. Supported formats include plain and base64 VLESS lists and simple Xray JSON profiles. Device-bound, encrypted, multi-hop and provider-specific profiles may not work. Never paste subscription links into tickets or logs.

Artwork starts the Xray executable bundled with Happ, passes one outbound server via standard input and directs the embedded browser through a loopback HTTP proxy. It makes no changes to Windows or Chrome proxy settings. **Direct** stops the player proxy. Leaving the tab also stops it. Server choices are held in memory for the tab session. A server name confirms local startup only. Remote connectivity, rights restrictions and account requirements still apply.

## Build and recovery

Install the .NET 10 SDK on Windows and Microsoft Edge WebView2 Runtime. The framework-dependent build uses the .NET 10 Desktop Runtime. Run these commands from the repository root.

```powershell
dotnet build Artwork.Win -c Release
dotnet run --project Artwork.Tests -c Release
dotnet run --project Artwork.Tests -c Release -- --xray
dotnet publish Artwork.Win -c Release --no-self-contained -o build\Player
```

The optional Xray test uses the local Happ installation and a dummy loopback server. For this installation, preserve the library choices at `C:\Users\alexa\AppData\Local\Artwork\Motherland.json` and keep the application settings at `C:\Users\alexa\AppData\Roaming\Artwork\settings.json` private. Close Artwork before restoring either file. WebView2 session data stays under `C:\Users\alexa\AppData\Local\Artwork`. Sign in again after moving computers. The queue contains metadata only. Back up music separately.

## Licensing

MIT.

## Temporary-file cleanup

Use the shared list at `C:\Users\alexa\source\MyPc\tools\cleanup\cleanup-list.json` and run `C:\Users\alexa\source\MyPc\tools\cleanup\Cleanup.ps1` without parameters. Add only verified disposable absolute paths with `path`, `reason` and `queuedAt` (UTC ISO 8601). Merge under the exclusive `cleanup-list.json.lock` lock (FileShare.None), preserve existing entries, deduplicate paths and save atomically through `cleanup-list.json.tmp`. Do not delete temporary files directly or create local cleanup scripts or lists. Preserve active output, source and build inputs, credentials, recovery data and user files.
