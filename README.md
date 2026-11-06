# Artwork — Spotify playlist updater & MP3 tag manager

`Artwork` is a small Windows Forms utility whose primary mission is Spotify playlist synchronization and lightweight MP3 tag management.

## Primary focus

- Spotify playlist updater: discover playlists, select tracks, and push local metadata or small artwork updates to Spotify.
- Lightweight MP3 tag manager: quick edits to title, artist, album, and simple embedded artwork for local files.

## Secondary features

- Basic artwork embedding support for local files; useful when updating tags for playlists but not the main focus of the app.
- Batch update mode for applying metadata changes across multiple files or playlist items.

## Key features

- Connect to Spotify to discover playlists, inspect tracks, and selectively update metadata.
- Minimal MP3 tag editor for fast, local fixes.
- Batch operations and selective sync workflows designed for playlist-first use cases.
- Minimal WinForms UI optimized for quick edits and straightforward playlist workflows.
- Business logic kept in `Artwork.Core` and UI in `Artwork.Win`.

## Release0.9v (beta)

This repository includes the0.9v beta release. See `RELEASES/0.9v.md` for full release notes, known issues, and upgrade instructions.

## Getting started

### Requirements

- .NET10 SDK
- Visual Studio2022/2023 (recommended) or `dotnet` CLI

### Build

- From the solution folder: `dotnet build`
- Or open the solution in Visual Studio and build.

### Usage

- Connect a Spotify account (Settings) to enable playlist discovery.
- Discover a playlist, select tracks, and push metadata or small artwork updates from local files.
- Use the MP3 tag editor to make quick fixes to title, artist, album, or embed a small artwork image.

## Contributing

Contributions are welcome. Suggested immediate updates while keeping the `Artwork` name:

- Improve Spotify integration and tag editing workflows.
- Keep UI code organized into `Form1` partial classes.
- Move feature-specific UI into new partials where appropriate.

## Licensing

MIT — update the LICENSE file if a different license applies.

## Temporary-file cleanup

Use the shared list at `C:\Users\alexa\source\MyPc\tools\cleanup\cleanup-list.json` and run `C:\Users\alexa\source\MyPc\tools\cleanup\Cleanup.ps1` without parameters. Add only verified disposable absolute paths with `path`, `reason` and `queuedAt` (UTC ISO 8601). Merge under the exclusive `cleanup-list.json.lock` lock (FileShare.None), preserve existing entries, deduplicate paths and save atomically through `cleanup-list.json.tmp`. Do not delete temporary files directly or create local cleanup scripts or lists. Preserve active output, source and build inputs, credentials, recovery data and user files.
