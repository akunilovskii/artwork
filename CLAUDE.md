# Artwork development

Follow AGENTS.md for project rules and README.md for current behavior, setup, recovery data, and limits.

Artwork is a .NET 10 WPF application. Visual Studio is not required. Artwork.Core contains models, settings, and music workflow services. Artwork.Win contains the desktop UI, views, and player integration. Artwork.Tests contains console tests and JavaScript player tests.

From the repository root:

    dotnet build Artwork.Win -c Release
    dotnet run --project Artwork.Tests -c Release
    node --test Artwork.Tests/PlayerPage.test.js
    dotnet publish Artwork.Win -c Release -r win-x64 -p:PublishReadyToRun=true --no-self-contained -o build\Desktop

Keep source and shared UI styling in their existing projects. The build produces disposable bin and obj directories. The current desktop build is installed in build\Desktop. Application settings, catalog history, and the VK browser profile live under the current user's local AppData, outside the source tree. Do not commit credentials, music files, or generated build output.
