# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Build

```bash
dotnet build
```

Target framework: `net10.0-windows`. No test projects exist.

## Architecture

Two projects:

- **Artwork.Core** — class library; all business logic, services, models, and configuration.
- **Artwork.Win** — WinForms app; UI only, references Core via project reference.

### Core services (`Artwork.Core/Services/`)

| Service | Purpose |
|---|---|
| `SpotifyService` | OAuth token management, playlist ops, track search, artwork URL lookup |
| `SpotifyAuthService` | Spotify OAuth 2.0 authorization flow |
| `TrackMetadataService` | MP3 tag read/write via TagLibSharp, filename pattern parsing |
| `ArtworkService` | Image download, resize, JPEG compression, MP3 embedding |
| `ArtworkLookupService` | iTunes API fallback for artwork |
| `SpotifyArtworkLookupAdapter` | Adapter that lets Spotify serve as an artwork lookup source |

Services are registered in `Artwork.Win/Program.cs` via `Microsoft.Extensions.DependencyInjection`. `ITrackMetadataService` is transient so each scan picks up the latest settings. `ISpotifyService` and `ISpotifyAuthService` are only registered when Spotify is enabled.

### Configuration

`AppSettings` (`Artwork.Core/Configuration/AppSettings.cs`) is serialized to JSON at `%AppData%/Artwork/settings.json`. Key fields: `MusicFolder`, `SpotifyFolder`, `ArtworkSize` (default 500px), `JpegQuality` (default 75%), `AlbumName`, `FilenamePattern` (default `%artist% - %title%`), Spotify credentials, and scan options. Settings migration (legacy property renaming) runs at startup in `Program.cs`.

### Form1 partial classes (`Artwork.Win/`)

`Form1` is split across partial class files — place code in the relevant file:

| File | Responsibility |
|---|---|
| `Form1.cs` | Core init, debounce timers, event wiring |
| `Form1.Navigation.cs` | Tab/view switching |
| `Form1.Settings.cs` | `BuildSettingsFromUi`, `PersistSettings` |
| `Form1.SettingsHandlers.cs` | Settings event handlers |
| `Form1.SettingsUI.cs` | Settings panel layout construction |
| `Form1.Spotify.cs` | Playlist discovery, track selection, update orchestration |
| `Form1.SpotifyUI.cs` | Spotify panel layout construction |
| `Form1.Scan.cs` | File scanning, metadata extraction, batch updates |
| `Form1.ScanGrid.cs` | DataGridView configuration |
| `Form1.ScanUI.cs` | Scan panel layout construction |
| `Form1.ButtonHelper.cs` | Centralized button styling (`StyleDockFillButton`, `StyleNavButton`, `ApplyRoundedCornersToButtons`) |
| `Form1.Checkmark.cs` | Custom checkmark painting |
| `Form1.Windowing.cs` | Window state management |

For a new distinct feature, create `Form1.NewFeature.cs` as a new partial class.

## UI conventions

- **No one-off styling.** Use helper methods from `Form1.ButtonHelper.cs` for buttons and rounded corners.
- **Custom controls** (`ChkBtn`, `SegmentedProgressBar`, `ToastForm`) for non-standard behavior — don't subclass inline.
- **Layouts:** Use `TableLayoutPanel` with `Percent`/`Absolute` column and row styles. Avoid fixed-pixel positioning for primary content areas.
- **Naming:** PascalCase for types/methods, camelCase for parameters/locals, `_camelCase` for private fields.
- **Using directives:** sorted, unused removed.
- **Transliteration:** `AnyAscii` is used for Cyrillic→Latin conversion in Spotify search queries.

## Spotify integration notes

- OAuth 2.0 with refresh token flow; redirect URI default `http://127.0.0.1:54321/callback`.
- `SpotifyService` handles token refresh automatically before API calls.
- Artist name normalization replaces ` feat. ` with `, ` before searching Spotify.
- User secrets ID: `d521bf9d-f682-44e0-bb2f-7e96057732f7` (for local credential storage via `dotnet user-secrets`).
