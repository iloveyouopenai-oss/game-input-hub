# Game Input Hub

**I pressed Shift five times to sprint. Windows asked if I wanted Sticky Keys.**

A portable Windows utility for players who switch between games and multilingual chat. Keep your keyboard in English while you play, press **F8** to type in your usual language, then press it again to pick up where you left off.

**[Download for Windows x64 · 134 KiB](https://github.com/iloveyouopenai-oss/game-input-hub/releases/latest/download/GameInputHub.exe)** &nbsp; · &nbsp; [简体中文](README.zh-CN.md) &nbsp; · &nbsp; [Release notes & checksum](https://github.com/iloveyouopenai-oss/game-input-hub/releases/latest) &nbsp; · &nbsp; [MIT](LICENSE)

![Game Input Hub demo showing Enable all, disabling just the clicker, pausing with F8, and restoring the other three controls](docs/demo.gif)

## Pick what gets in your way

| What happened | Switch to turn on | What changes |
| --- | --- | --- |
| Your IME starts composing text when you press WASD | **Lock English input** | Keeps the US English layout active without removing your other languages. |
| Five quick taps of Shift interrupt a sprint | **Block Sticky Keys prompt** | Temporarily disables the five-Shift shortcut. Normal Shift presses still reach the game. |
| Your thumb hits the Windows key | **Block Windows keys** | Blocks both Win keys and common Win shortcuts. |
| An action takes dozens of left clicks | **Side button clicker** | Hold either standard mouse side button for 15 left clicks per second by default. Release it or switch windows to stop. |

**Keyboard only?** Leave the clicker off. All four switches start off, and each works independently. **Enable all** turns on all four, including the clicker.

## First run

1. Download and open `GameInputHub.exe`. It's a single file for 64-bit Windows with .NET Framework 4.8. No installer or account is required.
2. Turn on the controls you want. They apply across windows, including the desktop. Minimize to keep the app in the system tray.
3. Press **F8** before chatting or using Windows shortcuts. Press it again to restore your selection. **Disable all** clears the selection.
4. Double-click the tray icon to reopen the window. Close it normally to stop the clicker and restore the keyboard layout and shortcut settings.

<details>
<summary><strong>Settings, screenshots and a 10-second click test</strong></summary>

Open **Settings & test**. Choose side button 1, side button 2, or either. Set a target of 5–30 clicks per second and choose Hold or Toggle. You can also change the pause shortcut to F6–F10 or turn it off.

With the clicker enabled, move the pointer over **Click test** and hold a side button. The readout counts left button presses received in the last second. Release the button and the counter should fall to zero. The input box below lets you check the keyboard layout.

<p align="center">
  <img src="docs/hub-en.png" width="46%" alt="Four independent switches on the English home screen">
  <img src="docs/prefs-en.png" width="46%" alt="Click speed, trigger button, pause shortcut and test area">
</p>

Choose **中文** in the title bar for Simplified Chinese. UI language is independent of the input lock.

</details>

## What the app touches

- The English lock checks the foreground layout and uses Windows text services to request US English. The keyboard hook filters the left and right Windows keys. It does not save keystrokes or test text.
- The clicker polls `XButton1` and `XButton2` and sends left-button events through `SendInput`. The original side-button events still pass through. It doesn't read game memory.
- Preferences live in `%LOCALAPPDATA%\GameInputHub\options.ini`. There's no telemetry or sign-in. Closing normally restores temporary changes. A forced shutdown can interrupt that cleanup.

Some system shortcuts can still work, including [Xbox Game Bar shortcuts](https://learn.microsoft.com/en-us/windows/win32/dxtecharts/disabling-shortcut-keys-in-games). An existing Sticky Keys accessibility session is left alone. Remapped buttons, elevated windows and game input policies can affect results. **Check a game's rules before enabling macros.** You can use the keyboard features on their own.

## Build and check

On x64 Windows with .NET Framework 4.8 and WPF, run these commands from the repository root in PowerShell.

```powershell
.\build.bat
.\build.bat check
```

The first command builds `GameInputHub.exe` with the Windows .NET Framework compiler. The second runs the Win-key filter checks and simulated click timing, release and focus-change tests. It does not send real mouse clicks.

Found an IME or keyboard layout that behaves differently? [Open an issue](https://github.com/iloveyouopenai-oss/game-input-hub/issues/new) with the Windows build, input method and steps to reproduce. English and Chinese reports are welcome.

Built from [Game Input Lock](https://github.com/iloveyouopenai-oss/game-input-lock) and [GTA Mouse Macro](https://github.com/iloveyouopenai-oss/gta-mouse-macro). Exit the standalone utilities before using the combined app.

[Contributing](CONTRIBUTING.md) · [MIT license](LICENSE)
