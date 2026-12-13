# Changelog

## 1.0.0 (2026-12-13)
- Initial public release for *Disco Elysium: The Final Cut* (Steam build 23980936, BepInEx 6 IL2CPP x64).
- Added a native-styled circular replay icon button (`↻`) anchored inside the top-right corner of the dialogue filmstrip panel.
- Procedurally rendered anti-aliased sprite icon (zero font dependency; fully immune to `Q` / `L` instant Chinese/English language switching).
- Automatically follows the dialogue panel across all window modes, resolutions, and aspect ratios (Fullscreen / Borderless / Windowed, 16:9 / 16:10 / 21:9).
- Replays original in-game voiceover for NPCs, Narrator, and all 24 Skills without advancing dialogue, changing options, or altering game state.
- Added configurable dialogue hotkey (default: `R` during active dialogue) with subtle vermilion click/key feedback and 220ms anti-spam debounce.
- Added startup compatibility reflection check so future game updates degrade safely without crashing the game.
