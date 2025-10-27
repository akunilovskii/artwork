# Centralized Button Styling Guide

This document describes the centralized button styling system used throughout the Artwork application.

## Overview

All button styling is centralized in `Form1.SettingsUI.cs` to ensure consistency across all screens (Scan, Report, Spotify, Settings).

## Available Styling Methods

### 1. `StyleCheckBox(CheckBox checkbox, string text)`
**Purpose:** Styles checkboxes consistently across all screens  
**Usage:** Settings screen (Enable Spotify), Spotify screen (Select All)

**Properties Applied:**
- Text: As specified
- AutoSize: true
- Dock: DockStyle.Left
- Margin: (8, 4, 0, 4)
- Font: Segoe UI, 10F
- ForeColor: RGB(60, 60, 60)

**Example:**
```csharp
StyleCheckBox(chkSelectAll, "Select All");
```

---

### 2. `StylePrimaryButton(Button button, string text, Color? backgroundColor = null)`
**Purpose:** Styles primary action buttons  
**Default Color:** Blue RGB(33, 150, 243)  
**Usage:** Save, Discover, Scan+Embed buttons

**Properties Applied:**
- Text: As specified
- BackColor: Custom or default blue
- FlatStyle: Flat
- FlatAppearance.BorderSize: 0
- Font: Segoe UI, 9F, Bold
- ForeColor: White
- UseVisualStyleBackColor: false

**Example:**
```csharp
StylePrimaryButton(btnSave, "Save");
StylePrimaryButton(btnDiscover, "Discover", Color.FromArgb(29, 185, 84)); // Custom green
```

---

### 3. `StyleSecondaryButton(Button button, string text, Color? backgroundColor = null)`
**Purpose:** Styles secondary action buttons  
**Default Color:** Green RGB(76, 175, 80)  
**Usage:** Test Spotify Auth, Add Selected buttons

**Properties Applied:**
- Same as StylePrimaryButton but with green default color

**Example:**
```csharp
StyleSecondaryButton(btnTestSpotify, "Test Spotify Auth");
```

---

### 4. `StyleDockFillButton(Button button, string text, Color backgroundColor, bool isLeftButton)`
**Purpose:** Styles buttons in TableLayoutPanel with Dock.Fill  
**Usage:** All buttons in 2-column TableLayoutPanels (Settings, Spotify, Scan screens)

**Properties Applied:**
- Dock: DockStyle.Fill
- Text: As specified
- BackColor: As specified
- FlatStyle: Flat
- FlatAppearance.BorderSize: 0
- Font: Segoe UI, 9F, Bold
- ForeColor: White
- UseVisualStyleBackColor: false
- **Margin (Left button):** (0, 4, 3, 4) - 4px vertical padding, 3px right gap
- **Margin (Right button):** (3, 4, 0, 4) - 4px vertical padding, 3px left gap

**Why the Margins?**
- **Vertical padding (4px top/bottom):** Prevents text clipping at high DPI
- **Horizontal spacing (3px):** Creates 6px gap between buttons (3px from each side)

**Example:**
```csharp
// Left button (Discover)
StyleDockFillButton(btnSpotifyDiscover, "Discover", Color.FromArgb(29, 185, 84), isLeftButton: true);

// Right button (Add selected)
StyleDockFillButton(btnSpotifyAddSelected, "Add selected", Color.FromArgb(33, 150, 243), isLeftButton: false);
```

---

### 5. `StyleFlatButton(Button button, string text, Color? backgroundColor = null)`
**Purpose:** Styles flat buttons (typically smaller utility buttons)  
**Default Color:** Blue RGB(33, 150, 243)  
**Usage:** Browse buttons, utility actions

**Properties Applied:**
- Text: As specified
- BackColor: Custom or default blue
- FlatStyle: Flat
- FlatAppearance.BorderSize: 0
- Font: Segoe UI, 9F, Bold
- ForeColor: White (if color specified) or RGB(60, 60, 60)

**Example:**
```csharp
StyleFlatButton(btnBrowse, "Browse...", Color.FromArgb(33, 150, 243));
```

---

## Color Palette

### Primary Colors
- **Primary Blue:** `Color.FromArgb(33, 150, 243)` - Main actions (Save, Scan, Browse)
- **Spotify Green:** `Color.FromArgb(29, 185, 84)` - Spotify actions (Discover)
- **Success Green:** `Color.FromArgb(76, 175, 80)` - Secondary actions (Test, Add)

### Text Colors
- **Button Text:** `Color.White` - All styled buttons
- **Secondary Text:** `Color.FromArgb(60, 60, 60)` - Labels, checkboxes
- **Disabled/Muted:** `Color.FromArgb(100, 100, 100)` - Inactive elements

---

## Implementation Examples

### Spotify Screen (Form1.SpotifyUI.cs)
```csharp
// Buttons in TableLayoutPanel
StyleDockFillButton(btnSpotifyDiscover, "Discover", Color.FromArgb(29, 185, 84), isLeftButton: true);
StyleDockFillButton(btnSpotifyAddSelected, "Add selected", Color.FromArgb(33, 150, 243), isLeftButton: false);

// Checkbox
StyleCheckBox(chkSelectAll, "Select All");
```

### Settings Screen (Form1.Designer.cs)
```csharp
// Buttons in TableLayoutPanel
StyleDockFillButton(btnSaveSettings, "Save", Color.FromArgb(33, 150, 243), isLeftButton: true);
StyleDockFillButton(btnTestSpotify, "Test Spotify Auth", Color.FromArgb(76, 175, 80), isLeftButton: false);

// Checkbox
StyleCheckBox(chkEnableSpotify, "Enable Spotify Sync");
```

### Scan Screen (Form1.Designer.cs)
```csharp
// Buttons in TableLayoutPanel
StyleDockFillButton(btnScanStart, "Scan + embed", Color.FromArgb(33, 150, 243), isLeftButton: true);
// btnScanReportOnly has custom styling (outlined button)

// Utility button
StyleFlatButton(btnOpenScanFolder, "Browse...", Color.FromArgb(33, 150, 243));
```

---

## Benefits of Centralization

? **Consistency:** All buttons look and behave the same across screens  
? **Maintainability:** Change styling in one place, affects all buttons  
? **DPI Awareness:** Vertical margins prevent text clipping at high DPI  
? **Spacing Control:** Centralized margin management ensures proper gaps  
? **Easy Customization:** Pass color parameters for brand-specific buttons  

---

## Best Practices

1. **Always use the styling methods** - Don't set button properties manually
2. **Choose the right method** - Use `StyleDockFillButton` for TableLayoutPanel buttons
3. **Respect the color palette** - Use standard colors unless brand-specific
4. **Don't override margins** - The centralized margins are optimized for high DPI
5. **Call styling before adding to container** - Ensures all properties are set correctly

---

## Future Enhancements

Consider adding these methods if needed:
- `StyleIconButton()` - For buttons with icons
- `StyleOutlinedButton()` - For outlined/ghost buttons (like Scan Report Only)
- `StyleDangerButton()` - For destructive actions (delete, cancel)
- `StyleDisabledButton()` - For permanently disabled buttons with custom styling
