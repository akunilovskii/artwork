# GitHub Copilot Instructions for the Artwork Project

This document provides guidance for contributing to the Artwork project, ensuring consistency and adherence to its architectural patterns.

## Project Overview

Artwork is a .NET10 WinForms application designed to manage music library metadata, specifically album artwork. It features a main UI project (`Artwork.Win`) and a separate class library for core business logic (`Artwork.Core`). The application interacts with external services like Spotify.

## Key Architectural Patterns

### 1. Partial `Form1` Class for UI Organization

The main window, `Form1`, is split into multiple partial classes, each responsible for a specific feature or area of functionality. When modifying or adding UI-related code, locate the correct partial class or create a new one.

- **Navigation:** `Form1.Navigation.cs`
- **Settings UI and Handlers:** `Form1.Settings.cs`, `Form1.SettingsHandlers.cs`, `Form1.SettingsUI.cs`
- **Spotify Integration:** `Form1.Spotify.cs`, `Form1.SpotifyUI.cs`
- **UI Helpers:** `Form1.ButtonHelper.cs`, `Form1.Checkmark.cs`

**Guidance:** When adding a new, distinct feature to the main form, create a new partial class (e.g., `Form1.NewFeature.cs`) to maintain separation of concerns.

### 2. Centralized UI Styling and Helpers

To maintain a consistent look and feel, UI styling is managed by centralized helper methods, not applied directly to controls.

- **Button Styling:** Use methods like `StyleDockFillButton` and `StyleNavButton` for consistent appearance.
- **Rounded Corners:** The `ApplyRoundedCornersToButtons` method in `Form1.ButtonHelper.cs` applies a `Region` to create rounded corners. All major buttons should be rounded via this helper.
- **Custom Controls:** For specialized UI elements, prefer creating a reusable custom control.

**Guidance:** Before styling a control, check for an existing helper method or custom control that provides the desired appearance.

### 3. Reusable Custom Controls

The project uses custom controls to encapsulate specific appearance and behavior, promoting reuse and simplifying the main form's code.

- **`ChkBtn.cs`:** This is a custom `Button` class used for the small, square save buttons. It handles its own rounded corners and checkmark painting.

**Guidance:** When you need to create multiple UI elements with identical, non-standard behavior, create a custom control inheriting from a standard WinForms control.

### 4. Responsive and DPI-Aware Layouts

Use `TableLayoutPanel` with a combination of `Percent` and `Absolute` column/row styles to create layouts that adapt to window resizing and different screen DPIs. Avoid fixed-pixel positioning where possible, especially for primary content areas.

**Guidance:** When a layout issue (like overlapping controls) occurs, the preferred solution is to refactor the container to use a `TableLayoutPanel`.

## Code Generation Rules

- **Follow Existing Patterns:** Always try to match the existing coding style and architectural patterns described above.
- **Use Helpers:** Do not write one-off styling code. Use the existing UI helper methods.
- **Separate Logic:** Keep business logic (e.g., file processing, API calls) in the `Artwork.Core` project and UI-specific code in `Artwork.Win`.
- **Partial Classes:** When adding functionality to `Form1`, place it in the most relevant partial class file.

## Code Formatting and Cleanup

All code files (created or modified) must follow the project's formatting standards:

- **Automatic Formatting:** After editing or creating any file, ensure the code is properly formatted according to Visual Studio's Code Cleanup Profile 1 standards.
- **Formatting Standards:** Code should follow standard C# conventions including:
  - Proper indentation and spacing
  - Consistent brace placement
  - Organized using directives (sorted and remove unused)
  - Proper line breaks and whitespace
  - Consistent naming conventions (PascalCase for types/methods, camelCase for parameters/local variables, _camelCase for private fields)
- **When to Format:** Format code automatically after making any edits to ensure consistency across the codebase.

**Note:** While GitHub Copilot cannot directly trigger Visual Studio's Code Cleanup, the generated code should be formatted to match the style that would result from running Code Cleanup Profile 1. Users should run Code Cleanup (Ctrl+K, Ctrl+E or configure on save) after accepting Copilot suggestions to ensure full compliance.
