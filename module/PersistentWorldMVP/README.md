# PersistentWorldMVP Module

`PersistentWorldMVP` is the Bannerlord module that plugs the custom persistent-world server into the game client.

It is responsible for:

- connecting the player to the external world server
- exposing the in-game hub, logistics, war-room, contracts, and project flows
- translating launcher profile data into the module config consumed by Bannerlord
- keeping the gameplay layer separate from the standalone host server and launcher

## Repository Role

This folder contains the distributable module payload that the launcher installs into:

```text
<Bannerlord>/Modules/PersistentWorldMVP
```

The module ships with:

- `SubModule.xml`
- the compiled client DLL
- the C# source used to rebuild the DLL
- module config data

## Runtime Dependencies

The module expects:

- Mount & Blade II: Bannerlord
- the standalone persistent-world server from this repository
- a generated `persistent-world-config.json` created by the launcher

## Config File

The launcher writes:

```text
Modules/PersistentWorldMVP/ModuleData/persistent-world-config.json
```

That file contains the player identity and server connection data, including:

- `serverBaseUrl`
- `playerKey`
- `displayName`
- `lordName`
- `clanName`
- `culture`
- `companyName`
- `playerRole`

## Rebuilding The DLL

The C# project targets `net472`.

The easiest rebuild path in this repository is:

```bash
./build-module.sh
```

That script is meant for a macOS + CrossOver development setup and can be customized with environment variables such as:

- `BOTTLE_NAME`
- `CROSSOVER_WINE_BIN`
- `CSC_PATH`
- `BANNERLORD_GAME_DIR_WIN`

The compiled output is expected at:

```text
module/PersistentWorldMVP/bin/Win64_Shipping_Client/PersistentWorldMVP.dll
```

## Current Scope

This is not the native Bannerlord campaign module. It is a custom module designed for the co-op persistent-world experience implemented in this repository.
