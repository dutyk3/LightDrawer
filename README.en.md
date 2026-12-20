# LightDrawer · 轻屉

A Windows desktop organizer with an auto-hiding sidebar, a middle-click radial launcher and ten built-in utilities.

[简体中文](README.md) · [License](LICENSE)

![LightDrawer desktop organizer](docs/drawer-en.png)
![Middle-click radial menu](docs/wheel-en.png)

## Getting started

1. Download `LightDrawer-v1.0.0-win-x64.zip` from **Releases**, extract it to a permanent folder and run `LightDrawer.exe`. The portable build is unsigned. It targets 64-bit Windows 10/11 with .NET Framework 4.8.
2. Hover over the middle of the primary screen’s right edge. Right-click a tab or the tray icon and select **语言 / Language → English**.
3. Drag a desktop shortcut onto a category. Click to launch it. Drag it back to an empty spot on your desktop to restore the icon.
4. Middle-click to open the quick wheel. Choose a slot to pin an app. Hover over **Tools** to expand the second ring. Right-click the tools sector to customize it. Press Esc to dismiss.
5. To preserve middle-click in other applications, change the wheel trigger to desktop only or button only.

## What changes on your PC

LightDrawer changes file attributes to hide desktop items you add. The originals stay in place. Public Desktop shortcut changes affect other users and may trigger a Windows permission prompt. Other folders are referenced without hiding the originals.

The tray menu lets you restore desktop icons and disable startup. Do both before quitting and removing the app. After an unexpected shutdown, reopen LightDrawer and use **Restore all desktop icons**. Settings under `%LOCALAPPDATA%\LightDrawer` may contain private paths. Never attach them to public issue reports.

The app works offline. Suggestions are optional and count launches made through LightDrawer locally. Screen tools work on the current monitor. Clipboard history opens the Windows panel.

## Build and test

From a 64-bit PowerShell session in the repository root, run `.\build.ps1 -Test`. The script uses the .NET Framework compiler and WPF assemblies included with the installed framework. It creates `dist\LightDrawer.exe`. Use `-StageOnly` if the distribution copy is running. Tests run in a Windows desktop session.

## License

Source available under the [LightDrawer Free Use and Noncommercial Distribution License](LICENSE). Free personal and everyday office use, including at companies. No monetization of the software or derivatives. Distribute only for free under the same terms, with corresponding source and build instructions for binaries. Mark modified versions clearly.
