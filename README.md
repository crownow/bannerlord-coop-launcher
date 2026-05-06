# Bannerlord Coop Launcher

Bannerlord Coop Launcher is a custom co-op project for **Mount & Blade II: Bannerlord** built around three pieces:

- a custom Bannerlord module: `PersistentWorldMVP`
- a standalone authoritative world server
- a cross-platform launcher for install, host, join, invite, and friend-pack flows

This project is **not** a synchronized vanilla single-player campaign. It is a custom persistent-world experience designed to feel like a small-group shared campaign.

## What This Repository Contains

- `launcher/`
  - launcher source
  - install/update flow
  - host/join flow
  - invite and friend-pack generation
- `module/PersistentWorldMVP/`
  - the Bannerlord module payload
  - compiled DLL and C# source
- `server/`
  - the standalone persistent-world server
  - persistent save state
  - factions, threats, projects, contracts, and battle state
- `tools/`
  - bundle preparation utilities
- `docs/`
  - architecture notes and supporting documentation

## Current Gameplay Scope

The current implementation includes:

- a host-managed persistent world
- individual player lords, clans, roles, and personal holdings
- a shared company layer
- logistics, war room, threats, battles, projects, and contracts
- friend onboarding through invite files and friend packs
- launcher-driven installation and connection flow

## Current Limitations

- this is not a drop-in replacement for the native Bannerlord campaign
- combat still relies heavily on custom resolution and custom flow
- several systems are intentionally simplified for the prototype
- this should be treated as an experimental co-op project

## Requirements

### To Play

- Mount & Blade II: Bannerlord
- the same version of this project for every player

### To Host

- Python 3 for the standalone world server
- if players are outside the same local network:
  - port forwarding for `8787`
  - or a VPN such as Tailscale

### To Build Launcher Distributables

- macOS launcher build:
  - Python with working `tkinter`
  - PyInstaller
- Windows launcher build from macOS:
  - CrossOver or Wine
  - a Windows Python installation inside the bottle
  - PyInstaller installed in that Windows Python

## Quick Start

### Host A Campaign

1. Start the world server:

```bash
./run-server.sh
```

2. Start the launcher:

```bash
python3 launcher/app.py
```

or use the built macOS app:

```bash
open dist/PersistentWorldLauncher.app
```

3. In the launcher:

- open `Host`
- click `Use Local IP`
- click `Create Server`
- click `Install + Launch Host`

4. Then either:

- generate an invite file
- or generate a full friend pack

### Join A Friend

1. Start the launcher
2. Open `Join`
3. Import an invite file or paste the server URL manually
4. Click `Install + Connect`

## Friend Pack Flow

The intended “easy onboarding” flow is:

1. The host opens the launcher.
2. The host configures the server and launches the game.
3. The host opens `Friends`.
4. The host generates either:
   - an invite file
   - or a full friend pack
5. The friend receives the pack.
6. The friend launches the included launcher.
7. The friend clicks the one-click join action.
8. The launcher installs the module, writes the config, and launches the game.

## Building

### Build The Bannerlord Module

```bash
./build-module.sh
```

This script is intended for a macOS + CrossOver development setup and can be customized with:

- `BOTTLE_NAME`
- `CROSSOVER_WINE_BIN`
- `CSC_PATH`
- `BANNERLORD_GAME_DIR_WIN`

### Install The Module Into A Local Game

Native path:

```bash
TARGET_GAME_DIR="/path/to/Mount & Blade II Bannerlord" ./install-module.sh
```

CrossOver path:

```bash
BOTTLE_NAME="My Bottle" ./install-module.sh
```

### Build The macOS Launcher

```bash
./build-standalone-launcher.sh
```

### Build The Windows Launcher Executable

```bash
./build-windows-launcher.sh
```

Useful environment variables:

- `BOTTLE_NAME`
- `CROSSOVER_WINE_BIN`
- `WIN_PYTHON`
- `WIN_PYINSTALLER`
- `WIN_LAUNCHER_NAME`
- `WIN_BUILD_WORKDIR`
- `WIN_BUILD_SPECDIR`

### Prepare A Distribution Bundle

```bash
./prepare-launcher-bundle.sh
```

This generates:

- `bundle/PersistentWorldLauncher.app`
- `bundle/PersistentWorldLauncher-Windows/PersistentWorldLauncher.exe`
- payload data for the module and server

## Runtime Scripts

- `run-server.sh`
  - starts the standalone world server
- `run-persistent-world.sh`
  - launches Bannerlord through the original CrossOver development flow
- `write-launch-bat.sh`
  - writes the helper `.bat` used by that flow

## Repository Notes

- generated folders are intentionally ignored:
  - `build/`
  - `dist/`
  - `dist-windows/`
  - `bundle/`
  - `windows-build/`
- persistent save state is ignored:
  - `server/data/world-state.json`
- launcher local UI state is ignored:
  - `launcher/launcher_state.json`

## Recommended Development Loop

1. Change launcher, server, or module code.
2. Rebuild the module if C# changed.
3. Rebuild launcher distributables if launcher packaging changed.
4. Prepare a new bundle if you want to send it to players.
5. Test:
   - server startup
   - launcher startup
   - install flow
   - host flow
   - join flow
