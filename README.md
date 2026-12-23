# Artwork

Artwork is a WPF music toolkit for Windows. Scan & Artwork handles local MP3 tags and covers. YouTube Music matches local files to a selected playlist and requires configured Google credentials. Motherland runs independently of those features.

## Browsing music

**Медиатека** lists MP3 and M4A files directly inside the configured music folder. It reads tags, embedded covers and duration on a worker thread. On entry or refresh, unchanged files reuse their metadata by path, size and modification time. The filename pattern and optional MP3 checks are in **Настройки**. **Проверить MP3** inspects the folder without writing, then offers to fill tags and missing covers only for the reviewed files. **YouTube Music** lists the selected playlist in service order, including video titles and channels. Choose a playlist or refresh to reload its tracks. **Синхронизация** opens the existing matching and upload controls. Set the shared folder only in **Настройки**. The synchronization panel shows its path and checks that the directory can be read when opened or refreshed. Matching reads only MP3 files directly in that folder. Both lists support search. Selecting a row in these browsers does not replace the current VK track.

Once Motherland is opened, only the content beside the player changes during navigation. The player stays on the right in **Эфир** and along the bottom in **Фонотека**. The track range appears beside the playlist title. Visited sections retain their view state during the session. The settings form is centered and constrained to 840 logical pixels.

## YouTube Music

Use **Настройки** and **Войти в YouTube** to grant access with a Google desktop OAuth client. The optional `--youtube-login` launch argument starts this flow with the saved configuration. Artwork reserves the loopback callback before opening Google, uses a free port if the preferred one is occupied and waits up to five minutes. If Google rejects a saved refresh token, sign in again. Open **YouTube Music** to list playlists and review matches before adding tracks.

## Appearance

The window and Windows icon use the blue waveform. The red disc icon is retained as an alternate asset. Open the appearance menu in the top bar to switch between **Эфир** (single list with an inset right-hand player card) and **Фонотека** (two columns with a bottom player). The window shares the button corner radius and becomes square when maximized. Its outline covers all four edges in dark mode and the sides and bottom in light mode. Both layouts share matte surfaces, compact rounded controls and a cobalt selection color. The sun or moon toggles the light and dark themes independently. Windows saves both choices in `C:\Users\alexa\AppData\Local\Artwork\Appearance.txt`. Changing skins keeps playback active and recalculates the page around the current selection or first visible row. The window saves its normal dimensions and maximized state on close in `C:\Users\alexa\AppData\Local\Artwork\WindowSize.json`. Restored dimensions are limited to the available work area.

## Motherland / Лучшее

The player opens [the curator’s playlist](https://vk.ru/music/playlist/-34035188_71224328). It uses the order VK publishes. Exact addition dates are unavailable. Search, sort and refresh align with the filter row on narrow windows and share one row with filters when space permits. Both skins reserve fixed columns for status and heart controls. Overflowing track titles pan slowly in both directions within their own bounds, pause at the ends and retain the full title in a tooltip. Motion respects Windows animation settings. Эфир fits 15 tracks per page by adjusting row height to the available space. Фонотека shows 24 in two columns, starting at the top left, moving down to 12, then continuing at the top right with 13. Short pages split evenly, with the extra track on the left. The final page contains the remaining tracks. The centered navigation supports direct jumps to numbered pages and shows the visible range and total for the current list or filter, independent of how many rows VK has loaded. Filters, search, sort and refresh share a row when space allows. The embedded browser loads more when you move past the loaded range. Sorting in reverse, selecting a filter or pressing Enter in search can require the remaining rows. The page adapter depends on VK’s current layout.

Click a playable row once or press Enter on the selected row to play it. The sort control switches between **Сначала новые** (published order) and **Сначала старые** (reverse order). Use the arrows to replay earlier selections. The broken heart next to the save heart rejects the current track and advances. Clicking it on a different row leaves playback alone. Click a filled broken heart to clear the mark. Saved files cannot be rejected. The playback timeline shows elapsed and total time once VK provides a duration. Click the timeline, drag the handle or use the arrow keys in five-second steps. Seeking while paused preserves the pause. Reopening the player restores the selected track and volume. When VK advances, Artwork follows it if the artist and title identify one row in the current list. Each visible row loads its own VK thumbnail. A memory cache keeps the images available when changing pages, and missing covers use the CD icon. Both layouts use the VK thumbnail and request higher-resolution media artwork when available. A CD is shown if artwork is unavailable. An unavailable row stays visible. Use the refresh icon next to sort after changing servers.

**Без оценки** includes available tracks that have neither been saved nor rejected. **Отклонено** shows rejected tracks. **Одобрено** shows playlist tracks matched to MP3 or M4A files directly inside the saved **Папка музыки** setting. No subfolders are scanned. The player watches that folder for file changes while Motherland is open. It uses numbered filenames, artist and title tags and, when available, a three-second duration tolerance. Tracks with different credits or version labels can remain unmatched. Hearts are derived from the files. No favorite list is persisted and clicking a filled heart never deletes a file.

Click the heart on the current track to save the playing track to the same configured folder. During export the left side of the pagination row shows a spinner, followed by confirmation or an error. Click a filled heart or the library row menu to manage a saved track. The dialog starts with neither option selected. The Windows Recycle Bin and removal from the selected YouTube Music playlist are independent choices. The playlist option requires a unique artist and title match. The app verifies the playlist entry identifier and video before removing the entry. If both are selected the playlist operation runs first. A playlist error leaves the file in place, and a local failure after remote removal is reported. Approval follows the local file. The folder must exist. Artwork uses the next MP3 number and the filename pattern `NN - Artist - Title.mp3`. Album is the folder name and album artist is Various Artists. Install FFmpeg with libmp3lame on PATH. The player accepts a full, unprotected AAC recording when the playback title, artist and duration agree. It encodes MP3 at 320 kbps, verifies decoding, adds numbered Various Artists compilation tags and never overwrites an existing file. The player embeds the selected VK artwork as the ID3 front cover, preserving the original JPEG or PNG when available. If VK has no usable image, the saved track is reported as missing artwork. Library processing looks up missing artwork per track even on compilations and skips unrelated search results. A higher output bitrate cannot recover lost source detail. Preloaded, restricted or incomplete audio may be unavailable for saving. Only save material you have permission to keep. Back up the music drive separately. The original 34 files from `D:\Music\Various Artists\Russian Indie 2026` before the cover update are in `D:\Artwork Backups\Russian Indie 2026\20261222-212127` on the same drive. This copy covers those files only and does not protect against drive failure.

## VK session and optional proxy

WebView2 keeps the VK session in `C:\Users\alexa\AppData\Local\Artwork\VKProxyProfile` for direct and proxied playback. Open **VK | VPN** in the top bar to configure the server or sign in again if VK expires the session. The connection screen shows the current route separately from the Happ/VLESS form. Use **Открыть VK** for the embedded browser and **К настройкам** to return. **Отключить VPN** forgets the saved server and switches to direct playback. No VK token export is needed. Keep this directory private. Chrome has its own login.

Install Happ for Windows from WinGet (`Happ.Happ`). Leave the system VPN off. In the connection panel paste a trusted HTTPS subscription or one VLESS URI, choose **Загрузить**, select a server and press **Подключить и запомнить**. Artwork reads plain or base64 VLESS lists and simple Xray JSON profiles. Encrypted or multi-hop profiles may not work. The selected server name, outbound configuration and source link are protected with Windows DPAPI for the current user in `C:\Users\alexa\AppData\Local\Artwork\Player.dpapi`. The VPN card shows the active server and a masked address. **Изменить** opens the editor. **Обновить** reloads a saved source. Older profiles show the server endpoint until a source is entered and saved. **Отключить VPN** clears the saved selection. Artwork starts Happ’s bundled Xray with a local HTTP listener for the embedded player only. Switching sections keeps the player and Xray session running. Closing the application stops the proxy. Windows and Chrome proxy settings stay unchanged.

## Local control

The desktop shortcut runs with `--motherland --control`. Omit `--control` to disable the local command interface. The named pipe accepts only the current Windows user. No HTTP server is started. The PowerShell client selects a unique active player or accepts `-PlayerId`. Use `connection` to open the connection screen and `layout connection` to render a sample with fictitious connection details. Use `section music`, `section library`, `section youtube` or `section settings` to navigate with the player mounted. The snapshot command renders the WPF interface as base64 PNG and refuses capture outside the Motherland track list. Commands do not expose an arbitrary script evaluator, cookies or connection credentials.

```powershell
& 'C:\Users\alexa\source\repos\Artwork\Motherland.ps1' status
& 'C:\Users\alexa\source\repos\Artwork\Motherland.ps1' page 2
& 'C:\Users\alexa\source\repos\Artwork\Motherland.ps1' tracks 26
```

Use `skin studio`, `skin archive`, `theme light` or `theme dark` to change appearance. The client also supports click, select, seek (seconds), search, filter, sort, next, previous, toggle, pause, volume, skip, reset, refresh, import, snapshot, layout, size, window and check-audio. The last command verifies an MP3 in memory without adding it to the collection.

## Build and recovery

Install the .NET 10 SDK on Windows and Microsoft Edge WebView2 Runtime. The framework-dependent build uses the .NET 10 Desktop Runtime. Run these commands from the repository root.

```powershell
dotnet build Artwork.Win -c Release
dotnet run --project Artwork.Tests -c Release
dotnet run --project Artwork.Tests -c Release -- --xray
dotnet publish Artwork.Win -c Release --no-self-contained -o build\Player
```

The optional Xray test uses the local Happ installation and a dummy loopback server. For this installation, preserve the library choices at `C:\Users\alexa\AppData\Local\Artwork\MotherlandBest.json` and keep the application settings at `C:\Users\alexa\AppData\Roaming\Artwork\settings.json` private. Close Artwork before restoring either file. WebView2 session data stays under `C:\Users\alexa\AppData\Local\Artwork`. Sign in again after moving computers. The queue contains metadata only. Back up music separately.

## Licensing

MIT.

## Temporary-file cleanup

Use the shared list at `C:\Users\alexa\source\MyPc\tools\cleanup\cleanup-list.json` and run `C:\Users\alexa\source\MyPc\tools\cleanup\Cleanup.ps1` without parameters. Add only verified disposable absolute paths with `path`, `reason` and `queuedAt` (UTC ISO 8601). Merge under the exclusive `cleanup-list.json.lock` lock (FileShare.None), preserve existing entries, deduplicate paths and save atomically through `cleanup-list.json.tmp`. Do not delete temporary files directly or create local cleanup scripts or lists. Preserve active output, source and build inputs, credentials, recovery data and user files.
