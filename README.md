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
- Can remember the OBS password, protected for the current Windows user.

## Integration with OSRP

OSRC controls the native [OBS Sport Replay Player (OSRP)](https://github.com/pokoto-byte/OBS-Sport-Replay-Player) plugin. OSRP must be installed in OBS for its source and replay controls to be available.

OSRC uses OBS WebSocket 5 to trigger the hotkeys registered by OSRP for the selected source. It does not require physical keyboard shortcuts to be assigned in OBS.

## Requirements

- Windows
- .NET 10 Desktop Runtime
- OBS Studio with OBS WebSocket 5
- OBS Sport Replay Player installed in OBS

Testing was performed with OBS Studio 33.0.3 x64 and OSRP v1.0.0. Compatibility with other versions has not been verified.

## Getting started

1. Start OBS Studio and make sure the OSRP plugin is installed and available in your scene or sources.
2. Enable and configure OBS WebSocket in OBS. Note the connection port and password, if authentication is enabled.
3. Start OSRC and open **SETUP**.
4. Enter the OBS host, port, and password. For OBS running on the same computer, the default host is `localhost` and the default port is `4455`.
5. Select **CONNECT** and wait for OSRC to discover available OSRP sources.
6. Select the OSRP source you want to control.
7. Use the replay buttons in the main window. Replay commands are available when the selected source is confirmed active.

## Status indicator

The indicator beside **SETUP** shows the OBS connection and selected source status:

- **Gray** — Disconnected from OBS.
- **Red** — Connected to OBS, but the selected OSRP source is inactive or its activity is unknown.
- **Green** — Connected to OBS and the selected OSRP source is confirmed active.

## Screenshots

> Screenshot placeholder: Main controller window.

> Screenshot placeholder: Settings window.

## Project status

Version 1.0.0. This is the first stable release.

## Disclaimer

OSRC is an independent project. It is not affiliated with or endorsed by OBS Studio or its developers.

## Credits

Created by Pokoto. Development was AI-assisted using Microsoft Copilot and GitHub Copilot.
