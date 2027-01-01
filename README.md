# OBS Sport Replay Controller (OSRC)

## Introduction

OBS Sport Replay Controller (OSRC) is a compact Windows application created by Pokoto to control sports replays during OBS Studio live productions. It was originally used for inline hockey broadcasts and is shared as a personal tool with the OBS community.

## Main features

- Connects to OBS using OBS WebSocket 5.
- Discovers OBS Sport Replay Player (OSRP) inputs and lets you select a source.
- Provides seven replay controls: Play/Pause, Restart, Previous Frame, Next Frame, Instant Jump Backward 2s, Speed Down (-10%), and Speed Up (+10%).
- Shows whether the selected OSRP source is active.
- Uses a compact, dark sport-broadcast interface with rounded buttons.
- Supports drag-and-drop replay button reordering.
- Has a resizable main window and remembers its size between launches.
- Offers an Always on Top option.
- Provides connection and source selection in a separate Settings window.
- Can remember the OBS password, protected for the current Windows user using Windows DPAPI.
- Attempts to connect to OBS automatically at startup when the saved connection settings are valid.
- Includes a compact Replay Browser with animated previews and a persistent thumbnail cache.
- Uses a custom application icon.

## Integration with OSRP

OSRC controls the native [OBS Sport Replay Player (OSRP)](https://github.com/pokoto-byte/OBS-Sport-Replay-Player) plugin. OSRP must be installed in OBS for its source and replay controls to be available.

OSRC uses OBS WebSocket 5 to trigger the hotkeys registered by OSRP for the selected source. It does not require physical keyboard shortcuts to be assigned in OBS.

To load a previous replay selected in the Replay Browser, OSRC uses the `PokotoReplayPlayer` vendor's `LoadTemporaryReplay` request through OBS WebSocket. This feature requires a compatible OSRP v1.1.0 installation. Enable **Auto-play latest replay** for the selected OSRP source. OSRC must be connected to OBS, and the replay path must be accessible to both OSRC and OSRP. The compatible OSRP implementation requires a local-drive MP4 path on the OBS computer.

## Requirements

- Windows x64
- OBS Studio with OBS WebSocket 5
- A compatible OBS Sport Replay Player plugin installed in OBS

The planned self-contained Windows x64 release will include the .NET 10 Windows Desktop runtime, so it will not require a separate .NET installation. A framework-dependent build requires the .NET 10 Desktop Runtime.

Previous testing was performed with OBS Studio 33.0.3 x64 and OSRP v1.0.0. This does not establish support for loading selected previous replays, which requires compatible OSRP v1.1.0 functionality.

## Getting started

1. Start OBS Studio and make sure the OSRP plugin is installed and available in your scene or sources.
2. Enable and configure OBS WebSocket in OBS. Note the connection port and password, if authentication is enabled.
3. Start OSRC and open **SETUP**.
4. Enter the OBS host, port, and password. For OBS running on the same computer, the default host is `localhost` and the default port is `4455`.
5. Select **CONNECT** and wait for OSRC to discover available OSRP sources.
6. Select the OSRP source you want to control.
7. Use the replay buttons in the main window. Replay commands are available when the selected source is confirmed active.

OSRC also attempts to connect automatically at startup when its saved connection settings are valid. If the attempt fails, open **SETUP** and connect manually.

## Replay Browser

Open **REPLAY BROWSER** to view up to five MP4 files from the top level of the replay directory. The compact browser offers four sorting options: date newest first, date oldest first, filename A-Z, and filename Z-A. The selected sort order and browser dimensions are remembered, and the **INFO** column can be resized.

The browser discovers a usable directory from OBS or a previously available directory. You can also configure a **Replay Folder** in **SETUP** as a fallback when those directories are unavailable; it does not override successful discovery.

Each available animated preview uses three JPEG frames at 25%, 50%, and 75% of the replay. Up to five previews animate in sync, changing frame every second. Thumbnails are extracted asynchronously and sequentially with FFmpeg and stored in a persistent cache. If a preview cannot be generated, a placeholder remains.

Single-click a preview or double-click its **INFO** cell to request that OSRP load the replay. An accepted request does not necessarily mean decoding has finished. The selected-replay requirements described above apply.

## FFmpeg and source builds

The planned release package will include a minimal FFmpeg build for generating thumbnails. It supports H.264 video in MP4 files for this purpose; other video codecs are not guaranteed to generate previews. This limitation describes thumbnail generation, not OSRP's playback capabilities.

To build OSRC from source, install the .NET 10 SDK and Visual Studio or compatible build tools. The source repository does not include `ffmpeg.exe` or `ffprobe.exe`; developers must supply compatible versions in the project's `OBS-Sport-Replay-Controller/tools` directory.

## Status indicator

The indicator beside **SETUP** shows the OBS connection and selected source status:

- **Gray** — Disconnected from OBS.
- **Red** — Connected to OBS, but the selected OSRP source is inactive or its activity is unknown.
- **Green** — Connected to OBS and the selected OSRP source is confirmed active.

## Screenshots

> Screenshot placeholder: Main controller window.

> Screenshot placeholder: Settings window.

## Project status

The current public release is v1.0.0, the first stable release. Version 1.1.0 is upcoming and has not yet been published.

## License and third-party software

OSRC is licensed under the [MIT License](LICENSE). Copyright (c) 2027 Pokoto.

FFmpeg is separate third-party software licensed under LGPL version 3 or later and has separate license and source-distribution terms. The FFmpeg redistribution materials are still being prepared and reviewed; no claim of completed compliance is made.

### Open Source Acknowledgements

OBS Sport Replay Controller (OSRC) is an independent project developed by Pokoto.

This project uses and integrates open-source technologies, including:

- OBS Studio, through its WebSocket interface.
- FFmpeg and FFprobe, for replay preview generation and video processing. The bundled FFmpeg tools use libraries licensed under GNU LGPL version 3 or later.
- OBS Sport Replay Player (OSRP), an independent companion project for replay playback.

OSRC is distributed under the MIT License.

FFmpeg and other third-party components remain subject to their respective licenses. Copyright notices, license texts, third-party acknowledgements, and FFmpeg source information are provided with the distribution.

OSRC is not affiliated with or endorsed by the OBS Project or the FFmpeg developers.

## Disclaimer

OSRC is an independent project. It is not affiliated with or endorsed by OBS Studio or its developers.

## Credits

Created by Pokoto. Development was AI-assisted using Microsoft Copilot and GitHub Copilot.
