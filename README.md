# Artwork

Artwork is a WPF music player for Windows. It combines a local library, optional YouTube Music playlist matching and Motherland with a Yandex Music catalog and VK playback. Google credentials are required only for YouTube features. Playlist access uses the saved Google authorization automatically. The library remains usable without signing in. Saving an MP3 does not add it to YouTube automatically.

## Browsing music

**Медиатека** lists MP3 and M4A files directly inside the configured music folder. It reads tags, embedded covers and duration on a worker thread. On entry or refresh, unchanged files reuse their metadata by path, size and modification time. The filename pattern and optional MP3 checks are in **Настройки**. **Проверить MP3** inspects the folder without writing, then offers to fill tags and missing covers only for the reviewed files. The check reads each file once per pass and only looks up artwork if the cover is missing. Repairs preserve existing performer lists and embedded covers. **Оставлять пустой альбом** keeps empty album tags blank. Otherwise a missing album takes the folder name. Local playback uses Windows media codecs. The queue follows the search and filters in effect when you start the track.

### Compare recordings

Each row has three separate hover areas. Click the source you want to hear.

| Area | Action |
| --- | --- |
| Local recording with its file artwork | Click or press Enter on the focused row to play from the local queue. |
| YouTube recording with its video thumbnail | Click or press Ctrl+Enter to pause the current source and preview the video in the player panel. |
| Status and actions | Confirm a match, search for another version, open the video in your browser or manage removal. |

The **Продолжительность** column in **Эфир** and the time beside the hearts in **Фонотека** show Yandex Music track length. In **Медиатека**, compare the right-aligned durations of the file and video. Different lengths can indicate an edit, a live recording or extra video footage. A blank duration means the source supplied no usable length. Artwork requests YouTube durations in groups of up to 50 IDs and caches them in memory for the session.

The YouTube preview uses a separate WebView2 profile. In **Эфир**, the video is centered at the bottom of the side panel. The YouTube logo below it opens the video in a browser. The adjacent slider controls volume, and the close button restores the regular volume and rating controls. In **Фонотека**, the video occupies the full height of the bottom bar. Drag the main volume slider, click its track or scroll over it in steps of two percentage points. Changes also apply while the video loads. If embedding is restricted, use the external link in the player. Closing the preview leaves the previous source paused. Changing sections or starting local or VK playback closes the preview. YouTube playback position is not restored on restart.

### Navigation and settings

Only the content beside the player changes during navigation. The player stays on the right in **Эфир** and along the bottom in **Фонотека**. The track range appears beside the playlist title. Visited sections retain their view state during the session. The compact settings cards reserve a separate right gutter for scrolling. The wheel scrolls the page over fields and buttons, except while selecting a VPN server in the open dropdown. **Сохранить** is enabled only for changed settings. Restoring the original values disables it again. Read-only settings summaries pair smaller muted labels with semibold values. The music folder, MP3 and YouTube Music cards open in summary mode. **Обзор…** selects the folder in edit mode. Saving switches the active folder without moving existing files. The MP3 checker accepts cover sizes from 64 to 4096 pixels via direct input or 50-pixel steps. The JPEG slider adjusts quality from 1 to 100 percent in single increments, including with the arrow keys. **Изменить** opens the fields in the selected card. **Отмена** restores only that card. **Проверить MP3** and **Войти в YouTube** remain available in the header. The VPN actions sit together in the card header and apply independently. Four persistent header icons open the corresponding music folder, YouTube Music, VK and VPN settings. Mint indicates a successful check, gray means pending and red with a slash indicates unavailable or disconnected. The folder indicator checks directory access, YouTube checks playlist access, VK reflects the latest playlist load and VPN tracks the local Xray process. The indicators do not continuously probe remote services.

## YouTube Music

Use **Настройки** and **Войти в YouTube** to grant access with a Google desktop OAuth client. The optional `--youtube-login` launch argument starts this flow with the saved configuration. Artwork reserves the loopback callback before opening Google, uses a free port if the preferred one is occupied and waits up to five minutes. If Google rejects a saved refresh token, sign in again. Open **Медиатека** and select a playlist beside **YouTube Music**. The folder and its availability appear on the left.

| Filter | Contents |
| --- | --- |
| **Все** | Local files, even when the playlist is empty or offline. |
| **Нет в плейлисте** | Local recordings missing from the selected playlist after a successful read. |
| **Проверить** | Matches that need a listening check. |
| **Плейлист** | The actual playlist in service order, including videos without local files. Click the track cell to listen. |

### Confirm or replace a version

Each 58-DIP row starts with a checkbox. It is disabled until there is a match ready to add. Confirm uncertain versions first. Tracks already in the playlist cannot be selected for addition. The header checkbox selects or clears only eligible matches in the current filter and search results. A dash indicates partial selection. Hidden selections remain included in the Add count. Click either recording to listen. YouTube thumbnails are loaded from the video ID and may differ from local covers. The source cards separate the configured folder from the playlist. The segmented control groups the four library views. **Плейлист** shows the whole YouTube Music playlist. Ordering, matching and adding tracks are grouped to the right. On narrow windows the view selector moves below the search and commands.

- **Same recording.** Click **Подтвердить** or its check mark. The row leaves **Проверить** and shows its normal status. Artwork remembers the file path, artist, title, duration and video ID. Confirmation alone leaves the playlist unchanged.
- **Different recording.** Click the magnifier in the actions cell. Edit the query in **Другие версии** and press Enter or click **Искать**. Artwork examines up to 15 results, excludes the current video and existing playlist entries, then prioritizes title matches and similar durations. Click a result to listen.
- **Missing track.** Click **Выбрать** to save a suggestion, then select it for **Добавить**.
- **Existing playlist entry.** Click **Выбрать** and confirm the replacement. Artwork inserts the new video at the original position, checks the result and verifies the old entry before removing it. Duplicate assignments block replacement. If the operation stops partway through, refresh the playlist and check for both versions before retrying. The local file stays intact.

### Find and add missing tracks

Hover over **Найти совпадения** to see why the action is unavailable.

**Найти совпадения** searches YouTube for missing songs. It prioritizes exact artist and title matches, filters reactions and unrelated versions and tries quoted queries and transliteration when needed. It checks video durations in batches. Topic releases can match by the artist credit in the full description. A different title on the same artist channel requires a duration match within two seconds and manual review. This is a suggestion, not audio fingerprinting. Parsed collaborators, alternate spellings and versions can require review. Discovery consumes YouTube API quota and may fail to locate a recording. Only newly discovered exact suggestions start selected. Suggestions in settings are keyed by file path and checked against artist, title and duration. Restored suggestions require confirmation. Review ambiguous matches individually before **Добавить**. The app applies file order after adding songs. The sort button also applies that order on confirmation, keeping unrelated entries in their slots. YouTube must allow manual ordering. A partial sorting failure can be retried. No playlist changes are made by opening the library or searching.

## Windows taskbar

Hover over the blue Artwork icon on the primary Windows 11 taskbar. A compact toolbar opens above the Explorer title strip. **Одобрить** uses the same MP3 save action as the heart. **Отклонить** follows the current VK filter and queue. Ratings are disabled for local playback, saved files and YouTube previews. The transport buttons toggle playback and restart the current item from zero. The circular arrow starts playback even when paused.

The large controls use Explorer window visibility events and the individual taskbar button's automation ID. Shell replacements, grouped buttons, secondary taskbars and different display scaling can affect detection and positioning. Explorer owns the title strip. Artwork supplies a narrow bitmap in place of the window image. If the shell event hook cannot be installed, the player uses native thumbnail buttons. In a muted `--preview` instance, the local `taskbar-check` command shows the panel for four seconds.

## Appearance

The window and Windows icon use the blue waveform. The red disc icon is retained as an alternate asset. Open the appearance menu in the top bar to switch between **Эфир** (single list with an inset right-hand player card) and **Фонотека** (two columns with a bottom player). The WPF frame and native window region share the button corner radius at the current display scale. The main window disables the Windows system backdrop so it cannot show behind the rounded top corners. The maximized window has square corners. Its outline covers all four edges in dark mode and the sides and bottom in light mode. Both layouts share matte surfaces, a 7 DIP corner radius for buttons, input fields, pickers and cards, and a cobalt selection color. The library header gives Медиатека and YouTube Music equal columns and matching typography. The folder and its availability check sit on the left, with the playlist picker and refresh button on the right. Narrow layouts place each control below its heading. Inline notifications temporarily replace the folder details. The search field is capped at 300 DIP. On wide windows the filters share its row with matching actions. They move below it when space is limited. Window controls have square 40 × 40 DIP hover areas with rounded corners. The sun or moon toggles the light and dark themes independently. Changing skins keeps playback active and recalculates the page around the current selection or first visible row. The window saves its normal dimensions and maximized state on close. Restored dimensions are limited to the available work area.

## Motherland / Лучшее

Both skins show the same Motherland playlist from https://music.yandex.ru/playlists/5ffab0df-4c13-f251-b800-4684449fbb42. The player reads the cached catalog on startup, then refreshes metadata and artwork through the saved proxy. Yandex Plus is unnecessary. No Yandex audio is requested. The refresh button updates the catalog without navigating the player. Incomplete responses leave the cache intact.

The list uses the latest addition timestamp per track ID, newest first. Removed tracks remain in SQLite history. **Все** shows every active entry. The heading shows the filtered count. **Эфир** shows 15 rows per page and **Фонотека** shows 24. The last filter is shared across skins. Search and sorting apply to the entire catalog locally. Use `catalog status` to check totals, the current page and the last VK match.

VK search runs in the background on selection. Artwork compares up to 50 rendered results, requiring matching normalized titles, versions and performer credits. The closest duration within three seconds wins. A tie between distinct recordings stops playback. A search with populated results but no reliable choice marks the track **Недоступные** until refresh. No VK playlist membership is required. The player waits up to 15 seconds for a matching VK playback event. Startup requires a playing or time update event from audio matching the chosen VK duration within three seconds. Automatic advance requires observed playback progress and an end event within one second of the actual duration. Short auxiliary sounds cannot advance the queue. The header distinguishes an unavailable result, a browser refusal and a timeout. The local `catalog status` command reports the selected match and `playback` outcome. The login page is accessible from settings. Preview builds launched with `--preview` report the match without starting it.

Click a playable row once or press Enter on the selected row to play it. The sort control switches between **Сначала новые** (addition date) and **Сначала старые** (reverse order). Use the arrows to replay earlier selections. The broken heart next to the save heart rejects the current track and advances. Clicking it on a different row leaves playback alone. Click a filled broken heart to clear the mark. Saved files cannot be rejected. The playback timeline shows elapsed and total time once VK provides a duration. In both skins the seek preview stays below the slider and follows the pointer horizontally. Click the timeline, drag the handle or use the arrow keys in five-second steps. Seeking while paused preserves the pause. Reopening the player restores the selected track and volume. Visible rows use Yandex thumbnails. The player requests a larger cover and can use VK media artwork. Missing covers use the CD icon.

At the end of a VK track, Artwork chooses the next available item in the current filter, search and sort order, across pages. In both skins the player keeps the current recording visible if it leaves the filtered list, for example after approval. Playback stops at the end of the list. The full playlist still allows rejected tracks.

**Без оценки** includes available tracks that have neither been saved nor rejected. **Отклонено** shows rejected tracks. **Одобрено** shows playlist tracks matched to MP3 or M4A files directly inside the saved **Папка музыки** setting. No subfolders are scanned. The player watches that folder for file changes while Motherland is open. It uses numbered filenames, artist and title tags and, when available, a three-second duration tolerance. Tracks with different credits or version labels can remain unmatched. Hearts are derived from the files. No favorite list is persisted and clicking a filled heart never deletes a file.

Click the heart on the current track to save the playing track to the same configured folder. In **Без оценки**, a successful save advances once to the next available result in the current order, even if cover art is missing. Failed saves, unrelated folder changes, switching tracks during export and approvals in other filters do not advance playback. Progress, confirmation and errors appear at the right edge of the title row with no change to the list height. Click a filled heart or the trash icon on a library row to review removal. Moving the file to the Windows Recycle Bin is selected by default. Removal from YouTube Music is also preselected when one exact playlist entry is verified. Review both choices before pressing **ОК**. The Windows Recycle Bin and removal from the selected YouTube Music playlist are independent choices. The playlist option requires a unique artist and title match. The app verifies the playlist entry identifier and video before removing the entry. If both are selected the playlist operation runs first. A playlist error leaves the file in place, and a local failure after remote removal is reported. Approval follows the local file. The folder must exist. Artwork uses the next MP3 number and the filename pattern `NN - Artist - Title.mp3`. Album is the folder name and album artist is Various Artists. Install FFmpeg with libmp3lame on PATH. The player accepts a full, unprotected AAC recording when the playback title, artist and duration agree. It encodes MP3 at 320 kbps, verifies decoding, adds numbered Various Artists compilation tags and never overwrites an existing file. The player embeds the selected VK artwork as the ID3 front cover, preserving the original JPEG or PNG when available. If VK has no usable image, the saved track is reported as missing artwork. Library processing looks up missing artwork per track even on compilations and skips unrelated search results. A higher output bitrate cannot recover lost source detail. Preloaded, restricted or incomplete audio may be unavailable for saving. Only save material you have permission to keep. Back up the music drive separately. The original 34 files from `D:\Music\Various Artists\Russian Indie 2026` before the cover update are in `D:\Artwork Backups\Russian Indie 2026\20261222-212127` on the same drive. This copy covers those files only and does not protect against drive failure.

## VK session and optional proxy

The cached list can appear before VK connects. Local status reports `firstRowsMs` from process start to the first populated view model. Cold starts and slow music folders can take longer than one second.

The hidden VK viewport skips image responses and uses software rendering. WPF downloads visible covers separately. After about five idle seconds the player requests WebView2 suspension. After another 15 seconds of inactivity it closes the VK controller (`idleState` becomes `released`). Playback, buffering and the visible login page keep it awake. The cached list, playback position, browser profile and active Xray connection remain available. The VK indicator reflects the last connection check. The next action requiring VK recreates the browser and can take several seconds depending on the network. Memory use during playback or reconnect can exceed idle usage. Local status also reports `catalogRows` and `suspended`.

WebView2 keeps the VK session in `C:\Users\alexa\AppData\Local\Artwork\VKProxyProfile` for direct and proxied playback. Open **Настройки** for the **ВКонтакте** and **VPN** sections. These show the current route, server and masked subscription address. Use **Открыть VK** for the embedded browser and **К настройкам** to return. **Отключить VPN** forgets the saved server and switches to direct playback. No VK token export is needed. Keep this directory private. Chrome has its own login.

Install Happ for Windows from WinGet (`Happ.Happ`). Leave the system VPN off. In the VPN section paste a trusted HTTPS subscription or one VLESS URI, choose **Загрузить**, select a server and press **Подключить и запомнить**. Artwork reads plain or base64 VLESS lists and simple Xray JSON profiles. Encrypted or multi-hop profiles may not work. The selected server name, outbound configuration and source link are protected with Windows DPAPI for the current user in `C:\Users\alexa\AppData\Local\Artwork\Player.dpapi`. The VPN card shows the active server and a masked address. **Изменить** opens the editor. **Обновить** reloads a saved source. Older profiles show the server endpoint until a source is entered and saved. **Отключить VPN** clears the saved selection. Artwork starts Happ’s bundled Xray with a local HTTP listener for the embedded player only. Switching sections keeps the player and Xray session running. Closing the application stops the proxy. Windows and Chrome proxy settings stay unchanged.

## Local control

With the library open, local control commands `library-play N` and `youtube-play N` activate one side of visible row N. Use `youtube-state` and `youtube-close` for the preview. In a `--preview` session only, `verify-test N` confirms the match on visible row N without writing settings. `compare find` starts discovery asynchronously. Read `comparison.IsBusy` on status and use `suggestions` to inspect the results. `suggest N JSON` stores a review-only suggestion for library number N with Artist, Title, Id, Channel, VideoTitle and Seconds. These commands never add playlist items.

The desktop shortcut runs with `--motherland --control`. Omit `--control` to disable the local command interface. The named pipe accepts only the current Windows user. No HTTP server is started. The PowerShell client selects a unique active player or accepts `-PlayerId`. Use `service Folder`, `service YouTube`, `service VK` or `service VPN` to activate the header shortcuts. Use `connection` to reveal the VK and VPN sections in settings and `layout connection` to render a sample with fictitious connection details. Use `section music`, `section library` or `section settings` to navigate. `section youtube` is an alias for the merged library. Use `library-play 1` to activate the first visible file. `compare library`, `compare missing`, `compare review` and `compare playlist` switch filters. `compare find` requests suggestions. `picker open` and `picker close` exercise the playlist dropdown. The snapshot command renders the WPF interface as base64 PNG and refuses capture outside the Motherland track list. Commands do not expose an arbitrary script evaluator, cookies or connection credentials.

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
dotnet run --project Artwork.Tests -c Release -- --xray --music
dotnet publish Artwork.Win -c Release -r win-x64 -p:PublishReadyToRun=true --no-self-contained -o build\Player
```

For cloud development, use a Windows runner with the .NET 10 SDK for the Release build and the default console tests. A clean checkout needs no Google account, VPN subscription or personal music folder for these checks. The solution builds the desktop app and core library. Run the test project separately. With Node.js installed, run `node --test Artwork.Tests/PlayerPage.test.js` from the repository root to verify playback events without a network connection. Use an interactive Windows desktop to check both skins, WebView2, media codecs and audio output. Keep live account and folder checks on the configured PC.

Publish into an empty output directory to avoid carrying over assemblies from older builds. The Start menu and desktop shortcuts on the primary PC both target `C:\Users\alexa\source\repos\Artwork\build\Desktop\Artwork.Win.exe`. The separate `C:\Users\alexa\source\repos\Artwork\build\Player` directory is disposable after verification. The blue waveform is the executable icon. The alternate disc is preserved in `C:\Users\alexa\source\repos\Artwork\Artwork.Win\app.ico`.

The optional `--xray` check uses the local Happ installation and a dummy loopback server. The `--music` check requires saved settings and access to the configured music folder. Omit either flag when its prerequisites are unavailable.

The main settings file is `C:\Users\alexa\AppData\Local\Artwork\settings.json`. It includes the music folder, filename pattern, cover options, YouTube settings, appearance, window size, volume, last Motherland filter, playback bookmark, YouTube suggestions and confirmed matches. Windows DPAPI protects the YouTube client secret and refresh token for the current Windows user. On first run, the app imports the old preferences and keeps `C:\Users\alexa\AppData\Roaming\Artwork\settings.json` untouched. Keep that file private because it can contain unencrypted credentials.

Closing the window records the catalog track ID or local filename and playback position. Startup restores the selection paused. Local restoration requires the same filename and metadata in the configured folder. Older VK bookmarks migrate only when the artist, title and duration identify one track. Short pages keep the normal row height in both layouts.

Close Artwork before restoring its data. Back up `C:\Users\alexa\AppData\Local\Artwork\Motherland.sqlite` for catalog history and rejections. Windows supplies SQLite via winsqlite3.dll. The legacy file `C:\Users\alexa\AppData\Local\Artwork\MotherlandBest.json` supplies prior VK skips on first insertion and a one-time migration of matching existing rows (artist, title and duration within three seconds). Clearing a rejection survives subsequent refreshes. The encrypted VPN profile and WebView2 session stay alongside the settings in `C:\Users\alexa\AppData\Local\Artwork`. Sign in and configure VPN again after moving computers. Back up music separately.

## Licensing

MIT.

## Temporary-file cleanup

Use the shared list at `C:\Users\alexa\source\MyPc\tools\cleanup\cleanup-list.json` and run `C:\Users\alexa\source\MyPc\tools\cleanup\Cleanup.ps1` without parameters. Add only verified disposable absolute paths with `path`, `reason` `queuedAt` (UTC ISO 8601) and an explicit `parentCleanupBoundary`. Merge under the exclusive `cleanup-list.json.lock` lock (FileShare.None), preserve existing entries, deduplicate paths and save atomically through `cleanup-list.json.tmp`. Do not delete temporary files directly or create local cleanup scripts or lists. Preserve active output, source and build inputs, credentials, recovery data and user files.
