[README.md](https://github.com/user-attachments/files/37012831/README.md)
# Ayzen External

External memory-based aimbot, triggerbot, ragebot and ESP tool for Roblox Rivals (Windows, C# / .NET Framework 4.x).

No screen capture and no AI: aim, trigger, rage and silent targets are read from real Roblox memory ESP data.

## Features

- **Aimbot** — FOV-based memory aimbot with smoothing, max step per tick, aim point (torso / head) and wall check.
- **Triggerbot** — hold-to-shoot trigger with configurable delay and output.
- **Ragebot** — automatic target selection with teleport on target switch.
- **ESP** — box / name / distance / health / team / skeleton overlay with per-player selection; teams are filtered automatically unless manual selection is enabled.
- **Silent Aim** — independent silent aim with FOV, curved bullet tracers and key bind.
- **Fly** — AZERTY defaults (`Z / Q / S / D`, Space up, Ctrl down), toggle/stop keys and speed control.
- **HUD** — in-game overlay with live status and optional streamproof mode.
- **Themes** — Hello Kitty / kawaii pink UI.
- **Languages** — Français, English, 中文, हिन्दी, Español, العربية, বাংলা, Português, Русский, اردو.
- **Configurations** — profiles saved in `config\`, save as with a custom name, import, export, switch and delete. `config.ini` stays the base profile.

## Requirements

- Windows 10 / 11 x64
- .NET Framework 4.x (`C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`)
- Roblox Player running Rivals

## Build

```bat
build.bat
```

Output: `AyzenExternal.exe` next to the sources.

## Usage

1. Run `AyzenExternal.exe`. The window opens centered in front.
2. Start Roblox and join a Rivals match.
3. Use the language dropdown in the header to change the UI language.
4. Configure features in the tabs, then save with **Enregistrer** (`config.ini`) or **Sauvegarder sous** (named profile in `config\`).
5. Default keys: `F1` pause, `F2` fly toggle, `ESC` fly stop, `F3` teleport. All keys can be rebound in the TOUCHES tab.

## Files

| File | Purpose |
| --- | --- |
| `AyzenExternal.exe` | Built application |
| `config.ini` | Base configuration |
| `config\` | Saved profiles (`*.ini`) |
| `esp_offsets.ini` | Memory offsets used by the ESP reader |

## Notes

- Profiles in the legacy `configs\` folder are still listed for backward compatibility.
- `esp_offsets.ini` is resolved next to the active config and from the parent folder, so profiles stored in `config\` keep working.
- KiciaHook is not used.
