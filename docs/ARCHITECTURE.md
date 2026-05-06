# Architecture

## Overview

This mode uses a classic authoritative-server architecture:

- the server owns the world state
- clients send intents
- the server validates intents and mutates the world
- clients render the latest accepted state

## Core Components

## 1. World Server

Responsibilities:

- keep the canonical world state in memory
- persist state to disk
- validate player actions
- advance world ticks
- resolve economy and ownership updates

Suggested runtime:

- Node.js for fast prototyping
- later can be rewritten in C# if tighter Bannerlord integration is needed

## 2. Bannerlord Client Module

Responsibilities:

- authenticate player identity for the session
- connect to the world server
- request and cache the latest snapshot
- replace or bypass native campaign UX with custom persistent-world UX
- convert player actions into server intents

## 3. Shared Protocol

The server and client should share a stable contract for:

- world snapshot
- player session
- intents
- action results
- tick updates

## MVP Data Model

## World

- `worldId`
- `tick`
- `timeOfDay`
- `season`
- `settlements`
- `parties`
- `players`

## Player

- `playerId`
- `displayName`
- `gold`
- `renown`
- `partyId`
- `currentSettlementId`

## Party

- `partyId`
- `ownerPlayerId`
- `locationNodeId`
- `troopCount`
- `cargo`
- `status`

## Settlement

- `settlementId`
- `name`
- `type`
- `ownerFactionId`
- `prosperity`
- `security`
- `food`
- `garrison`

## Network Flow

## Connect

1. Client opens module.
2. Client calls `POST /player/connect`.
3. Server creates or restores session.
4. Server returns world snapshot and player snapshot.

## Move Party

1. Client sends `POST /party/:id/move`.
2. Server validates ownership and route.
3. Server mutates party position.
4. Server returns updated state.

## Enter Settlement

1. Client sends `POST /settlement/:id/enter`.
2. Server validates location.
3. Server marks player as inside settlement.
4. Client opens custom settlement menu.

## Tick

Server can support:

- manual tick advancement during MVP
- later scheduled ticks every N seconds

Tick responsibilities:

- food drain
- prosperity updates
- simple market drift
- AI placeholder actions

## Why This Is Easier Than True Campaign Co-op

It avoids syncing:

- vanilla singleplayer save internals
- TaleWorlds campaign managers
- every native campaign event hook
- native battle transitions as authoritative campaign events

Instead, we build a narrower custom ruleset with deterministic server ownership.

## Expansion Path

After MVP:

1. Add faction ownership and influence.
2. Add caravan and village simulation.
3. Add battle instance creation.
4. Add reconnect and rollback tools.
5. Add admin commands and world moderation.

