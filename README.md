# SimplePhotoViewer

A tiny, fast, offline photo viewer for Windows. Built for systems like **Windows 10 IoT Enterprise** that ship without a photo viewer.

- Single small `.exe` (about 12 KB), no installer
- No internet access, no registry changes, never modifies your photos
- Open source, so you can read every line and build it yourself

## Features

- View JPG, PNG, BMP, GIF (first frame), TIFF and ICO images
- Browse all photos in a folder with the arrow keys (natural sort order, so `photo2` comes before `photo10`)
- Zoom with the mouse wheel, click and drag to pan
- Fit to window, 100% size, rotate left and right
- Fullscreen mode
- Phone photos display the right way up (EXIF orientation)
- Drag and drop a photo or folder onto the window
- Can be set as the Windows default photo app

## Download and run

1. Download `PhotoViewer.exe` from the [Releases](../../releases) page.
2. Double-click it, then click **Open** or drag a photo onto the window.

Windows may show a "Windows protected your PC" (SmartScreen) warning because the file is unsigned. Click **More info**, then **Run anyway**. If you prefer not to run a downloaded file, build it yourself (see below).

## Build it yourself

You need nothing but Windows. The C# compiler is already included with .NET Framework 4.

1. Download `PhotoViewer.cs` and `Build.bat` into the same folder.
2. Double-click `Build.bat`.
3. `PhotoViewer.exe` is created in that folder.

Or build manually from a command prompt:

```
%windir%\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /optimize+ /out:PhotoViewer.exe /reference:System.Windows.Forms.dll /reference:System.Drawing.dll PhotoViewer.cs
```

## Controls

| Action | Key / mouse |
|---|---|
| Next photo | Right arrow, Space, Page Down |
| Previous photo | Left arrow, Backspace, Page Up |
| First / last photo | Home / End |
| Zoom in / out | Mouse wheel, `+` / `-` |
| Fit to window | `F` |
| 100% size | `1` |
| Rotate right / left | `R` / `L` |
| Fullscreen | `F11` or double-click the photo |
| Exit fullscreen / close | `Esc` |
| Open file | `Ctrl+O` |
| Pan when zoomed | Click and drag |

Rotating changes only the view. Your files are never changed.

## Set as the default photo app

1. Move `PhotoViewer.exe` to a permanent folder, for example `C:\PhotoViewer`.
2. Right-click a photo, choose **Open with**, then **Choose another app**.
3. Click **More apps**, then **Look for another app on this PC**, select `PhotoViewer.exe`, and tick **Always use this app**.
4. Repeat for `.jpeg`, `.png`, `.bmp`, `.gif` and `.tif`.

You can also use **Settings → Apps → Default apps → Choose default apps by file type**.

## Safety

The program only reads image files. It does not:

- connect to the network
- write, delete, copy or move files
- start other programs
- read or write the registry
- load or decode hidden code

The whole program is in one readable file, `PhotoViewer.cs`. You can also scan the `.exe` with Microsoft Defender or at [virustotal.com](https://www.virustotal.com).

## Requirements

- Windows 10 or later (including IoT Enterprise) with .NET Framework 4.x, which is built into Windows

## Limitations

- No WebP or HEIC support (Windows' built-in image library does not read them)
- Animated GIFs show only the first frame
- No editing, deleting or saving features by design, to keep it simple and safe

## Project files

| File | Purpose |
|---|---|
| `PhotoViewer.cs` | Complete source code |
| `Build.bat` | Builds `PhotoViewer.exe` with the compiler built into Windows |

## License

MIT License. Free to use, copy and modify.
