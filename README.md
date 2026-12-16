# Photo Mode for Guild Wars 2

Photo Mode is a Blish HUD module that provides an in-game composition toolbar and photo controls for Guild Wars 2. It combines framing guides, screenshot capture, visual filters, and an emote browser in one interface.

## Features

### Composition and framing
- Toggleable composition guides: rule of thirds, golden ratio, center, diagonals, and grid.
- Adjustable photo frames, including common aspect ratios and shaped frames such as square, circle, diamond, hexagon, and heart.
- Move the crop area directly and adjust its zoom and horizontal/vertical offsets.
- Customize the frame outline color.

### Screenshots
- Capture the foreground game window and save screenshots as PNG files.
- Crop captures to the selected framing area.
- Shaped frames produce transparent areas outside the selected shape.
- Open the screenshots folder from the toolbar.

### Photo filters
- Choose from no filter, black and white, sepia, warm, cool, and vivid.
- Filters are applied to the saved screenshot while retaining a single image file.

### Photo-mode controls
- Toggle the Guild Wars 2 HUD and configure HUD hiding during a photo.
- Option to show the character's name in the captured image.
- Optional capture countdown and configurable keyboard shortcuts.
- On-screen status and capture feedback.

### Toolbar and interface
- Switch the toolbar between horizontal top-edge and vertical left-edge layouts.
- Customize toolbar appearance, background tint, opacity, and menu scale.
- Select the interface language (English, Spanish, French, or German).
- Restore the module's default settings.

### Emote browser
- Browse the module's emote command catalogue across multiple pages.
- Select an emote to send its chat command in Guild Wars 2.

### Settings
The module saves its configurable preferences, including toolbar layout, language, colors, framing, guide, filter, zoom, offsets, opacity, and other photo-mode options. Open submenus are not persisted.

## Requirements
- Guild Wars 2
- Blish HUD 1.0 or later

## Installation
1. Build the project using the provided `PhotoMode.csproj` and a compatible Blish HUD development environment.
2. Install the generated `PhotoMode.bhm` package using Blish HUD's module installation process.
3. Launch Guild Wars 2 with Blish HUD running and open Photo Mode from its module interface.

## Notes
Screenshot capture copies pixels from the foreground window's client area. The resulting dimensions therefore depend on the actual game window resolution and the selected crop.
