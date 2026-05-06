#!/usr/bin/env python3
import json
import os
import threading
from copy import deepcopy
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from urllib.parse import urlparse


BASE_DIR = Path(__file__).resolve().parent
DATA_DIR = BASE_DIR.parent / "data"
STATE_PATH = DATA_DIR / "world-state.json"
HOST = os.environ.get("HOST", "0.0.0.0")
PORT = int(os.environ.get("PORT", "8787"))
LOCK = threading.RLock()
START_SETTLEMENT_ID = "s-town-zeonica"
ITEM_CATALOG = {
    "medicine": {"name": "Medicine", "cost": 40},
    "tools": {"name": "Tools", "cost": 28},
    "weapons": {"name": "Weapons", "cost": 55},
    "horses": {"name": "Horses", "cost": 70},
}
PROJECT_TEMPLATES = {
    "fortification_program": {
        "name": "Fortification Program",
        "description": "Strengthen company holdings with walls, security and stronger garrisons.",
        "requirements": {"gold": 1200, "tools": 12},
    },
    "supply_network": {
        "name": "Supply Network",
        "description": "Improve shared food reserves and logistics across company settlements.",
        "requirements": {"gold": 900, "food": 90, "horses": 6},
    },
    "armory_drive": {
        "name": "Armory Drive",
        "description": "Stockpile weapons and war supplies for future wars.",
        "requirements": {"gold": 1000, "weapons": 12, "warSupplies": 24},
    },
    "recovery_corps": {
        "name": "Recovery Corps",
        "description": "Field healers and workers to stabilize crisis-hit holdings.",
        "requirements": {"gold": 850, "medicine": 10, "tools": 8},
    },
}


def create_default_world():
    return {
        "worldId": "persistent-world-mvp",
        "tick": 0,
        "timeOfDay": "day",
        "season": "summer",
        "campaignStatus": "active",
        "campaignOutcome": None,
        "campaignMessage": "Build a strong company and hold the realm together.",
        "nextId": 1,
        "events": [],
        "locks": [],
        "battles": [],
        "warbands": [],
        "responseChains": [],
        "projects": [],
        "rivalFactions": [
            {
                "factionId": "rival-frontier",
                "name": "Frontier Host",
                "strength": 100,
                "aggression": 2,
                "phase": "probing",
                "arcStage": "testing_borders",
                "campaignObjective": "Probe the frontier and isolate weak holdings.",
                "arcProgress": 0,
                "targetSettlementId": None,
                "currentTargetName": None,
                "grudgeTargetType": None,
                "grudgeTargetId": None,
                "grudgeTargetName": None,
                "grudgeScore": 0,
                "grudges": [],
                "lastActionTick": -9999,
            },
            {
                "factionId": "bandit-league",
                "name": "Black Banner League",
                "strength": 85,
                "aggression": 1,
                "phase": "raiding",
                "arcStage": "extortion",
                "campaignObjective": "Break local defenses and extort border towns.",
                "arcProgress": 0,
                "targetSettlementId": None,
                "currentTargetName": None,
                "grudgeTargetType": None,
                "grudgeTargetId": None,
                "grudgeTargetName": None,
                "grudgeScore": 0,
                "grudges": [],
                "lastActionTick": -9999,
            },
        ],
        "contracts": [],
        "goals": [],
        "companies": [],
        "players": [],
        "parties": [],
        "settlements": [
            {
                "settlementId": "s-castle-ostican",
                "name": "Ostican Castle",
                "type": "castle",
                "ownerFactionId": "empire-south",
                "ownerPlayerId": None,
                "ownerCompanyId": None,
                "prosperity": 1500,
                "security": 52,
                "food": 84,
                "garrison": 125,
                "militia": 48,
                "treasury": 520,
            },
            {
                "settlementId": "s-town-zeonica",
                "name": "Zeonica",
                "type": "town",
                "ownerFactionId": "empire-south",
                "ownerPlayerId": None,
                "ownerCompanyId": None,
                "prosperity": 5000,
                "security": 60,
                "food": 120,
                "garrison": 180,
                "militia": 80,
                "treasury": 1200,
            },
            {
                "settlementId": "s-town-poros",
                "name": "Poros",
                "type": "town",
                "ownerFactionId": "empire-south",
                "ownerPlayerId": None,
                "ownerCompanyId": None,
                "prosperity": 4200,
                "security": 55,
                "food": 110,
                "garrison": 150,
                "militia": 65,
                "treasury": 900,
            },
            {
                "settlementId": "s-castle-onnica",
                "name": "Onnica Castle",
                "type": "castle",
                "ownerFactionId": "empire-south",
                "ownerPlayerId": None,
                "ownerCompanyId": None,
                "prosperity": 1400,
                "security": 50,
                "food": 80,
                "garrison": 120,
                "militia": 45,
                "treasury": 500,
            },
            {
                "settlementId": "s-castle-thracora",
                "name": "Thracora Castle",
                "type": "castle",
                "ownerFactionId": "empire-north",
                "ownerPlayerId": None,
                "ownerCompanyId": None,
                "prosperity": 1525,
                "security": 53,
                "food": 82,
                "garrison": 122,
                "militia": 46,
                "treasury": 515,
            },
            {
                "settlementId": "s-town-onira",
                "name": "Onira",
                "type": "town",
                "ownerFactionId": "empire-south",
                "ownerPlayerId": None,
                "ownerCompanyId": None,
                "prosperity": 4600,
                "security": 58,
                "food": 115,
                "garrison": 155,
                "militia": 60,
                "treasury": 950,
            },
            {
                "settlementId": "s-town-danustica",
                "name": "Danustica",
                "type": "town",
                "ownerFactionId": "empire-south",
                "ownerPlayerId": None,
                "ownerCompanyId": None,
                "prosperity": 4100,
                "security": 54,
                "food": 108,
                "garrison": 148,
                "militia": 57,
                "treasury": 880,
            },
            {
                "settlementId": "s-town-lycaron",
                "name": "Lycaron",
                "type": "town",
                "ownerFactionId": "empire-north",
                "ownerPlayerId": None,
                "ownerCompanyId": None,
                "prosperity": 4700,
                "security": 61,
                "food": 122,
                "garrison": 165,
                "militia": 70,
                "treasury": 1025,
            },
            {
                "settlementId": "s-town-jalmarys",
                "name": "Jalmarys",
                "type": "town",
                "ownerFactionId": "empire-north",
                "ownerPlayerId": None,
                "ownerCompanyId": None,
                "prosperity": 3900,
                "security": 52,
                "food": 103,
                "garrison": 142,
                "militia": 54,
                "treasury": 810,
            },
            {
                "settlementId": "s-town-lageta",
                "name": "Lageta",
                "type": "town",
                "ownerFactionId": "empire-west",
                "ownerPlayerId": None,
                "ownerCompanyId": None,
                "prosperity": 4800,
                "security": 63,
                "food": 125,
                "garrison": 170,
                "militia": 74,
                "treasury": 1080,
            },
            {
                "settlementId": "s-town-rhotae",
                "name": "Rhotae",
                "type": "town",
                "ownerFactionId": "empire-west",
                "ownerPlayerId": None,
                "ownerCompanyId": None,
                "prosperity": 4300,
                "security": 56,
                "food": 112,
                "garrison": 150,
                "militia": 59,
                "treasury": 905,
            },
        ],
    }


def ensure_world_defaults(world):
    world.setdefault("nextId", 1)
    world.setdefault("events", [])
    world.setdefault("locks", [])
    world.setdefault("battles", [])
    world.setdefault("warbands", [])
    world.setdefault("responseChains", [])
    world.setdefault("projects", [])
    world.setdefault("rivalFactions", [])
    world.setdefault("contracts", [])
    world.setdefault("goals", [])
    world.setdefault("campaignStatus", "active")
    world.setdefault("campaignOutcome", None)
    world.setdefault("campaignMessage", "Build a strong company and hold the realm together.")
    world.setdefault("companies", [])
    world.setdefault("players", [])
    world.setdefault("parties", [])
    world.setdefault("settlements", [])
    default_settlement_map = {
        settlement["settlementId"]: settlement
        for settlement in create_default_world()["settlements"]
    }
    existing_ids = {settlement.get("settlementId") for settlement in world["settlements"]}
    for settlement_id, settlement in default_settlement_map.items():
        if settlement_id not in existing_ids:
            world["settlements"].append(deepcopy(settlement))
    for settlement in world["settlements"]:
        settlement.setdefault("ownerPlayerId", None)
        settlement.setdefault("ownerCompanyId", None)
        settlement.setdefault("militia", 40)
        settlement.setdefault("treasury", 500)
        settlement.setdefault("wallLevel", 1)
        settlement.setdefault("granaryLevel", 1)
        settlement.setdefault("barracksLevel", 1)
        settlement.setdefault("marketLevel", 1)
        settlement.setdefault("threatLevel", 0)
        settlement.setdefault("lastRaidTick", -9999)
    for player in world["players"]:
        player.setdefault("playerKey", player.get("displayName"))
        player.setdefault("ownedSettlementIds", [])
        player.setdefault("lastCollectedTick", 0)
        player.setdefault("food", 30)
        player.setdefault("warSupplies", 0)
        player.setdefault("companyId", None)
        player.setdefault("title", "Lord")
        player.setdefault("lordName", player.get("displayName"))
        player.setdefault("clanName", f"House {player.get('displayName', 'Unknown')}")
        player.setdefault("culture", "empire")
        player.setdefault("playerRole", "marshal")
        player.setdefault("homeSettlementId", player.get("currentSettlementId"))
        player.setdefault("inventory", {"medicine": 2, "tools": 2, "weapons": 1, "horses": 1})
        player.setdefault("roleObjectiveTitle", "")
        player.setdefault("roleObjectiveCurrent", 0)
        player.setdefault("roleObjectiveTarget", 0)
        player.setdefault("roleObjectiveCompleted", False)
    for party in world["parties"]:
        party.setdefault("speed", 1)
        party.setdefault("cargoFood", 30)
    for company in world["companies"]:
        company.setdefault("memberPlayerIds", [])
        company.setdefault("ownedSettlementIds", [])
        company.setdefault("treasury", 0)
        company.setdefault("sharedFood", 0)
        company.setdefault("warSupplies", 0)
        company.setdefault("itemStorage", {})
        company.setdefault("renown", 0)

    if not world["rivalFactions"]:
        world["rivalFactions"] = deepcopy(create_default_world()["rivalFactions"])
    else:
        for faction in world["rivalFactions"]:
            faction.setdefault("strength", 100)
            faction.setdefault("aggression", 1)
            faction.setdefault("phase", "probing")
            faction.setdefault("arcStage", "testing_borders")
            faction.setdefault("campaignObjective", "Pressure the frontier.")
            faction.setdefault("arcProgress", 0)
            faction.setdefault("targetSettlementId", None)
            faction.setdefault("currentTargetName", None)
            faction.setdefault("grudgeTargetType", None)
            faction.setdefault("grudgeTargetId", None)
            faction.setdefault("grudgeTargetName", None)
            faction.setdefault("grudgeScore", 0)
            faction.setdefault("grudges", [])
            faction.setdefault("lastActionTick", -9999)

    if not world["goals"]:
        world["goals"] = [
            {
                "goalId": "goal-company-holdings",
                "title": "Hold 3 shared company settlements",
                "description": "Transfer and keep three settlements under company control.",
                "kind": "company_holdings",
                "target": 3,
                "current": 0,
                "completed": False,
            },
            {
                "goalId": "goal-company-renown",
                "title": "Reach 150 company renown",
                "description": "Grow your shared company into a recognized regional power.",
                "kind": "company_renown",
                "target": 150,
                "current": 0,
                "completed": False,
            },
        ]

    for project in world["projects"]:
        project.setdefault("status", "active")
        project.setdefault("templateId", "fortification_program")
        project.setdefault("name", PROJECT_TEMPLATES.get(project.get("templateId"), {}).get("name", project.get("name", "Project")))
        project.setdefault("description", PROJECT_TEMPLATES.get(project.get("templateId"), {}).get("description", ""))
        project.setdefault("requirements", deepcopy(PROJECT_TEMPLATES.get(project.get("templateId"), {}).get("requirements", {})))
        project.setdefault("progress", {})
        project.setdefault("startedTick", 0)
        project.setdefault("completedTick", None)


def load_world():
    DATA_DIR.mkdir(parents=True, exist_ok=True)
    if not STATE_PATH.exists():
        world = create_default_world()
        save_world(world)
        return world
    with STATE_PATH.open("r", encoding="utf-8") as fh:
        world = json.load(fh)
    ensure_world_defaults(world)
    return world


def save_world(world):
    DATA_DIR.mkdir(parents=True, exist_ok=True)
    with STATE_PATH.open("w", encoding="utf-8") as fh:
        json.dump(world, fh, indent=2, ensure_ascii=False)


WORLD = load_world()


def reset_world():
    fresh = create_default_world()
    ensure_world_defaults(fresh)
    WORLD.clear()
    WORLD.update(fresh)
    append_event(
        "campaign_reset",
        "A new persistent world campaign has begun.",
        {},
    )
    save_world(WORLD)


def next_id(prefix):
    value = f"{prefix}-{WORLD['nextId']}"
    WORLD["nextId"] += 1
    return value


def get_player(player_id):
    return next((player for player in WORLD["players"] if player["playerId"] == player_id), None)


def get_party(party_id):
    return next((party for party in WORLD["parties"] if party["partyId"] == party_id), None)


def get_settlement(settlement_id):
    return next((settlement for settlement in WORLD["settlements"] if settlement["settlementId"] == settlement_id), None)


def get_company(company_id):
    return next((company for company in WORLD["companies"] if company["companyId"] == company_id), None)


def get_company_by_name(company_name):
    return next((company for company in WORLD["companies"] if company["name"].lower() == company_name.lower()), None)


def get_start_settlement():
    return get_settlement(START_SETTLEMENT_ID)


def get_contract(contract_id):
    return next((contract for contract in WORLD["contracts"] if contract["contractId"] == contract_id), None)


def get_battle(battle_id):
    return next((battle for battle in WORLD.get("battles", []) if battle["battleId"] == battle_id), None)


def get_open_battle_at_settlement(settlement_id):
    return next(
        (
            battle for battle in WORLD.get("battles", [])
            if battle.get("settlementId") == settlement_id and battle.get("status") == "open"
        ),
        None,
    )


def create_raid_battle(settlement, raid_strength):
    owner_player_id = settlement.get("ownerPlayerId")
    owner_player = get_player(owner_player_id) if owner_player_id else None
    owner_company_id = settlement.get("ownerCompanyId") or (owner_player.get("companyId") if owner_player else None)
    battle = {
        "battleId": next_id("battle"),
        "battleType": "raid",
        "settlementId": settlement["settlementId"],
        "settlementName": settlement["name"],
        "status": "open",
        "createdTick": WORLD["tick"],
        "createdByPlayerId": None,
        "attackerCompanyId": None,
        "attackerFactionName": "Raiders",
        "attackerNpcPower": int(raid_strength),
        "defenderCompanyId": owner_company_id,
        "defenderPlayerId": owner_player_id,
        "attackerPlayerIds": [],
        "defenderPlayerIds": [owner_player_id] if owner_player_id else [],
        "attackerReadyPlayerIds": [],
        "defenderReadyPlayerIds": [owner_player_id] if owner_player_id else [],
        "winnerSide": None,
        "resolvedTick": None,
    }
    WORLD.setdefault("battles", []).append(battle)
    append_event(
        "raid_battle_started",
        f"Raiders are attacking {settlement['name']}. Defenders can assemble now.",
        {"settlementId": settlement["settlementId"], "battleId": battle["battleId"], "raidStrength": int(raid_strength)},
    )
    return battle


def create_warband_assault_battle(settlement, warband):
    owner_player_id = settlement.get("ownerPlayerId")
    owner_player = get_player(owner_player_id) if owner_player_id else None
    owner_company_id = settlement.get("ownerCompanyId") or (owner_player.get("companyId") if owner_player else None)
    battle = {
        "battleId": next_id("battle"),
        "battleType": "warband_assault",
        "settlementId": settlement["settlementId"],
        "settlementName": settlement["name"],
        "status": "open",
        "createdTick": WORLD["tick"],
        "createdByPlayerId": None,
        "attackerCompanyId": None,
        "attackerFactionName": warband["name"],
        "attackerNpcPower": int(warband.get("power", 0)),
        "defenderCompanyId": owner_company_id,
        "defenderPlayerId": owner_player_id,
        "attackerPlayerIds": [],
        "defenderPlayerIds": [owner_player_id] if owner_player_id else [],
        "attackerReadyPlayerIds": [],
        "defenderReadyPlayerIds": [owner_player_id] if owner_player_id else [],
        "winnerSide": None,
        "resolvedTick": None,
        "warbandId": warband["warbandId"],
    }
    WORLD.setdefault("battles", []).append(battle)
    warband["status"] = "engaged"
    warband["battleId"] = battle["battleId"]
    warband["lastActionTick"] = WORLD["tick"]
    append_event(
        "warband_assault_started",
        f"{warband['name']} is assaulting {settlement['name']}. Rally defenders now.",
        {"settlementId": settlement["settlementId"], "battleId": battle["battleId"], "warbandId": warband["warbandId"]},
    )
    return battle


def resolve_raid_battle(battle):
    settlement = get_settlement(battle["settlementId"])
    if not settlement:
        return False

    attacker_power = int(battle.get("attackerNpcPower", 0))
    defender_power = max(
        0,
        int(settlement.get("garrison", 0)) * 8
        + int(settlement.get("militia", 0)) * 5
        + int(settlement.get("security", 0)) * 10,
    )
    defender_parties = []
    for joined_id in battle.get("defenderPlayerIds", []):
        joined_player = get_player(joined_id)
        joined_party = get_party(joined_player.get("partyId")) if joined_player else None
        if joined_player and joined_party:
            defender_parties.append((joined_player, joined_party))
            contribution = int(joined_party.get("troopCount", 0)) * 9 + int(joined_player.get("renown", 0)) * 2
            contribution += int(joined_player.get("warSupplies", 0)) * 10
            defender_power += contribution

    defender_victory = defender_power >= attacker_power
    raid_damage = max(5, attacker_power // 8)

    for joined_player, joined_party in defender_parties:
        supply_spent = min(3, int(joined_player.get("warSupplies", 0)))
        joined_player["warSupplies"] = max(0, int(joined_player.get("warSupplies", 0)) - supply_spent)
        losses = max(1, raid_damage // 5)
        if defender_victory:
            losses = max(1, losses - min(1, supply_spent))
            joined_player["renown"] += 4
        joined_party["troopCount"] = max(1, int(joined_party.get("troopCount", 0)) - losses)

    if defender_victory:
        settlement["threatLevel"] = max(0, int(settlement.get("threatLevel", 0)) - 4)
        settlement["security"] = min(100, int(settlement.get("security", 0)) + 3)
        settlement["militia"] = min(500, int(settlement.get("militia", 0)) + 2)
        battle["winnerSide"] = "defenders"
        chain = get_response_chain_by_battle(battle.get("battleId"))
        advance_response_chain(chain, settlement=settlement, battle=battle)
        for joined_player, _ in defender_parties:
            update_rival_grudge("bandit-league", "player", joined_player["playerId"], joined_player.get("lordName") or joined_player["displayName"], 2)
            if joined_player.get("companyId"):
                company = get_company(joined_player["companyId"])
                if company:
                    update_rival_grudge("bandit-league", "company", company["companyId"], company["name"], 1)
        append_event(
            "raid_defended",
            f"{settlement['name']} held against the raiders.",
            {"battleId": battle["battleId"], "settlementId": settlement["settlementId"]},
        )
    else:
        settlement["food"] = max(0, settlement["food"] - (raid_damage // 2))
        settlement["treasury"] = max(0, settlement["treasury"] - (raid_damage * 6))
        settlement["prosperity"] = max(200, settlement["prosperity"] - (raid_damage * 4))
        settlement["security"] = max(0, settlement["security"] - max(2, raid_damage // 3))
        settlement["militia"] = max(0, settlement["militia"] - max(1, raid_damage // 4))
        settlement["garrison"] = max(0, settlement["garrison"] - max(1, raid_damage // 5))
        settlement["threatLevel"] = max(0, settlement["threatLevel"] - 2)
        settlement["lastRaidTick"] = WORLD["tick"]
        if settlement.get("ownerPlayerId"):
            owner = get_player(settlement["ownerPlayerId"])
            if owner:
                update_rival_grudge("bandit-league", "player", owner["playerId"], owner.get("lordName") or owner["displayName"], 3)
                if owner.get("companyId"):
                    company = get_company(owner["companyId"])
                    if company:
                        update_rival_grudge("bandit-league", "company", company["companyId"], company["name"], 2)
        battle["winnerSide"] = "attackers"
        append_event(
            "raid_battle_lost",
            f"Raiders broke through at {settlement['name']}. The holding suffered damage.",
            {"battleId": battle["battleId"], "settlementId": settlement["settlementId"], "damage": raid_damage},
        )

    battle["status"] = "resolved"
    battle["resolvedTick"] = WORLD["tick"]
    return True


def resolve_warband_assault_battle(battle):
    settlement = get_settlement(battle["settlementId"])
    if not settlement:
        return False

    attacker_power = int(battle.get("attackerNpcPower", 0))
    defender_power = max(
        0,
        int(settlement.get("garrison", 0)) * 8
        + int(settlement.get("militia", 0)) * 5
        + int(settlement.get("security", 0)) * 10,
    )
    defender_parties = []
    for joined_id in battle.get("defenderPlayerIds", []):
        joined_player = get_player(joined_id)
        joined_party = get_party(joined_player.get("partyId")) if joined_player else None
        if joined_player and joined_party:
            defender_parties.append((joined_player, joined_party))
            contribution = int(joined_party.get("troopCount", 0)) * 9 + int(joined_player.get("renown", 0)) * 2
            contribution += int(joined_player.get("warSupplies", 0)) * 10
            if normalize_role(joined_player.get("playerRole")) == "marshal":
                contribution += 20
            defender_power += contribution

    defender_victory = defender_power >= attacker_power
    damage = max(8, attacker_power // 10)

    for joined_player, joined_party in defender_parties:
        supply_spent = min(4, int(joined_player.get("warSupplies", 0)))
        joined_player["warSupplies"] = max(0, int(joined_player.get("warSupplies", 0)) - supply_spent)
        losses = max(1, damage // 6)
        if defender_victory:
            losses = max(1, losses - min(2, supply_spent // 2))
            joined_player["renown"] += 6
            joined_player["gold"] += 60
        joined_party["troopCount"] = max(1, int(joined_party.get("troopCount", 0)) - losses)

    warband_id = battle.get("warbandId")
    warband = next((item for item in WORLD.get("warbands", []) if item.get("warbandId") == warband_id), None)

    if defender_victory:
        settlement["threatLevel"] = max(0, int(settlement.get("threatLevel", 0)) - 5)
        settlement["security"] = min(100, int(settlement.get("security", 0)) + 4)
        battle["winnerSide"] = "defenders"
        chain = get_response_chain_by_battle(battle.get("battleId"))
        advance_response_chain(chain, settlement=settlement, battle=battle)
        faction_id = (warband or {}).get("originFactionId") or "rival-frontier"
        faction = next((item for item in WORLD.get("rivalFactions", []) if item.get("factionId") == faction_id), None)
        if faction:
            faction["strength"] = max(35, int(faction.get("strength", 100)) - 8)
        for joined_player, _ in defender_parties:
            update_rival_grudge(faction_id, "player", joined_player["playerId"], joined_player.get("lordName") or joined_player["displayName"], 3)
            if joined_player.get("companyId"):
                company = get_company(joined_player["companyId"])
                if company:
                    update_rival_grudge(faction_id, "company", company["companyId"], company["name"], 2)
        append_event(
            "warband_repelled",
            f"{settlement['name']} repelled {battle.get('attackerFactionName') or 'an enemy warband'}.",
            {"battleId": battle["battleId"], "settlementId": settlement["settlementId"], "warbandId": warband_id},
        )
    else:
        settlement["food"] = max(0, settlement["food"] - (damage // 2))
        settlement["treasury"] = max(0, settlement["treasury"] - (damage * 8))
        settlement["prosperity"] = max(200, settlement["prosperity"] - (damage * 5))
        settlement["security"] = max(0, settlement["security"] - max(3, damage // 2))
        settlement["militia"] = max(0, settlement["militia"] - max(1, damage // 4))
        settlement["garrison"] = max(0, settlement["garrison"] - max(1, damage // 5))
        settlement["threatLevel"] = min(10, max(2, int(settlement.get("threatLevel", 0)) + 1))
        faction_id = (warband or {}).get("originFactionId") or "rival-frontier"
        faction = next((item for item in WORLD.get("rivalFactions", []) if item.get("factionId") == faction_id), None)
        if faction:
            faction["strength"] = min(220, int(faction.get("strength", 100)) + 6)
        if settlement.get("ownerPlayerId"):
            owner = get_player(settlement["ownerPlayerId"])
            if owner:
                update_rival_grudge(faction_id, "player", owner["playerId"], owner.get("lordName") or owner["displayName"], 4)
                if owner.get("companyId"):
                    company = get_company(owner["companyId"])
                    if company:
                        update_rival_grudge(faction_id, "company", company["companyId"], company["name"], 3)
        battle["winnerSide"] = "attackers"
        append_event(
            "warband_broke_defense",
            f"{battle.get('attackerFactionName') or 'An enemy warband'} broke through at {settlement['name']}.",
            {"battleId": battle["battleId"], "settlementId": settlement["settlementId"], "warbandId": warband_id},
        )

    if warband:
        warband["status"] = "spent"
        warband["lastActionTick"] = WORLD["tick"]

    battle["status"] = "resolved"
    battle["resolvedTick"] = WORLD["tick"]
    return True


def all_battle_players_ready(battle):
    attacker_ids = set(battle.get("attackerPlayerIds") or [])
    defender_ids = set(battle.get("defenderPlayerIds") or [])
    attacker_ready = set(battle.get("attackerReadyPlayerIds") or [])
    defender_ready = set(battle.get("defenderReadyPlayerIds") or [])
    return attacker_ids.issubset(attacker_ready) and defender_ids.issubset(defender_ready)


def select_frontier_target():
    owned = [
        settlement for settlement in WORLD.get("settlements", [])
        if settlement.get("ownerPlayerId") or settlement.get("ownerCompanyId")
    ]
    if not owned:
        return None
    candidates = [
        settlement for settlement in owned
        if get_open_battle_at_settlement(settlement["settlementId"]) is None
    ]
    if not candidates:
        return None
    return sorted(
        candidates,
        key=lambda settlement: (
            -int(settlement.get("threatLevel", 0)),
            int(settlement.get("security", 0)),
            int(settlement.get("garrison", 0)) + int(settlement.get("militia", 0)),
        ),
    )[0]


def spawn_rival_warband():
    target = select_frontier_target()
    if not target:
        return None

    warband = {
        "warbandId": next_id("warband"),
        "name": f"Rival Warband {WORLD['tick']}",
        "originFactionId": "rival-frontier",
        "power": 70 + max(0, int(target.get("threatLevel", 0)) * 8) + (WORLD["tick"] // 4),
        "status": "marching",
        "targetSettlementId": target["settlementId"],
        "currentSettlementId": None,
        "spawnTick": WORLD["tick"],
        "lastActionTick": WORLD["tick"],
        "battleId": None,
    }
    WORLD.setdefault("warbands", []).append(warband)
    append_event(
        "warband_spotted",
        f"{warband['name']} has been sighted moving toward {target['name']}.",
        {"warbandId": warband["warbandId"], "targetSettlementId": target["settlementId"]},
    )
    return warband


def choose_rival_target_for_faction(faction):
    preferred_target_id = faction.get("grudgeTargetId")
    preferred_target_type = faction.get("grudgeTargetType")
    if preferred_target_id and preferred_target_type:
        if preferred_target_type == "company":
            preferred_company = get_company(preferred_target_id)
            preferred_holdings = set((preferred_company or {}).get("ownedSettlementIds") or [])
            if preferred_holdings:
                preferred_candidates = [
                    settlement for settlement in WORLD.get("settlements", [])
                    if settlement["settlementId"] in preferred_holdings
                    and get_open_battle_at_settlement(settlement["settlementId"]) is None
                ]
                if preferred_candidates:
                    return sorted(preferred_candidates, key=lambda settlement: (-int(settlement.get("threatLevel", 0)), settlement.get("name", "")))[0]
        elif preferred_target_type == "player":
            preferred_player = get_player(preferred_target_id)
            preferred_holdings = set((preferred_player or {}).get("ownedSettlementIds") or [])
            if preferred_holdings:
                preferred_candidates = [
                    settlement for settlement in WORLD.get("settlements", [])
                    if settlement["settlementId"] in preferred_holdings
                    and get_open_battle_at_settlement(settlement["settlementId"]) is None
                ]
                if preferred_candidates:
                    return sorted(preferred_candidates, key=lambda settlement: (-int(settlement.get("threatLevel", 0)), settlement.get("name", "")))[0]

    candidates = [
        settlement for settlement in WORLD.get("settlements", [])
        if (settlement.get("ownerPlayerId") or settlement.get("ownerCompanyId"))
        and get_open_battle_at_settlement(settlement["settlementId"]) is None
    ]
    if not candidates:
        return None
    return sorted(
        candidates,
        key=lambda settlement: (
            -int(settlement.get("threatLevel", 0)),
            int(settlement.get("security", 0)),
            int(settlement.get("garrison", 0)) + int(settlement.get("militia", 0)),
            settlement.get("name", ""),
        ),
    )[0]


def update_rival_grudge(faction_id, target_type, target_id, target_name, delta):
    if not faction_id or not target_type or not target_id or delta == 0:
        return

    faction = next((item for item in WORLD.get("rivalFactions", []) if item.get("factionId") == faction_id), None)
    if not faction:
        return

    grudges = faction.setdefault("grudges", [])
    entry = next((item for item in grudges if item.get("targetType") == target_type and item.get("targetId") == target_id), None)
    if entry is None:
        entry = {
            "targetType": target_type,
            "targetId": target_id,
            "targetName": target_name,
            "score": 0,
        }
        grudges.append(entry)

    entry["targetName"] = target_name
    entry["score"] = max(0, int(entry.get("score", 0)) + int(delta))

    grudges[:] = [item for item in grudges if int(item.get("score", 0)) > 0]
    if grudges:
        top = max(grudges, key=lambda item: int(item.get("score", 0)))
        faction["grudgeTargetType"] = top.get("targetType")
        faction["grudgeTargetId"] = top.get("targetId")
        faction["grudgeTargetName"] = top.get("targetName")
        faction["grudgeScore"] = int(top.get("score", 0))
    else:
        faction["grudgeTargetType"] = None
        faction["grudgeTargetId"] = None
        faction["grudgeTargetName"] = None
        faction["grudgeScore"] = 0


def get_response_chain_by_battle(battle_id):
    return next((chain for chain in WORLD.get("responseChains", []) if chain.get("battleId") == battle_id and chain.get("status") == "active"), None)


def ensure_response_chain(faction_id, battle):
    battle_id = battle.get("battleId")
    if not battle_id:
        return None
    existing = get_response_chain_by_battle(battle_id)
    if existing:
        return existing

    faction = next((item for item in WORLD.get("rivalFactions", []) if item.get("factionId") == faction_id), None)
    chain = {
        "chainId": next_id("chain"),
        "battleId": battle_id,
        "factionId": faction_id,
        "factionName": (faction or {}).get("name", "Hostile Force"),
        "settlementId": battle.get("settlementId"),
        "settlementName": battle.get("settlementName"),
        "stage": 1,
        "status": "active",
        "title": f"Defend {battle.get('settlementName')}",
        "objectiveText": "Assemble defenders and stabilize the settlement.",
        "lastUpdatedTick": WORLD["tick"],
    }
    WORLD.setdefault("responseChains", []).append(chain)
    return chain


def advance_response_chain(chain, settlement=None, battle=None):
    if not chain or chain.get("status") != "active":
        return

    chain["lastUpdatedTick"] = WORLD["tick"]
    current_stage = int(chain.get("stage", 1))
    if current_stage == 1:
        chain["stage"] = 2
        chain["objectiveText"] = "Repel the attackers and stop the crisis battle."
        return

    if current_stage == 2:
        if battle and battle.get("status") == "resolved" and battle.get("winnerSide") == "defenders":
            chain["stage"] = 3
            chain["objectiveText"] = "Rebuild local security and bring the threat back under control."
        return

    if current_stage == 3 and settlement is not None:
        if int(settlement.get("security", 0)) >= 60 and int(settlement.get("threatLevel", 0)) <= 2:
            chain["status"] = "completed"
            chain["objectiveText"] = "Crisis resolved."


def update_rival_factions():
    factions = WORLD.get("rivalFactions", [])
    if not factions:
        return

    for faction in factions:
        faction["strength"] = max(40, int(faction.get("strength", 100)) + 1)
        if WORLD["tick"] >= 20 and faction["phase"] == "probing":
            faction["phase"] = "raiding"
        if WORLD["tick"] >= 45 and faction["phase"] == "raiding":
            faction["phase"] = "invading"
        if int(faction.get("grudgeScore", 0)) >= 8:
            faction["arcStage"] = "vendetta"
            faction["campaignObjective"] = f"Punish {faction.get('grudgeTargetName') or 'their enemies'} and break their frontier."
            faction["arcProgress"] = min(100, int(faction.get("arcProgress", 0)) + 2)
        elif faction["phase"] == "invading":
            faction["arcStage"] = "frontier_breakthrough"
            faction["campaignObjective"] = "Break frontier defenses and seize the initiative."
            faction["arcProgress"] = min(100, int(faction.get("arcProgress", 0)) + 1)
        elif faction["phase"] == "raiding":
            faction["arcStage"] = "pressure_campaign"
            faction["campaignObjective"] = "Sustain raids and force repeated defensive responses."
        else:
            faction["arcStage"] = "testing_borders"
            faction["campaignObjective"] = "Probe the frontier and isolate weak holdings."

        target = get_settlement(faction.get("targetSettlementId")) if faction.get("targetSettlementId") else None
        if target is None or get_open_battle_at_settlement(target["settlementId"]) is not None:
            target = choose_rival_target_for_faction(faction)
            faction["targetSettlementId"] = target["settlementId"] if target else None
            faction["currentTargetName"] = target["name"] if target else None

        if not target:
            continue

        cooldown = 6 if faction["phase"] == "probing" else (5 if faction["phase"] == "raiding" else 4)
        if WORLD["tick"] - int(faction.get("lastActionTick", -9999)) < cooldown:
            continue

        if WORLD["tick"] % max(2, cooldown) != 0:
            continue

        open_battle = get_open_battle_at_settlement(target["settlementId"])
        if open_battle is None:
            warband = {
                "warbandId": next_id("warband"),
                "name": f"{faction['name']} Vanguard",
                "originFactionId": faction["factionId"],
                "power": int(faction["strength"]) + (15 if faction["phase"] == "invading" else 0),
                "status": "marching",
                "targetSettlementId": target["settlementId"],
                "currentSettlementId": None,
                "spawnTick": WORLD["tick"],
                "lastActionTick": WORLD["tick"],
                "battleId": None,
            }
            WORLD.setdefault("warbands", []).append(warband)
            faction["lastActionTick"] = WORLD["tick"]
            append_event(
                "rival_faction_move",
                f"{faction['name']} is pressuring {target['name']} with a fresh warband.",
                {"factionId": faction["factionId"], "targetSettlementId": target["settlementId"], "warbandId": warband["warbandId"]},
            )


def process_rival_warbands():
    active_warbands = []
    for warband in WORLD.get("warbands", []):
        status = warband.get("status")
        if status == "spent":
            continue

        target = get_settlement(warband.get("targetSettlementId"))
        if not target:
            warband["status"] = "spent"
            continue

        open_battle = get_open_battle_at_settlement(target["settlementId"])
        if status == "marching":
            if WORLD["tick"] - int(warband.get("spawnTick", WORLD["tick"])) >= 1 and open_battle is None:
                create_warband_assault_battle(target, warband)
                active_warbands.append(warband)
                continue
        elif status == "engaged":
            if open_battle and open_battle.get("battleId") == warband.get("battleId"):
                if WORLD["tick"] - int(open_battle.get("createdTick", WORLD["tick"])) >= 3 and all_battle_players_ready(open_battle):
                    resolve_warband_assault_battle(open_battle)
                elif WORLD["tick"] - int(open_battle.get("createdTick", WORLD["tick"])) >= 4:
                    resolve_warband_assault_battle(open_battle)
            else:
                warband["status"] = "spent"
        active_warbands.append(warband)

    WORLD["warbands"] = [warband for warband in active_warbands if warband.get("status") != "spent"]

    owned_count = len([
        settlement for settlement in WORLD.get("settlements", [])
        if settlement.get("ownerPlayerId") or settlement.get("ownerCompanyId")
    ])
    max_warbands = max(1, min(3, owned_count // 2 if owned_count > 1 else 1))
    if owned_count > 0 and len(WORLD.get("warbands", [])) < max_warbands and WORLD["tick"] % 4 == 0:
        spawn_rival_warband()


def get_player_by_display_name(display_name):
    return next((player for player in WORLD["players"] if player["displayName"] == display_name), None)


def get_player_by_key(player_key):
    return next((player for player in WORLD["players"] if player.get("playerKey") == player_key), None)


def normalize_role(player_role):
    role = str(player_role or "marshal").strip().lower()
    if role not in {"marshal", "steward", "quartermaster"}:
        return "marshal"
    return role


def normalize_item_id(item_id):
    item = str(item_id or "").strip().lower()
    if item not in ITEM_CATALOG:
        raise ValueError("invalid item id")
    return item


def item_name(item_id):
    return ITEM_CATALOG.get(item_id, {}).get("name", item_id)


def ensure_player_inventory(player):
    inventory = player.setdefault("inventory", {})
    for item_id in ITEM_CATALOG:
        inventory.setdefault(item_id, 0)
    return inventory


def ensure_company_item_storage(company):
    storage = company.setdefault("itemStorage", {})
    for item_id in ITEM_CATALOG:
        storage.setdefault(item_id, 0)
    return storage


def get_project(project_id):
    return next((project for project in WORLD.get("projects", []) if project.get("projectId") == project_id), None)


def get_active_company_projects(company_id):
    return [
        project for project in WORLD.get("projects", [])
        if project.get("companyId") == company_id and project.get("status") == "active"
    ]


def create_company_project(company, template_id, started_by_player_id):
    template = PROJECT_TEMPLATES.get(template_id)
    if not template:
        raise ValueError("invalid project template")
    if any(project for project in get_active_company_projects(company["companyId"]) if project.get("templateId") == template_id):
        raise ValueError("project already active")

    project = {
        "projectId": next_id("project"),
        "companyId": company["companyId"],
        "templateId": template_id,
        "name": template["name"],
        "description": template["description"],
        "status": "active",
        "requirements": deepcopy(template["requirements"]),
        "progress": {"gold": 0, "food": 0, "warSupplies": 0, "medicine": 0, "tools": 0, "weapons": 0, "horses": 0},
        "startedByPlayerId": started_by_player_id,
        "startedTick": WORLD["tick"],
        "completedTick": None,
    }
    WORLD.setdefault("projects", []).append(project)
    append_event(
        "project_started",
        f"{company['name']} started project {project['name']}.",
        {"companyId": company["companyId"], "projectId": project["projectId"], "templateId": template_id},
    )
    return project


def project_progress_complete(project):
    requirements = project.get("requirements") or {}
    progress = project.get("progress") or {}
    return all(int(progress.get(key, 0)) >= int(value) for key, value in requirements.items())


def apply_project_completion(project):
    company = get_company(project.get("companyId"))
    if not company:
        return

    holdings = [
        settlement for settlement in WORLD.get("settlements", [])
        if settlement.get("ownerCompanyId") == company["companyId"]
    ]
    template_id = project.get("templateId")

    if template_id == "fortification_program":
        for settlement in holdings:
            settlement["wallLevel"] = min(5, int(settlement.get("wallLevel", 1)) + 1)
            settlement["security"] = min(100, int(settlement.get("security", 0)) + 8)
            settlement["garrison"] = int(settlement.get("garrison", 0)) + 20
        company["renown"] = int(company.get("renown", 0)) + 20
    elif template_id == "supply_network":
        company["sharedFood"] = int(company.get("sharedFood", 0)) + 120
        for settlement in holdings:
            settlement["food"] = min(300, int(settlement.get("food", 0)) + 25)
            settlement["security"] = min(100, int(settlement.get("security", 0)) + 4)
        company["renown"] = int(company.get("renown", 0)) + 16
    elif template_id == "armory_drive":
        company["warSupplies"] = int(company.get("warSupplies", 0)) + 40
        ensure_company_item_storage(company)
        company["itemStorage"]["weapons"] = int(company["itemStorage"].get("weapons", 0)) + 8
        for settlement in holdings:
            settlement["militia"] = int(settlement.get("militia", 0)) + 15
        company["renown"] = int(company.get("renown", 0)) + 18
    elif template_id == "recovery_corps":
        for settlement in holdings:
            settlement["security"] = min(100, int(settlement.get("security", 0)) + 10)
            settlement["prosperity"] = min(10000, int(settlement.get("prosperity", 0)) + 120)
            settlement["threatLevel"] = max(0, int(settlement.get("threatLevel", 0)) - 2)
            settlement["food"] = min(300, int(settlement.get("food", 0)) + 15)
        company["renown"] = int(company.get("renown", 0)) + 18

    project["status"] = "completed"
    project["completedTick"] = WORLD["tick"]
    append_event(
        "project_completed",
        f"{company['name']} completed project {project['name']}.",
        {"companyId": company["companyId"], "projectId": project["projectId"], "templateId": template_id},
    )


def contribute_to_project(player, project, resource_kind, amount):
    company = get_company(player.get("companyId")) if player.get("companyId") else None
    if not company or project.get("companyId") != company["companyId"]:
        raise ValueError("project not found for player's company")
    if project.get("status") != "active":
        raise ValueError("project is not active")

    requirements = project.get("requirements") or {}
    if resource_kind not in requirements:
        raise ValueError("resource not needed by this project")
    remaining = max(0, int(requirements.get(resource_kind, 0)) - int(project.get("progress", {}).get(resource_kind, 0)))
    if remaining <= 0:
        raise ValueError("resource requirement already fulfilled")

    actual_amount = 0
    if resource_kind == "gold":
        actual_amount = max(0, min(int(amount), int(player.get("gold", 0)), remaining))
        player["gold"] -= actual_amount
    elif resource_kind == "food":
        actual_amount = max(0, min(int(amount), int(player.get("food", 0)), remaining))
        player["food"] -= actual_amount
    elif resource_kind == "warSupplies":
        actual_amount = max(0, min(int(amount), int(player.get("warSupplies", 0)), remaining))
        player["warSupplies"] -= actual_amount
    else:
        inventory = ensure_player_inventory(player)
        actual_amount = max(0, min(int(amount), int(inventory.get(resource_kind, 0)), remaining))
        inventory[resource_kind] = max(0, int(inventory.get(resource_kind, 0)) - actual_amount)

    if actual_amount <= 0:
        raise ValueError("invalid project contribution amount")

    progress = project.setdefault("progress", {})
    progress[resource_kind] = int(progress.get(resource_kind, 0)) + actual_amount

    append_event(
        "project_contribution",
        f"{player['displayName']} contributed {actual_amount} {resource_kind} to {project['name']}.",
        {"playerId": player["playerId"], "projectId": project["projectId"], "resourceKind": resource_kind, "amount": actual_amount},
    )

    if project_progress_complete(project):
        apply_project_completion(project)

    return actual_amount


def snapshot_for(player_id):
    return {
        "ok": True,
        "world": deepcopy(WORLD),
        "player": deepcopy(get_player(player_id)),
    }


def append_event(kind, text, metadata=None):
    events = WORLD.setdefault("events", [])
    event = {
        "eventId": next_id("event"),
        "tick": WORLD["tick"],
        "kind": kind,
        "text": text,
        "metadata": metadata or {},
    }
    events.append(event)
    if len(events) > 80:
        del events[:-80]
    return event


def cleanup_expired_locks():
    WORLD["locks"] = [
        lock
        for lock in WORLD.get("locks", [])
        if lock.get("expiresAtTick", 0) > WORLD["tick"]
    ]


def find_lock(target_type, target_id):
    cleanup_expired_locks()
    return next(
        (
            lock
            for lock in WORLD.get("locks", [])
            if lock.get("targetType") == target_type and lock.get("targetId") == target_id
        ),
        None,
    )


def acquire_lock(target_type, target_id, player_id, duration_ticks=2):
    existing = find_lock(target_type, target_id)
    if existing and existing.get("playerId") != player_id:
        return False, existing
    if existing and existing.get("playerId") == player_id:
        existing["expiresAtTick"] = WORLD["tick"] + duration_ticks
        return True, existing

    new_lock = {
        "lockId": next_id("lock"),
        "targetType": target_type,
        "targetId": target_id,
        "playerId": player_id,
        "expiresAtTick": WORLD["tick"] + duration_ticks,
    }
    WORLD.setdefault("locks", []).append(new_lock)
    return True, new_lock


def release_lock(target_type, target_id, player_id):
    WORLD["locks"] = [
        lock
        for lock in WORLD.get("locks", [])
        if not (
            lock.get("targetType") == target_type
            and lock.get("targetId") == target_id
            and lock.get("playerId") == player_id
        )
    ]


def ensure_contract_pool():
    contracts = WORLD.setdefault("contracts", [])
    open_contracts = [c for c in contracts if c.get("status") == "open"]

    for battle in WORLD.get("battles", []):
        if battle.get("status") != "open" or battle.get("battleType") not in {"raid", "warband_assault"}:
            continue
        faction_id = "bandit-league" if battle.get("battleType") == "raid" else "rival-frontier"
        chain = ensure_response_chain(faction_id, battle)
        if any(
            contract for contract in contracts
            if contract.get("status") == "open"
            and contract.get("kind") == "emergency_defense"
            and contract.get("settlementId") == battle.get("settlementId")
            and contract.get("chainId") == (chain or {}).get("chainId")
        ):
            continue
        contracts.append(
            {
                "contractId": next_id("contract"),
                "settlementId": battle["settlementId"],
                "settlementName": battle["settlementName"],
                "kind": "emergency_defense",
                "status": "open",
                "rewardGold": 380,
                "rewardRenown": 18,
                "urgency": "critical",
                "issuerName": battle.get("attackerFactionName") or "Local Defense Council",
                "battleId": battle.get("battleId"),
                "chainId": (chain or {}).get("chainId"),
                "chainStage": (chain or {}).get("stage", 1),
                "objectiveText": (chain or {}).get("objectiveText", "Defend the settlement."),
            }
        )

    open_contracts = [c for c in contracts if c.get("status") == "open"]
    if len(open_contracts) >= 5:
        return

    settlement_candidates = [s for s in WORLD["settlements"] if s["type"] == "town"]
    for settlement in settlement_candidates:
        if len([c for c in contracts if c.get("status") == "open"]) >= 5:
            break
        if any(c for c in contracts if c.get("status") == "open" and c.get("settlementId") == settlement["settlementId"]):
            continue
        contracts.append(
            {
                "contractId": next_id("contract"),
                "settlementId": settlement["settlementId"],
                "settlementName": settlement["name"],
                "kind": "patrol" if settlement["security"] < 60 else "provision",
                "status": "open",
                "rewardGold": 250 if settlement["security"] < 60 else 180,
                "rewardRenown": 12 if settlement["security"] < 60 else 8,
                "urgency": "high" if settlement["security"] < 60 else "normal",
                "issuerName": settlement["name"] + " council",
                "chainId": None,
                "chainStage": None,
                "objectiveText": None,
            }
        )


def complete_contract(player, contract):
    settlement = get_settlement(contract.get("settlementId"))
    chain = next((item for item in WORLD.get("responseChains", []) if item.get("chainId") == contract.get("chainId")), None) if contract.get("chainId") else None
    battle = get_battle(contract.get("battleId")) if contract.get("battleId") else None

    player["gold"] += contract["rewardGold"]
    player["renown"] += contract["rewardRenown"]
    company = get_company(player.get("companyId")) if player.get("companyId") else None
    if company:
        company["treasury"] += contract["rewardGold"] // 2
        company["renown"] += contract["rewardRenown"]
    if settlement and contract.get("kind") == "emergency_defense":
        settlement["threatLevel"] = max(0, int(settlement.get("threatLevel", 0)) - 3)
        settlement["security"] = min(100, int(settlement.get("security", 0)) + 6)
        settlement["militia"] = min(500, int(settlement.get("militia", 0)) + 8)
        advance_response_chain(chain, settlement=settlement, battle=battle)
    elif settlement and contract.get("kind") == "patrol":
        settlement["threatLevel"] = max(0, int(settlement.get("threatLevel", 0)) - 1)
        settlement["security"] = min(100, int(settlement.get("security", 0)) + 2)

    contract["status"] = "completed"
    contract["completedByPlayerId"] = player["playerId"]
    contract["completedAtTick"] = WORLD["tick"]
    append_event(
        "contract_completed",
        f"{player['displayName']} completed a {contract['kind']} contract in {contract['settlementName']}",
        {"playerId": player["playerId"], "contractId": contract["contractId"], "settlementId": contract["settlementId"]},
    )

    if contract.get("kind") == "emergency_defense":
        issuer = contract.get("issuerName") or ""
        if "Black Banner League" in issuer:
            update_rival_grudge("bandit-league", "player", player["playerId"], player.get("lordName") or player["displayName"], 2)
            if player.get("companyId"):
                company = get_company(player["companyId"])
                if company:
                    update_rival_grudge("bandit-league", "company", company["companyId"], company["name"], 1)
        elif "Frontier Host" in issuer:
            update_rival_grudge("rival-frontier", "player", player["playerId"], player.get("lordName") or player["displayName"], 2)
            if player.get("companyId"):
                company = get_company(player["companyId"])
                if company:
                    update_rival_grudge("rival-frontier", "company", company["companyId"], company["name"], 1)


def update_world_goals():
    goals = WORLD.setdefault("goals", [])
    company_holdings = max((len(company.get("ownedSettlementIds") or []) for company in WORLD.get("companies", [])), default=0)
    company_renown = max((int(company.get("renown", 0)) for company in WORLD.get("companies", [])), default=0)
    for goal in goals:
        if goal.get("kind") == "company_holdings":
            goal["current"] = company_holdings
        elif goal.get("kind") == "company_renown":
            goal["current"] = company_renown

        if not goal.get("completed") and int(goal.get("current", 0)) >= int(goal.get("target", 0)):
            goal["completed"] = True
            append_event(
                "goal_completed",
                f"Campaign goal completed: {goal['title']}",
                {"goalId": goal["goalId"]},
            )

    for player in WORLD.get("players", []):
        role = normalize_role(player.get("playerRole"))
        if role == "marshal":
            target = 80
            party = get_party(player.get("partyId"))
            personal_garrison = sum(
                int(settlement.get("garrison", 0))
                for settlement in WORLD.get("settlements", [])
                if settlement.get("ownerPlayerId") == player["playerId"] and not settlement.get("ownerCompanyId")
            )
            current = int((party or {}).get("troopCount", 0)) + personal_garrison
            title = "Marshal Duty"
        elif role == "steward":
            target = 6
            owned = [
                settlement for settlement in WORLD.get("settlements", [])
                if settlement.get("ownerPlayerId") == player["playerId"] and not settlement.get("ownerCompanyId")
            ]
            current = sum(
                max(0, int(settlement.get("wallLevel", 1)) - 1)
                + max(0, int(settlement.get("granaryLevel", 1)) - 1)
                + max(0, int(settlement.get("barracksLevel", 1)) - 1)
                + max(0, int(settlement.get("marketLevel", 1)) - 1)
                for settlement in owned
            )
            title = "Steward's Burden"
        else:
            target = 120
            party = get_party(player.get("partyId"))
            personal_food = sum(
                int(settlement.get("food", 0))
                for settlement in WORLD.get("settlements", [])
                if settlement.get("ownerPlayerId") == player["playerId"] and not settlement.get("ownerCompanyId")
            )
            current = int((party or {}).get("cargoFood", 0)) + personal_food
            title = "Quartermaster's Stores"

        was_completed = bool(player.get("roleObjectiveCompleted"))
        player["roleObjectiveTitle"] = title
        player["roleObjectiveCurrent"] = current
        player["roleObjectiveTarget"] = target
        player["roleObjectiveCompleted"] = current >= target
        if player["roleObjectiveCompleted"] and not was_completed:
            append_event(
                "role_objective_completed",
                f"{player.get('lordName') or player['displayName']} completed role objective: {title}",
                {"playerId": player["playerId"], "role": role},
            )


def evaluate_campaign_state():
    if WORLD.get("campaignStatus") in {"won", "lost"}:
        return

    goals = WORLD.get("goals", [])
    if goals and all(goal.get("completed") for goal in goals):
        WORLD["campaignStatus"] = "won"
        WORLD["campaignOutcome"] = "victory"
        WORLD["campaignMessage"] = "Your company completed every campaign goal and secured the realm."
        append_event(
            "campaign_won",
            "Campaign won: your company achieved every strategic goal.",
            {},
        )
        return

    active_players = WORLD.get("players", [])
    personal_fiefs = sum(len(player.get("ownedSettlementIds") or []) for player in active_players)
    company_holdings = sum(len(company.get("ownedSettlementIds") or []) for company in WORLD.get("companies", []))
    total_field_troops = 0
    for party in WORLD.get("parties", []):
        total_field_troops += int(party.get("troopCount", 0))

    if WORLD.get("tick", 0) >= 30 and personal_fiefs <= 0 and company_holdings <= 0:
        WORLD["campaignStatus"] = "lost"
        WORLD["campaignOutcome"] = "realm_lost"
        WORLD["campaignMessage"] = "No lord or company holds any fief. The campaign has collapsed."
        append_event(
            "campaign_lost",
            "Campaign lost: all fiefs were lost and no realm remains under your control.",
            {},
        )
        return

    if WORLD.get("tick", 0) >= 35 and total_field_troops <= max(0, len(active_players) * 3):
        WORLD["campaignStatus"] = "lost"
        WORLD["campaignOutcome"] = "army_broken"
        WORLD["campaignMessage"] = "Your combined forces have broken and can no longer hold the realm."
        append_event(
            "campaign_lost",
            "Campaign lost: your parties no longer have enough troops to continue the war.",
            {},
        )


def create_or_join_company(company_name, player_id):
    if not company_name:
        return None

    company = get_company_by_name(company_name)
    if company is None:
        company = {
            "companyId": next_id("company"),
            "name": company_name,
            "memberPlayerIds": [],
            "ownedSettlementIds": [],
            "treasury": 0,
            "sharedFood": 0,
            "warSupplies": 0,
            "itemStorage": {},
            "renown": 0,
        }
        WORLD["companies"].append(company)

    if player_id not in company["memberPlayerIds"]:
        company["memberPlayerIds"].append(player_id)

    return company


def remove_settlement_from_player(player, settlement_id):
    if not player:
        return
    player.setdefault("ownedSettlementIds", [])
    player["ownedSettlementIds"] = [value for value in player["ownedSettlementIds"] if value != settlement_id]


def remove_settlement_from_company(company, settlement_id):
    if not company:
        return
    company.setdefault("ownedSettlementIds", [])
    company["ownedSettlementIds"] = [value for value in company["ownedSettlementIds"] if value != settlement_id]


def create_player_session(player_key, display_name, company_name, lord_name=None, clan_name=None, culture=None, player_role=None):
    player_id = next_id("p")
    party_id = next_id("party")
    company = create_or_join_company(company_name, player_id)
    start_settlement = get_start_settlement()
    home_settlement_id = start_settlement["settlementId"] if start_settlement else START_SETTLEMENT_ID
    effective_lord_name = lord_name or display_name
    effective_clan_name = clan_name or f"House {display_name}"
    player = {
        "playerId": player_id,
        "playerKey": player_key,
        "displayName": display_name,
        "title": "Lord",
        "lordName": effective_lord_name,
        "clanName": effective_clan_name,
        "culture": culture or "empire",
        "playerRole": normalize_role(player_role),
        "gold": 1500,
        "renown": 0,
        "food": 40,
        "warSupplies": 0,
        "inventory": {
            "medicine": 3,
            "tools": 2,
            "weapons": 2,
            "horses": 1,
        },
        "partyId": party_id,
        "currentSettlementId": home_settlement_id,
        "homeSettlementId": home_settlement_id,
        "ownedSettlementIds": [],
        "lastCollectedTick": 0,
        "companyId": company["companyId"] if company else None,
    }
    party = {
        "partyId": party_id,
        "ownerPlayerId": player_id,
        "locationNodeId": home_settlement_id,
        "troopCount": 25,
        "status": "in_settlement",
        "speed": 1,
        "cargoFood": 40,
    }
    WORLD["players"].append(player)
    WORLD["parties"].append(party)

    ensure_contract_pool()
    append_event(
        "player_joined",
        f"Lord {effective_lord_name} joined the world in {start_settlement['name']}" if start_settlement else f"Lord {effective_lord_name} joined the world",
        {
            "playerId": player_id,
            "companyId": company["companyId"] if company else None,
            "homeSettlementId": home_settlement_id,
        },
    )
    save_world(WORLD)
    return player, party


def ensure_existing_player_has_home_fief(player):
    if not player:
        return
    start_settlement = get_start_settlement()
    if not start_settlement:
        return
    player["currentSettlementId"] = start_settlement["settlementId"]
    party = get_party(player.get("partyId"))
    if party:
        party["locationNodeId"] = start_settlement["settlementId"]
        party["status"] = "in_settlement"
    if not player.get("homeSettlementId"):
        player["homeSettlementId"] = start_settlement["settlementId"]
    append_event(
        "lord_repositioned",
        f"Lord {player.get('lordName') or player['displayName']} regrouped in {start_settlement['name']}",
        {"playerId": player["playerId"], "settlementId": start_settlement["settlementId"]},
    )
    save_world(WORLD)


def advance_tick():
    WORLD["tick"] += 1
    cleanup_expired_locks()
    current = WORLD["timeOfDay"]
    WORLD["timeOfDay"] = (
        "day" if current == "dawn"
        else "dusk" if current == "day"
        else "night" if current == "dusk"
        else "dawn"
    )

    for settlement in WORLD["settlements"]:
        granary_level = int(settlement.get("granaryLevel", 1))
        market_level = int(settlement.get("marketLevel", 1))
        barracks_level = int(settlement.get("barracksLevel", 1))
        wall_level = int(settlement.get("wallLevel", 1))

        settlement["food"] = max(0, settlement["food"] - max(0, 2 - granary_level))
        settlement["prosperity"] += 1 if settlement["food"] > 20 else -1
        settlement["treasury"] += max(5, settlement["prosperity"] // 250) + (market_level * 8)
        settlement["militia"] = max(0, settlement["militia"] + (1 if settlement["security"] >= 50 else 0) + max(0, barracks_level - 1))
        settlement["security"] = max(0, min(100, settlement["security"] + max(0, wall_level - 1)))

        garrison_upkeep = int(settlement.get("garrison", 0)) * 2
        if settlement["treasury"] >= garrison_upkeep:
            settlement["treasury"] -= garrison_upkeep
        else:
            deficit = garrison_upkeep - settlement["treasury"]
            settlement["treasury"] = 0
            settlement["security"] = max(0, settlement["security"] - max(1, deficit // 25))
            settlement["garrison"] = max(0, settlement["garrison"] - max(1, deficit // 40))

    process_settlement_threats()
    process_rival_warbands()
    update_rival_factions()

    for player in WORLD["players"]:
        owned_personal = [
            settlement for settlement in WORLD["settlements"]
            if settlement.get("ownerPlayerId") == player["playerId"] and not settlement.get("ownerCompanyId")
        ]
        if owned_personal:
            income = 0
            renown_gain = 0
            for settlement in owned_personal:
                base_income = 60 if settlement.get("type") == "castle" else 100
                income += base_income + max(0, settlement.get("prosperity", 0) // 500)
                renown_gain += 1 if settlement.get("type") == "castle" else 2
            player["gold"] += income
            player["renown"] += renown_gain
            player["lastCollectedTick"] = WORLD["tick"]

    for company in WORLD["companies"]:
        owned_count = len(company.get("ownedSettlementIds") or [])
        if owned_count > 0:
            company["treasury"] += owned_count * 100
            company["renown"] += owned_count

    for player in WORLD["players"]:
        company = get_company(player.get("companyId")) if player.get("companyId") else None
        if company and player["playerId"] in company.get("memberPlayerIds", []) and company.get("ownedSettlementIds"):
            stipend = max(10, len(company.get("ownedSettlementIds", [])) * 10)
            player["gold"] += stipend
            player["lastCollectedTick"] = WORLD["tick"]

        party = get_party(player["partyId"])
        if party:
            party["cargoFood"] = max(0, party.get("cargoFood", 0) - 1)
            if party["cargoFood"] == 0 and party["troopCount"] > 5:
                party["troopCount"] -= 1

    update_world_goals()
    evaluate_campaign_state()
    ensure_contract_pool()
    save_world(WORLD)


def synchronize_settlement_ownership(player, settlement, to_company=False):
    player.setdefault("ownedSettlementIds", [])
    if settlement["settlementId"] not in player["ownedSettlementIds"]:
        player["ownedSettlementIds"].append(settlement["settlementId"])

    company = get_company(player.get("companyId")) if player.get("companyId") else None
    if company and to_company:
        company.setdefault("ownedSettlementIds", [])
        if settlement["settlementId"] not in company["ownedSettlementIds"]:
            company["ownedSettlementIds"].append(settlement["settlementId"])
        settlement["ownerCompanyId"] = company["companyId"]
    elif not to_company:
        settlement["ownerCompanyId"] = None


def grant_settlement_to_company(player, settlement):
    company = get_company(player.get("companyId")) if player.get("companyId") else None
    if not company:
        raise ValueError("player is not in a company")
    settlement_id = settlement["settlementId"]
    company.setdefault("ownedSettlementIds", [])
    if settlement_id not in company["ownedSettlementIds"]:
        company["ownedSettlementIds"].append(settlement_id)
    settlement["ownerCompanyId"] = company["companyId"]
    return company


def player_in_settlement(player, settlement_id):
    return bool(player and player.get("currentSettlementId") == settlement_id)


def can_manage_settlement(player, settlement):
    if not player or not settlement:
        return False
    if settlement.get("ownerPlayerId") == player.get("playerId"):
        return True
    return bool(
        player.get("companyId")
        and settlement.get("ownerCompanyId")
        and settlement.get("ownerCompanyId") == player.get("companyId")
    )


def get_upgrade_cost(settlement, upgrade_type):
    level = int(settlement.get(upgrade_type, 1))
    return 250 + (level * 150)


def process_settlement_threats():
    for settlement in WORLD["settlements"]:
        owner_exists = bool(settlement.get("ownerPlayerId") or settlement.get("ownerCompanyId"))
        if not owner_exists:
            settlement["threatLevel"] = max(0, int(settlement.get("threatLevel", 0)) - 1)
            continue

        wall_level = int(settlement.get("wallLevel", 1))
        security = int(settlement.get("security", 0))
        militia = int(settlement.get("militia", 0))
        garrison = int(settlement.get("garrison", 0))
        threat_gain = 1
        if security < 45:
            threat_gain += 1
        if militia + garrison < 90:
            threat_gain += 1
        if wall_level >= 3:
            threat_gain -= 1

        settlement["threatLevel"] = max(0, min(10, int(settlement.get("threatLevel", 0)) + threat_gain))

        should_raid = (
            settlement["threatLevel"] >= 6
            and (WORLD["tick"] - int(settlement.get("lastRaidTick", -9999))) >= 3
        )
        if not should_raid:
            continue

        wall_mitigation = wall_level * 8
        raid_strength = 35 + (settlement["threatLevel"] * 6)
        open_battle = get_open_battle_at_settlement(settlement["settlementId"])
        if open_battle and open_battle.get("battleType") == "raid":
            if WORLD["tick"] - int(open_battle.get("createdTick", WORLD["tick"])) >= 2:
                resolve_raid_battle(open_battle)
            continue
        if not open_battle:
            create_raid_battle(settlement, raid_strength + wall_mitigation)


def can_repair_settlement(player, settlement):
    return can_manage_settlement(player, settlement)


class PersistentWorldHandler(BaseHTTPRequestHandler):
    server_version = "PersistentWorldServer/0.1"

    def do_GET(self):
        parsed = urlparse(self.path)
        with LOCK:
            if parsed.path == "/health":
                return self.send_json(200, {"ok": True, "service": "bannerlord-persistent-world-server"})
            if parsed.path == "/world":
                return self.send_json(200, {"ok": True, "world": deepcopy(WORLD)})
            if parsed.path == "/players":
                return self.send_json(
                    200,
                    {
                        "ok": True,
                        "companies": deepcopy(WORLD["companies"]),
                        "players": deepcopy(WORLD["players"]),
                        "parties": deepcopy(WORLD["parties"]),
                    },
                )
            if parsed.path == "/events":
                return self.send_json(200, {"ok": True, "events": deepcopy(WORLD["events"])})
            if parsed.path == "/goals":
                update_world_goals()
                return self.send_json(200, {"ok": True, "goals": deepcopy(WORLD["goals"])})
            if parsed.path == "/contracts":
                ensure_contract_pool()
                return self.send_json(200, {"ok": True, "contracts": deepcopy(WORLD["contracts"])})
            if parsed.path == "/battles":
                return self.send_json(200, {"ok": True, "battles": deepcopy(WORLD.get("battles", []))})
            if parsed.path == "/projects":
                return self.send_json(200, {"ok": True, "projects": deepcopy(WORLD.get("projects", []))})
        self.send_json(404, {"ok": False, "error": "route not found"})

    def do_POST(self):
        parsed = urlparse(self.path)
        body = self.read_json()
        try:
            with LOCK:
                if parsed.path == "/player/connect":
                    return self.handle_connect(body)
                if parsed.path == "/tick":
                    advance_tick()
                    return self.send_json(200, {"ok": True, "tick": WORLD["tick"], "world": deepcopy(WORLD)})
                if parsed.path.startswith("/party/") and parsed.path.endswith("/move"):
                    return self.handle_move(parsed.path, body)
                if parsed.path.startswith("/settlement/") and parsed.path.endswith("/enter"):
                    return self.handle_enter(parsed.path, body)
                if parsed.path.startswith("/settlement/") and parsed.path.endswith("/recruit"):
                    return self.handle_recruit(parsed.path, body)
                if parsed.path.startswith("/settlement/") and parsed.path.endswith("/claim"):
                    return self.handle_claim(parsed.path, body)
                if parsed.path.startswith("/settlement/") and parsed.path.endswith("/grant"):
                    return self.handle_grant(parsed.path, body)
                if parsed.path.startswith("/settlement/") and parsed.path.endswith("/garrison/deposit"):
                    return self.handle_garrison_deposit(parsed.path, body)
                if parsed.path.startswith("/settlement/") and parsed.path.endswith("/garrison/withdraw"):
                    return self.handle_garrison_withdraw(parsed.path, body)
                if parsed.path.startswith("/settlement/") and parsed.path.endswith("/upgrade"):
                    return self.handle_upgrade(parsed.path, body)
                if parsed.path.startswith("/settlement/") and parsed.path.endswith("/patrol"):
                    return self.handle_patrol(parsed.path, body)
                if parsed.path.startswith("/settlement/") and parsed.path.endswith("/resupply"):
                    return self.handle_resupply(parsed.path, body)
                if parsed.path.startswith("/settlement/") and parsed.path.endswith("/repair"):
                    return self.handle_repair(parsed.path, body)
                if parsed.path.startswith("/settlement/") and parsed.path.endswith("/invest"):
                    return self.handle_invest(parsed.path, body)
                if parsed.path.startswith("/settlement/") and parsed.path.endswith("/assault"):
                    return self.handle_assault(parsed.path, body)
                if parsed.path.startswith("/contracts/") and parsed.path.endswith("/complete"):
                    return self.handle_complete_contract(parsed.path, body)
                if parsed.path == "/company/deposit":
                    return self.handle_company_deposit(body)
                if parsed.path == "/company/withdraw":
                    return self.handle_company_withdraw(body)
                if parsed.path == "/player/transfer-gold":
                    return self.handle_player_transfer_gold(body)
                if parsed.path == "/player/transfer-troops":
                    return self.handle_player_transfer_troops(body)
                if parsed.path == "/player/buy-item":
                    return self.handle_buy_item(body)
                if parsed.path == "/player/transfer-item":
                    return self.handle_player_transfer_item(body)
                if parsed.path == "/player/support-relief":
                    return self.handle_player_support_relief(body)
                if parsed.path == "/player/support-reinforce":
                    return self.handle_player_support_reinforce(body)
                if parsed.path == "/player/buy-war-supplies":
                    return self.handle_buy_war_supplies(body)
                if parsed.path == "/company/storage/deposit-food":
                    return self.handle_company_deposit_food(body)
                if parsed.path == "/company/storage/withdraw-food":
                    return self.handle_company_withdraw_food(body)
                if parsed.path == "/company/storage/deposit-war-supplies":
                    return self.handle_company_deposit_war_supplies(body)
                if parsed.path == "/company/storage/withdraw-war-supplies":
                    return self.handle_company_withdraw_war_supplies(body)
                if parsed.path == "/company/storage/deposit-item":
                    return self.handle_company_deposit_item(body)
                if parsed.path == "/company/storage/withdraw-item":
                    return self.handle_company_withdraw_item(body)
                if parsed.path == "/battle/challenge":
                    return self.handle_battle_challenge(body)
                if parsed.path.startswith("/battle/") and parsed.path.endswith("/join"):
                    return self.handle_battle_join(parsed.path, body)
                if parsed.path.startswith("/battle/") and parsed.path.endswith("/ready"):
                    return self.handle_battle_ready(parsed.path, body)
                if parsed.path.startswith("/battle/") and parsed.path.endswith("/resolve"):
                    return self.handle_battle_resolve(parsed.path, body)
                if parsed.path == "/campaign/reset":
                    reset_world()
                    return self.send_json(200, {"ok": True, "world": deepcopy(WORLD)})
                if parsed.path == "/projects/start":
                    return self.handle_project_start(body)
                if parsed.path.startswith("/projects/") and parsed.path.endswith("/contribute"):
                    return self.handle_project_contribute(parsed.path, body)
        except Exception as exc:
            return self.send_json(500, {"ok": False, "error": str(exc)})
        self.send_json(404, {"ok": False, "error": "route not found"})

    def handle_connect(self, body):
        display_name = str(body.get("displayName") or "").strip()
        player_key = str(body.get("playerKey") or display_name).strip()
        company_name = str(body.get("companyName") or "").strip()
        lord_name = str(body.get("lordName") or display_name).strip()
        clan_name = str(body.get("clanName") or f"House {display_name}").strip()
        culture = str(body.get("culture") or "empire").strip().lower()
        player_role = normalize_role(body.get("playerRole"))
        if not display_name:
            return self.send_json(400, {"ok": False, "error": "displayName is required"})
        if not player_key:
            return self.send_json(400, {"ok": False, "error": "playerKey is required"})
        existing = get_player_by_key(player_key)
        if existing:
            existing["displayName"] = display_name
            existing["lordName"] = lord_name or existing.get("lordName") or display_name
            existing["clanName"] = clan_name or existing.get("clanName") or f"House {display_name}"
            existing["culture"] = culture or existing.get("culture") or "empire"
            existing["playerRole"] = player_role or existing.get("playerRole") or "marshal"
            ensure_existing_player_has_home_fief(existing)
            if company_name and not existing.get("companyId"):
                company = create_or_join_company(company_name, existing["playerId"])
                existing["companyId"] = company["companyId"] if company else None
                append_event(
                    "company_joined",
                    f"{existing['displayName']} joined company {company['name']}" if company else f"{existing['displayName']} reconnected",
                    {"playerId": existing["playerId"], "companyId": company["companyId"] if company else None},
                )
                save_world(WORLD)
            update_world_goals()
            return self.send_json(200, snapshot_for(existing["playerId"]))
        duplicate_name = get_player_by_display_name(display_name)
        if duplicate_name:
            return self.send_json(409, {"ok": False, "error": "displayName already taken by another playerKey"})
        player, _party = create_player_session(player_key, display_name, company_name, lord_name, clan_name, culture, player_role)
        update_world_goals()
        return self.send_json(201, snapshot_for(player["playerId"]))

    def handle_move(self, path, body):
        party_id = path.split("/")[2]
        party = get_party(party_id)
        if not party:
            return self.send_json(404, {"ok": False, "error": "party not found"})
        target_node_id = str(body.get("targetNodeId") or "").strip()
        if not target_node_id:
            return self.send_json(400, {"ok": False, "error": "targetNodeId is required"})
        party["locationNodeId"] = target_node_id
        party["status"] = "moving"
        player = get_player(party["ownerPlayerId"])
        if player:
            player["currentSettlementId"] = None
            append_event(
                "party_moved",
                f"{player['displayName']} set course for {target_node_id}",
                {"playerId": player["playerId"], "partyId": party_id, "targetNodeId": target_node_id},
            )
        save_world(WORLD)
        return self.send_json(200, {"ok": True, "world": deepcopy(WORLD), "party": deepcopy(party)})

    def handle_enter(self, path, body):
        settlement_id = path.split("/")[2]
        player_id = str(body.get("playerId") or "").strip()
        player = get_player(player_id)
        if not player:
            return self.send_json(404, {"ok": False, "error": "player not found"})
        settlement = get_settlement(settlement_id)
        if not settlement:
            return self.send_json(404, {"ok": False, "error": "settlement not found"})
        party = get_party(player["partyId"])
        if party:
            party["locationNodeId"] = settlement_id
            party["status"] = "in_settlement"
        player["currentSettlementId"] = settlement_id
        append_event(
            "settlement_entered",
            f"{player['displayName']} entered {settlement['name']}",
            {"playerId": player["playerId"], "settlementId": settlement_id},
        )
        save_world(WORLD)
        return self.send_json(200, {"ok": True, "world": deepcopy(WORLD), "player": deepcopy(player), "settlement": deepcopy(settlement)})

    def handle_recruit(self, path, body):
        settlement_id = path.split("/")[2]
        player_id = str(body.get("playerId") or "").strip()
        requested_count = int(body.get("count") or 0)
        player = get_player(player_id)
        settlement = get_settlement(settlement_id)
        if not player:
            return self.send_json(404, {"ok": False, "error": "player not found"})
        if not settlement:
            return self.send_json(404, {"ok": False, "error": "settlement not found"})
        if not player_in_settlement(player, settlement_id):
            return self.send_json(400, {"ok": False, "error": "player must be inside settlement"})
        party = get_party(player["partyId"])
        if not party:
            return self.send_json(404, {"ok": False, "error": "party not found"})
        acquired, existing_lock = acquire_lock("settlement", settlement_id, player_id)
        if not acquired:
            owner = get_player(existing_lock.get("playerId"))
            return self.send_json(409, {"ok": False, "error": f"settlement action locked by {(owner['displayName'] if owner else 'another player')}"})
        max_affordable = player["gold"] // 25
        available = max(0, int(settlement.get("militia", 0)))
        actual_count = max(0, min(requested_count, max_affordable, available))
        if normalize_role(player.get("playerRole")) == "marshal" and actual_count > 0:
            actual_count = min(actual_count + 2, max_affordable, available)
        if actual_count <= 0:
            release_lock("settlement", settlement_id, player_id)
            return self.send_json(400, {"ok": False, "error": "cannot recruit requested amount"})
        player["gold"] -= actual_count * 25
        party["troopCount"] += actual_count
        settlement["militia"] -= actual_count
        settlement["treasury"] += actual_count * 25
        append_event(
            "recruit",
            f"{player['displayName']} recruited {actual_count} troops in {settlement['name']}",
            {"playerId": player["playerId"], "settlementId": settlement_id, "count": actual_count},
        )
        release_lock("settlement", settlement_id, player_id)
        update_world_goals()
        save_world(WORLD)
        return self.send_json(200, snapshot_for(player["playerId"]))

    def handle_claim(self, path, body):
        settlement_id = path.split("/")[2]
        player_id = str(body.get("playerId") or "").strip()
        player = get_player(player_id)
        settlement = get_settlement(settlement_id)
        if not player:
            return self.send_json(404, {"ok": False, "error": "player not found"})
        if not settlement:
            return self.send_json(404, {"ok": False, "error": "settlement not found"})
        if not player_in_settlement(player, settlement_id):
            return self.send_json(400, {"ok": False, "error": "player must be inside settlement"})
        acquired, existing_lock = acquire_lock("settlement", settlement_id, player_id)
        if not acquired:
            owner = get_player(existing_lock.get("playerId"))
            return self.send_json(409, {"ok": False, "error": f"settlement action locked by {(owner['displayName'] if owner else 'another player')}"})
        if settlement.get("ownerPlayerId") and settlement["ownerPlayerId"] != player_id:
            release_lock("settlement", settlement_id, player_id)
            return self.send_json(409, {"ok": False, "error": "settlement already claimed"})
        if settlement.get("ownerCompanyId") and settlement["ownerCompanyId"] != player.get("companyId"):
            release_lock("settlement", settlement_id, player_id)
            return self.send_json(409, {"ok": False, "error": "settlement owned by another company"})
        claim_cost = 450 if normalize_role(player.get("playerRole")) == "steward" else 500
        if player["gold"] < claim_cost:
            release_lock("settlement", settlement_id, player_id)
            return self.send_json(400, {"ok": False, "error": "not enough gold to claim settlement"})
        player["gold"] -= claim_cost
        previous_owner = get_player(settlement.get("ownerPlayerId")) if settlement.get("ownerPlayerId") else None
        previous_company = get_company(settlement.get("ownerCompanyId")) if settlement.get("ownerCompanyId") else None
        remove_settlement_from_player(previous_owner, settlement_id)
        remove_settlement_from_company(previous_company, settlement_id)
        settlement["ownerPlayerId"] = player_id
        settlement["ownerCompanyId"] = None
        synchronize_settlement_ownership(player, settlement, to_company=False)
        append_event(
            "claim",
            f"{player['displayName']} claimed {settlement['name']} as a personal fief",
            {"playerId": player_id, "settlementId": settlement_id},
        )
        release_lock("settlement", settlement_id, player_id)
        update_world_goals()
        save_world(WORLD)
        return self.send_json(200, snapshot_for(player["playerId"]))

    def handle_grant(self, path, body):
        settlement_id = path.split("/")[2]
        player_id = str(body.get("playerId") or "").strip()
        player = get_player(player_id)
        settlement = get_settlement(settlement_id)
        if not player:
            return self.send_json(404, {"ok": False, "error": "player not found"})
        if not settlement:
            return self.send_json(404, {"ok": False, "error": "settlement not found"})
        if not player_in_settlement(player, settlement_id):
            return self.send_json(400, {"ok": False, "error": "player must be inside settlement"})
        if settlement.get("ownerPlayerId") != player_id:
            return self.send_json(409, {"ok": False, "error": "you do not personally own this settlement"})
        acquired, existing_lock = acquire_lock("settlement", settlement_id, player_id)
        if not acquired:
            owner = get_player(existing_lock.get("playerId"))
            return self.send_json(409, {"ok": False, "error": f"settlement action locked by {(owner['displayName'] if owner else 'another player')}"})
        try:
            company = grant_settlement_to_company(player, settlement)
        except ValueError as exc:
            release_lock("settlement", settlement_id, player_id)
            return self.send_json(400, {"ok": False, "error": str(exc)})
        append_event(
            "grant_company_fief",
            f"{player['displayName']} granted {settlement['name']} to {company['name']}",
            {"playerId": player_id, "settlementId": settlement_id, "companyId": company["companyId"]},
        )
        release_lock("settlement", settlement_id, player_id)
        save_world(WORLD)
        return self.send_json(200, snapshot_for(player["playerId"]))

    def handle_garrison_deposit(self, path, body):
        settlement_id = path.split("/")[2]
        player_id = str(body.get("playerId") or "").strip()
        amount = int(body.get("amount") or 0)
        player = get_player(player_id)
        settlement = get_settlement(settlement_id)
        if not player:
            return self.send_json(404, {"ok": False, "error": "player not found"})
        if not settlement:
            return self.send_json(404, {"ok": False, "error": "settlement not found"})
        if not player_in_settlement(player, settlement_id):
            return self.send_json(400, {"ok": False, "error": "player must be inside settlement"})
        if not can_manage_settlement(player, settlement):
            return self.send_json(403, {"ok": False, "error": "you do not control this settlement"})
        party = get_party(player.get("partyId"))
        if not party:
            return self.send_json(404, {"ok": False, "error": "party not found"})
        acquired, existing_lock = acquire_lock("settlement", settlement_id, player_id)
        if not acquired:
            owner = get_player(existing_lock.get("playerId"))
            return self.send_json(409, {"ok": False, "error": f"settlement action locked by {(owner['displayName'] if owner else 'another player')}"})
        max_transfer = max(0, party.get("troopCount", 0) - 1)
        actual_amount = max(0, min(amount, max_transfer))
        if actual_amount <= 0:
            release_lock("settlement", settlement_id, player_id)
            return self.send_json(400, {"ok": False, "error": "not enough troops to deposit"})
        party["troopCount"] -= actual_amount
        settlement["garrison"] += actual_amount
        append_event(
            "garrison_deposit",
            f"{player['displayName']} moved {actual_amount} troops into the garrison of {settlement['name']}",
            {"playerId": player_id, "settlementId": settlement_id, "amount": actual_amount},
        )
        release_lock("settlement", settlement_id, player_id)
        save_world(WORLD)
        return self.send_json(200, snapshot_for(player["playerId"]))

    def handle_garrison_withdraw(self, path, body):
        settlement_id = path.split("/")[2]
        player_id = str(body.get("playerId") or "").strip()
        amount = int(body.get("amount") or 0)
        player = get_player(player_id)
        settlement = get_settlement(settlement_id)
        if not player:
            return self.send_json(404, {"ok": False, "error": "player not found"})
        if not settlement:
            return self.send_json(404, {"ok": False, "error": "settlement not found"})
        if not player_in_settlement(player, settlement_id):
            return self.send_json(400, {"ok": False, "error": "player must be inside settlement"})
        if not can_manage_settlement(player, settlement):
            return self.send_json(403, {"ok": False, "error": "you do not control this settlement"})
        party = get_party(player.get("partyId"))
        if not party:
            return self.send_json(404, {"ok": False, "error": "party not found"})
        acquired, existing_lock = acquire_lock("settlement", settlement_id, player_id)
        if not acquired:
            owner = get_player(existing_lock.get("playerId"))
            return self.send_json(409, {"ok": False, "error": f"settlement action locked by {(owner['displayName'] if owner else 'another player')}"})
        actual_amount = max(0, min(amount, int(settlement.get("garrison", 0))))
        if actual_amount <= 0:
            release_lock("settlement", settlement_id, player_id)
            return self.send_json(400, {"ok": False, "error": "not enough garrison troops to withdraw"})
        settlement["garrison"] -= actual_amount
        party["troopCount"] += actual_amount
        append_event(
            "garrison_withdraw",
            f"{player['displayName']} withdrew {actual_amount} troops from the garrison of {settlement['name']}",
            {"playerId": player_id, "settlementId": settlement_id, "amount": actual_amount},
        )
        release_lock("settlement", settlement_id, player_id)
        save_world(WORLD)
        return self.send_json(200, snapshot_for(player["playerId"]))

    def handle_upgrade(self, path, body):
        settlement_id = path.split("/")[2]
        player_id = str(body.get("playerId") or "").strip()
        upgrade_type = str(body.get("upgradeType") or "").strip()
        valid_upgrades = {"wallLevel", "granaryLevel", "barracksLevel", "marketLevel"}
        if upgrade_type not in valid_upgrades:
            return self.send_json(400, {"ok": False, "error": "invalid upgrade type"})

        player = get_player(player_id)
        settlement = get_settlement(settlement_id)
        if not player:
            return self.send_json(404, {"ok": False, "error": "player not found"})
        if not settlement:
            return self.send_json(404, {"ok": False, "error": "settlement not found"})
        if not player_in_settlement(player, settlement_id):
            return self.send_json(400, {"ok": False, "error": "player must be inside settlement"})
        if not can_manage_settlement(player, settlement):
            return self.send_json(403, {"ok": False, "error": "you do not control this settlement"})

        acquired, existing_lock = acquire_lock("settlement", settlement_id, player_id)
        if not acquired:
            owner = get_player(existing_lock.get("playerId"))
            return self.send_json(409, {"ok": False, "error": f"settlement action locked by {(owner['displayName'] if owner else 'another player')}"})

        cost = get_upgrade_cost(settlement, upgrade_type)
        inventory = ensure_player_inventory(player)
        tools_available = int(inventory.get("tools", 0))
        tools_used = min(2, tools_available)
        final_cost = max(50, cost - (tools_used * 35))
        if player["gold"] < final_cost:
            release_lock("settlement", settlement_id, player_id)
            return self.send_json(400, {"ok": False, "error": f"not enough gold to upgrade; need {final_cost}"})

        if tools_used > 0:
            inventory["tools"] = max(0, tools_available - tools_used)
        player["gold"] -= final_cost
        settlement[upgrade_type] = int(settlement.get(upgrade_type, 1)) + 1
        append_event(
            "settlement_upgrade",
            f"{player['displayName']} upgraded {settlement['name']} {upgrade_type} to level {settlement[upgrade_type]}",
            {"playerId": player_id, "settlementId": settlement_id, "upgradeType": upgrade_type, "level": settlement[upgrade_type], "goldSpent": final_cost, "toolsUsed": tools_used},
        )
        release_lock("settlement", settlement_id, player_id)
        update_world_goals()
        save_world(WORLD)
        return self.send_json(200, snapshot_for(player["playerId"]))

    def handle_patrol(self, path, body):
        settlement_id = path.split("/")[2]
        player_id = str(body.get("playerId") or "").strip()
        player = get_player(player_id)
        settlement = get_settlement(settlement_id)
        if not player:
            return self.send_json(404, {"ok": False, "error": "player not found"})
        if not settlement:
            return self.send_json(404, {"ok": False, "error": "settlement not found"})
        if not player_in_settlement(player, settlement_id):
            return self.send_json(400, {"ok": False, "error": "player must be inside settlement"})

        party = get_party(player.get("partyId"))
        if not party:
            return self.send_json(404, {"ok": False, "error": "party not found"})
        if party.get("troopCount", 0) < 8:
            return self.send_json(400, {"ok": False, "error": "not enough troops to patrol"})

        acquired, existing_lock = acquire_lock("settlement", settlement_id, player_id)
        if not acquired:
            owner = get_player(existing_lock.get("playerId"))
            return self.send_json(409, {"ok": False, "error": f"settlement action locked by {(owner['displayName'] if owner else 'another player')}"})

        troop_count = int(party.get("troopCount", 0))
        wall_level = int(settlement.get("wallLevel", 1))
        patrol_power = max(1, troop_count // 8) + wall_level
        inventory = ensure_player_inventory(player)
        if normalize_role(player.get("playerRole")) == "quartermaster":
            patrol_power += 2
        if int(player.get("warSupplies", 0)) > 0:
            bonus_supplies = min(2, int(player.get("warSupplies", 0)))
            patrol_power += bonus_supplies
            player["warSupplies"] = max(0, int(player.get("warSupplies", 0)) - bonus_supplies)
        if int(inventory.get("horses", 0)) > 0:
            patrol_power += 1
        casualties = max(0, patrol_power // 4)
        if casualties > 0 and int(inventory.get("medicine", 0)) > 0:
            casualties = max(0, casualties - 1)
            inventory["medicine"] = max(0, int(inventory.get("medicine", 0)) - 1)

        party["troopCount"] = max(1, troop_count - casualties)
        settlement["threatLevel"] = max(0, int(settlement.get("threatLevel", 0)) - max(2, patrol_power))
        settlement["security"] = min(100, int(settlement.get("security", 0)) + max(2, patrol_power))
        settlement["militia"] = min(500, int(settlement.get("militia", 0)) + max(1, patrol_power // 2))
        player["renown"] += 2

        append_event(
            "settlement_patrol",
            f"{player['displayName']} patrolled the lands of {settlement['name']}, reducing local threat.",
            {"playerId": player_id, "settlementId": settlement_id, "casualties": casualties},
        )
        release_lock("settlement", settlement_id, player_id)
        update_world_goals()
        save_world(WORLD)
        return self.send_json(200, snapshot_for(player["playerId"]))

    def handle_resupply(self, path, body):
        settlement_id = path.split("/")[2]
        player_id = str(body.get("playerId") or "").strip()
        amount = int(body.get("amount") or 0)
        player = get_player(player_id)
        settlement = get_settlement(settlement_id)
        if not player:
            return self.send_json(404, {"ok": False, "error": "player not found"})
        if not settlement:
            return self.send_json(404, {"ok": False, "error": "settlement not found"})
        if not player_in_settlement(player, settlement_id):
            return self.send_json(400, {"ok": False, "error": "player must be inside settlement"})

        party = get_party(player.get("partyId"))
        if not party:
            return self.send_json(404, {"ok": False, "error": "party not found"})

        requested_amount = max(0, int(amount))
        role = normalize_role(player.get("playerRole"))
        per_food_cost = 4 if role == "quartermaster" else 5
        max_by_gold = player.get("gold", 0) // per_food_cost
        actual_amount = max(0, min(requested_amount, int(settlement.get("food", 0)), max_by_gold))
        if actual_amount <= 0:
            return self.send_json(400, {"ok": False, "error": "cannot resupply requested amount"})

        player["gold"] -= actual_amount * per_food_cost
        party["cargoFood"] = int(party.get("cargoFood", 0)) + actual_amount
        settlement["food"] = max(0, int(settlement.get("food", 0)) - actual_amount)
        settlement["treasury"] = int(settlement.get("treasury", 0)) + actual_amount * per_food_cost

        append_event(
            "party_resupplied",
            f"{player['displayName']} resupplied {actual_amount} food in {settlement['name']}.",
            {"playerId": player_id, "settlementId": settlement_id, "amount": actual_amount},
        )
        update_world_goals()
        save_world(WORLD)
        return self.send_json(200, snapshot_for(player["playerId"]))

    def handle_repair(self, path, body):
        settlement_id = path.split("/")[2]
        player_id = str(body.get("playerId") or "").strip()
        amount = int(body.get("amount") or 0)
        player = get_player(player_id)
        settlement = get_settlement(settlement_id)
        if not player:
            return self.send_json(404, {"ok": False, "error": "player not found"})
        if not settlement:
            return self.send_json(404, {"ok": False, "error": "settlement not found"})
        if not player_in_settlement(player, settlement_id):
            return self.send_json(400, {"ok": False, "error": "player must be inside settlement"})
        if not can_repair_settlement(player, settlement):
            return self.send_json(403, {"ok": False, "error": "you do not control this settlement"})

        acquired, existing_lock = acquire_lock("settlement", settlement_id, player_id)
        if not acquired:
            owner = get_player(existing_lock.get("playerId"))
            return self.send_json(409, {"ok": False, "error": f"settlement action locked by {(owner['displayName'] if owner else 'another player')}"})

        actual_amount = max(0, min(amount, player.get("gold", 0)))
        if actual_amount <= 0:
            release_lock("settlement", settlement_id, player_id)
            return self.send_json(400, {"ok": False, "error": "invalid repair amount"})

        inventory = ensure_player_inventory(player)
        tool_bonus = min(2, int(inventory.get("tools", 0)))
        if tool_bonus > 0:
            inventory["tools"] = max(0, int(inventory.get("tools", 0)) - tool_bonus)
        player["gold"] -= actual_amount
        settlement["security"] = min(100, int(settlement.get("security", 0)) + max(1, actual_amount // 40) + tool_bonus)
        settlement["prosperity"] = min(10000, int(settlement.get("prosperity", 0)) + max(1, actual_amount // 12) + (tool_bonus * 8))
        settlement["food"] = min(300, int(settlement.get("food", 0)) + max(1, actual_amount // 20) + (tool_bonus * 2))
        settlement["threatLevel"] = max(0, int(settlement.get("threatLevel", 0)) - max(1, actual_amount // 80))
        append_event(
            "settlement_repaired",
            f"{player['displayName']} invested {actual_amount} gold to restore {settlement['name']}.",
            {"playerId": player_id, "settlementId": settlement_id, "amount": actual_amount},
        )
        release_lock("settlement", settlement_id, player_id)
        update_world_goals()
        save_world(WORLD)
        return self.send_json(200, snapshot_for(player["playerId"]))

    def handle_invest(self, path, body):
        settlement_id = path.split("/")[2]
        player_id = str(body.get("playerId") or "").strip()
        amount = int(body.get("amount") or 0)
        player = get_player(player_id)
        settlement = get_settlement(settlement_id)
        if not player:
            return self.send_json(404, {"ok": False, "error": "player not found"})
        if not settlement:
            return self.send_json(404, {"ok": False, "error": "settlement not found"})
        if not player_in_settlement(player, settlement_id):
            return self.send_json(400, {"ok": False, "error": "player must be inside settlement"})
        acquired, existing_lock = acquire_lock("settlement", settlement_id, player_id)
        if not acquired:
            owner = get_player(existing_lock.get("playerId"))
            return self.send_json(409, {"ok": False, "error": f"settlement action locked by {(owner['displayName'] if owner else 'another player')}"})
        actual_amount = max(0, min(amount, player["gold"]))
        if actual_amount <= 0:
            release_lock("settlement", settlement_id, player_id)
            return self.send_json(400, {"ok": False, "error": "invalid investment amount"})
        player["gold"] -= actual_amount
        settlement["treasury"] += actual_amount
        prosperity_gain = actual_amount // 10
        if normalize_role(player.get("playerRole")) == "steward":
            prosperity_gain += max(10, actual_amount // 8)
        settlement["prosperity"] += prosperity_gain
        settlement["security"] += actual_amount // 50
        append_event(
            "invest",
            f"{player['displayName']} invested {actual_amount} gold in {settlement['name']}",
            {"playerId": player_id, "settlementId": settlement_id, "amount": actual_amount},
        )
        release_lock("settlement", settlement_id, player_id)
        update_world_goals()
        save_world(WORLD)
        return self.send_json(200, snapshot_for(player["playerId"]))

    def handle_company_deposit(self, body):
        player_id = str(body.get("playerId") or "").strip()
        amount = int(body.get("amount") or 0)
        player = get_player(player_id)
        if not player:
            return self.send_json(404, {"ok": False, "error": "player not found"})
        company = get_company(player.get("companyId")) if player.get("companyId") else None
        if not company:
            return self.send_json(404, {"ok": False, "error": "company not found"})
        actual_amount = max(0, min(amount, player["gold"]))
        if actual_amount <= 0:
            return self.send_json(400, {"ok": False, "error": "invalid deposit amount"})
        player["gold"] -= actual_amount
        company["treasury"] += actual_amount
        append_event(
            "company_deposit",
            f"{player['displayName']} deposited {actual_amount} gold into {company['name']}",
            {"playerId": player_id, "companyId": company["companyId"], "amount": actual_amount},
        )
        save_world(WORLD)
        return self.send_json(200, snapshot_for(player["playerId"]))

    def handle_company_withdraw(self, body):
        player_id = str(body.get("playerId") or "").strip()
        amount = int(body.get("amount") or 0)
        player = get_player(player_id)
        if not player:
            return self.send_json(404, {"ok": False, "error": "player not found"})
        company = get_company(player.get("companyId")) if player.get("companyId") else None
        if not company:
            return self.send_json(404, {"ok": False, "error": "company not found"})
        actual_amount = max(0, min(amount, company["treasury"]))
        if actual_amount <= 0:
            return self.send_json(400, {"ok": False, "error": "invalid withdraw amount"})
        company["treasury"] -= actual_amount
        player["gold"] += actual_amount
        append_event(
            "company_withdraw",
            f"{player['displayName']} withdrew {actual_amount} gold from {company['name']}",
            {"playerId": player_id, "companyId": company["companyId"], "amount": actual_amount},
        )
        save_world(WORLD)
        return self.send_json(200, snapshot_for(player["playerId"]))

    def handle_player_transfer_gold(self, body):
        from_player_id = str(body.get("fromPlayerId") or "").strip()
        to_player_id = str(body.get("toPlayerId") or "").strip()
        amount = int(body.get("amount") or 0)
        from_player = get_player(from_player_id)
        to_player = get_player(to_player_id)
        if not from_player:
            return self.send_json(404, {"ok": False, "error": "source player not found"})
        if not to_player:
            return self.send_json(404, {"ok": False, "error": "target player not found"})
        if from_player["playerId"] == to_player["playerId"]:
            return self.send_json(400, {"ok": False, "error": "cannot transfer to self"})
        if not from_player.get("companyId") or from_player.get("companyId") != to_player.get("companyId"):
            return self.send_json(403, {"ok": False, "error": "players are not in the same company"})
        if from_player.get("currentSettlementId") != to_player.get("currentSettlementId") or not from_player.get("currentSettlementId"):
            return self.send_json(400, {"ok": False, "error": "players must be in the same settlement"})

        actual_amount = max(0, min(amount, from_player["gold"]))
        if actual_amount <= 0:
            return self.send_json(400, {"ok": False, "error": "invalid transfer amount"})

        from_player["gold"] -= actual_amount
        to_player["gold"] += actual_amount
        append_event(
            "player_gold_transfer",
            f"{from_player['displayName']} sent {actual_amount} gold to {to_player['displayName']}",
            {"fromPlayerId": from_player_id, "toPlayerId": to_player_id, "amount": actual_amount},
        )
        save_world(WORLD)
        return self.send_json(200, snapshot_for(from_player["playerId"]))

    def handle_player_transfer_troops(self, body):
        from_player_id = str(body.get("fromPlayerId") or "").strip()
        to_player_id = str(body.get("toPlayerId") or "").strip()
        amount = int(body.get("amount") or 0)
        from_player = get_player(from_player_id)
        to_player = get_player(to_player_id)
        if not from_player:
            return self.send_json(404, {"ok": False, "error": "source player not found"})
        if not to_player:
            return self.send_json(404, {"ok": False, "error": "target player not found"})
        if from_player["playerId"] == to_player["playerId"]:
            return self.send_json(400, {"ok": False, "error": "cannot transfer to self"})
        if not from_player.get("companyId") or from_player.get("companyId") != to_player.get("companyId"):
            return self.send_json(403, {"ok": False, "error": "players are not in the same company"})
        if from_player.get("currentSettlementId") != to_player.get("currentSettlementId") or not from_player.get("currentSettlementId"):
            return self.send_json(400, {"ok": False, "error": "players must be in the same settlement"})

        from_party = get_party(from_player.get("partyId"))
        to_party = get_party(to_player.get("partyId"))
        if not from_party or not to_party:
            return self.send_json(404, {"ok": False, "error": "party not found"})

        max_transfer = max(0, int(from_party.get("troopCount", 0)) - 1)
        actual_amount = max(0, min(amount, max_transfer))
        if actual_amount <= 0:
            return self.send_json(400, {"ok": False, "error": "not enough troops to transfer"})

        from_party["troopCount"] -= actual_amount
        to_party["troopCount"] += actual_amount
        append_event(
            "player_troop_transfer",
            f"{from_player['displayName']} sent {actual_amount} troops to {to_player['displayName']}",
            {"fromPlayerId": from_player_id, "toPlayerId": to_player_id, "amount": actual_amount},
        )
        save_world(WORLD)
        return self.send_json(200, snapshot_for(from_player["playerId"]))

    def handle_buy_item(self, body):
        player_id = str(body.get("playerId") or "").strip()
        raw_item_id = body.get("itemId")
        amount = int(body.get("amount") or 0)
        player = get_player(player_id)
        if not player:
            return self.send_json(404, {"ok": False, "error": "player not found"})
        try:
            item_id = normalize_item_id(raw_item_id)
        except ValueError as exc:
            return self.send_json(400, {"ok": False, "error": str(exc)})
        actual_amount = max(0, amount)
        if actual_amount <= 0:
            return self.send_json(400, {"ok": False, "error": "invalid item amount"})

        per_item_cost = int(ITEM_CATALOG[item_id]["cost"])
        max_affordable = int(player.get("gold", 0)) // per_item_cost
        actual_amount = min(actual_amount, max_affordable)
        if actual_amount <= 0:
            return self.send_json(400, {"ok": False, "error": f"not enough gold to buy {item_name(item_id)}"})

        inventory = ensure_player_inventory(player)
        player["gold"] -= actual_amount * per_item_cost
        inventory[item_id] = int(inventory.get(item_id, 0)) + actual_amount
        append_event(
            "player_item_bought",
            f"{player['displayName']} bought {actual_amount} {item_name(item_id)}",
            {"playerId": player_id, "itemId": item_id, "amount": actual_amount},
        )
        save_world(WORLD)
        return self.send_json(200, snapshot_for(player["playerId"]))

    def handle_player_transfer_item(self, body):
        from_player_id = str(body.get("fromPlayerId") or "").strip()
        to_player_id = str(body.get("toPlayerId") or "").strip()
        raw_item_id = body.get("itemId")
        amount = int(body.get("amount") or 0)
        from_player = get_player(from_player_id)
        to_player = get_player(to_player_id)
        if not from_player:
            return self.send_json(404, {"ok": False, "error": "source player not found"})
        if not to_player:
            return self.send_json(404, {"ok": False, "error": "target player not found"})
        if from_player["playerId"] == to_player["playerId"]:
            return self.send_json(400, {"ok": False, "error": "cannot transfer to self"})
        if not from_player.get("companyId") or from_player.get("companyId") != to_player.get("companyId"):
            return self.send_json(403, {"ok": False, "error": "players are not in the same company"})
        if from_player.get("currentSettlementId") != to_player.get("currentSettlementId") or not from_player.get("currentSettlementId"):
            return self.send_json(400, {"ok": False, "error": "players must be in the same settlement"})
        try:
            item_id = normalize_item_id(raw_item_id)
        except ValueError as exc:
            return self.send_json(400, {"ok": False, "error": str(exc)})
        from_inventory = ensure_player_inventory(from_player)
        to_inventory = ensure_player_inventory(to_player)
        actual_amount = max(0, min(amount, int(from_inventory.get(item_id, 0))))
        if actual_amount <= 0:
            return self.send_json(400, {"ok": False, "error": f"not enough {item_name(item_id)} to transfer"})

        from_inventory[item_id] = max(0, int(from_inventory.get(item_id, 0)) - actual_amount)
        to_inventory[item_id] = int(to_inventory.get(item_id, 0)) + actual_amount
        append_event(
            "player_item_transfer",
            f"{from_player['displayName']} sent {actual_amount} {item_name(item_id)} to {to_player['displayName']}",
            {"fromPlayerId": from_player_id, "toPlayerId": to_player_id, "itemId": item_id, "amount": actual_amount},
        )
        save_world(WORLD)
        return self.send_json(200, snapshot_for(from_player["playerId"]))

    def handle_player_support_relief(self, body):
        from_player_id = str(body.get("fromPlayerId") or "").strip()
        to_player_id = str(body.get("toPlayerId") or "").strip()
        package_count = int(body.get("packageCount") or 0)
        from_player = get_player(from_player_id)
        to_player = get_player(to_player_id)
        if not from_player:
            return self.send_json(404, {"ok": False, "error": "source player not found"})
        if not to_player:
            return self.send_json(404, {"ok": False, "error": "target player not found"})
        if from_player["playerId"] == to_player["playerId"]:
            return self.send_json(400, {"ok": False, "error": "cannot support self"})
        if not from_player.get("companyId") or from_player.get("companyId") != to_player.get("companyId"):
            return self.send_json(403, {"ok": False, "error": "players are not in the same company"})
        if from_player.get("currentSettlementId") != to_player.get("currentSettlementId") or not from_player.get("currentSettlementId"):
            return self.send_json(400, {"ok": False, "error": "players must be in the same settlement"})

        from_inventory = ensure_player_inventory(from_player)
        to_inventory = ensure_player_inventory(to_player)
        to_party = get_party(to_player.get("partyId"))
        if not to_party:
            return self.send_json(404, {"ok": False, "error": "target party not found"})

        requested = max(0, package_count)
        max_packages = min(
            from_player.get("gold", 0) // 100,
            int(from_player.get("food", 0)) // 10,
            int(from_inventory.get("medicine", 0)),
        )
        actual = min(requested, max_packages)
        if actual <= 0:
            return self.send_json(400, {"ok": False, "error": "not enough resources for a relief package"})

        from_player["gold"] -= actual * 100
        from_player["food"] = max(0, int(from_player.get("food", 0)) - actual * 10)
        from_inventory["medicine"] = max(0, int(from_inventory.get("medicine", 0)) - actual)

        to_player["gold"] += actual * 100
        to_player["food"] = int(to_player.get("food", 0)) + actual * 10
        to_inventory["medicine"] = int(to_inventory.get("medicine", 0)) + actual
        to_party["cargoFood"] = int(to_party.get("cargoFood", 0)) + actual * 6

        append_event(
            "support_relief",
            f"{from_player['displayName']} sent {actual} relief package(s) to {to_player['displayName']}.",
            {"fromPlayerId": from_player_id, "toPlayerId": to_player_id, "packageCount": actual},
        )
        save_world(WORLD)
        return self.send_json(200, snapshot_for(from_player["playerId"]))

    def handle_player_support_reinforce(self, body):
        from_player_id = str(body.get("fromPlayerId") or "").strip()
        to_player_id = str(body.get("toPlayerId") or "").strip()
        package_count = int(body.get("packageCount") or 0)
        from_player = get_player(from_player_id)
        to_player = get_player(to_player_id)
        if not from_player:
            return self.send_json(404, {"ok": False, "error": "source player not found"})
        if not to_player:
            return self.send_json(404, {"ok": False, "error": "target player not found"})
        if from_player["playerId"] == to_player["playerId"]:
            return self.send_json(400, {"ok": False, "error": "cannot support self"})
        if not from_player.get("companyId") or from_player.get("companyId") != to_player.get("companyId"):
            return self.send_json(403, {"ok": False, "error": "players are not in the same company"})
        if from_player.get("currentSettlementId") != to_player.get("currentSettlementId") or not from_player.get("currentSettlementId"):
            return self.send_json(400, {"ok": False, "error": "players must be in the same settlement"})

        from_party = get_party(from_player.get("partyId"))
        to_party = get_party(to_player.get("partyId"))
        if not from_party or not to_party:
            return self.send_json(404, {"ok": False, "error": "party not found"})

        from_inventory = ensure_player_inventory(from_player)
        to_inventory = ensure_player_inventory(to_player)
        requested = max(0, package_count)
        max_packages = min(
            max(0, int(from_party.get("troopCount", 0)) - 1) // 5,
            int(from_inventory.get("weapons", 0)),
            int(from_inventory.get("horses", 0)),
            int(from_player.get("warSupplies", 0)),
        )
        actual = min(requested, max_packages)
        if actual <= 0:
            return self.send_json(400, {"ok": False, "error": "not enough resources for a reinforcement package"})

        from_party["troopCount"] = max(1, int(from_party.get("troopCount", 0)) - actual * 5)
        from_inventory["weapons"] = max(0, int(from_inventory.get("weapons", 0)) - actual)
        from_inventory["horses"] = max(0, int(from_inventory.get("horses", 0)) - actual)
        from_player["warSupplies"] = max(0, int(from_player.get("warSupplies", 0)) - actual)

        to_party["troopCount"] = int(to_party.get("troopCount", 0)) + actual * 5
        to_inventory["weapons"] = int(to_inventory.get("weapons", 0)) + actual
        to_inventory["horses"] = int(to_inventory.get("horses", 0)) + actual
        to_player["warSupplies"] = int(to_player.get("warSupplies", 0)) + actual

        append_event(
            "support_reinforce",
            f"{from_player['displayName']} sent {actual} reinforcement package(s) to {to_player['displayName']}.",
            {"fromPlayerId": from_player_id, "toPlayerId": to_player_id, "packageCount": actual},
        )
        save_world(WORLD)
        return self.send_json(200, snapshot_for(from_player["playerId"]))

    def handle_buy_war_supplies(self, body):
        player_id = str(body.get("playerId") or "").strip()
        amount = int(body.get("amount") or 0)
        player = get_player(player_id)
        if not player:
            return self.send_json(404, {"ok": False, "error": "player not found"})

        actual_amount = max(0, amount)
        if actual_amount <= 0:
            return self.send_json(400, {"ok": False, "error": "invalid war supplies amount"})

        per_supply_cost = 30
        max_affordable = player["gold"] // per_supply_cost
        actual_amount = min(actual_amount, max_affordable)
        if actual_amount <= 0:
            return self.send_json(400, {"ok": False, "error": "not enough gold to buy war supplies"})

        player["gold"] -= actual_amount * per_supply_cost
        player["warSupplies"] = int(player.get("warSupplies", 0)) + actual_amount
        append_event(
            "war_supplies_bought",
            f"{player['displayName']} bought {actual_amount} war supplies",
            {"playerId": player_id, "amount": actual_amount},
        )
        update_world_goals()
        save_world(WORLD)
        return self.send_json(200, snapshot_for(player["playerId"]))

    def handle_company_deposit_food(self, body):
        player_id = str(body.get("playerId") or "").strip()
        amount = int(body.get("amount") or 0)
        player = get_player(player_id)
        if not player:
            return self.send_json(404, {"ok": False, "error": "player not found"})
        company = get_company(player.get("companyId")) if player.get("companyId") else None
        if not company:
            return self.send_json(404, {"ok": False, "error": "company not found"})
        party = get_party(player.get("partyId"))
        if not party:
            return self.send_json(404, {"ok": False, "error": "party not found"})

        actual_amount = max(0, min(amount, int(party.get("cargoFood", 0))))
        if actual_amount <= 0:
            return self.send_json(400, {"ok": False, "error": "invalid food deposit amount"})

        party["cargoFood"] = max(0, int(party.get("cargoFood", 0)) - actual_amount)
        company["sharedFood"] = int(company.get("sharedFood", 0)) + actual_amount
        append_event(
            "company_food_deposit",
            f"{player['displayName']} stored {actual_amount} food in {company['name']}'s supply depot",
            {"playerId": player_id, "companyId": company["companyId"], "amount": actual_amount},
        )
        update_world_goals()
        save_world(WORLD)
        return self.send_json(200, snapshot_for(player["playerId"]))

    def handle_company_withdraw_food(self, body):
        player_id = str(body.get("playerId") or "").strip()
        amount = int(body.get("amount") or 0)
        player = get_player(player_id)
        if not player:
            return self.send_json(404, {"ok": False, "error": "player not found"})
        company = get_company(player.get("companyId")) if player.get("companyId") else None
        if not company:
            return self.send_json(404, {"ok": False, "error": "company not found"})
        party = get_party(player.get("partyId"))
        if not party:
            return self.send_json(404, {"ok": False, "error": "party not found"})

        actual_amount = max(0, min(amount, int(company.get("sharedFood", 0))))
        if actual_amount <= 0:
            return self.send_json(400, {"ok": False, "error": "invalid food withdraw amount"})

        company["sharedFood"] = max(0, int(company.get("sharedFood", 0)) - actual_amount)
        party["cargoFood"] = min(200, int(party.get("cargoFood", 0)) + actual_amount)
        append_event(
            "company_food_withdraw",
            f"{player['displayName']} took {actual_amount} food from {company['name']}'s supply depot",
            {"playerId": player_id, "companyId": company["companyId"], "amount": actual_amount},
        )
        update_world_goals()
        save_world(WORLD)
        return self.send_json(200, snapshot_for(player["playerId"]))

    def handle_company_deposit_war_supplies(self, body):
        player_id = str(body.get("playerId") or "").strip()
        amount = int(body.get("amount") or 0)
        player = get_player(player_id)
        if not player:
            return self.send_json(404, {"ok": False, "error": "player not found"})
        company = get_company(player.get("companyId")) if player.get("companyId") else None
        if not company:
            return self.send_json(404, {"ok": False, "error": "company not found"})

        actual_amount = max(0, min(amount, int(player.get("warSupplies", 0))))
        if actual_amount <= 0:
            return self.send_json(400, {"ok": False, "error": "invalid war supplies deposit amount"})

        player["warSupplies"] = max(0, int(player.get("warSupplies", 0)) - actual_amount)
        company["warSupplies"] = int(company.get("warSupplies", 0)) + actual_amount
        append_event(
            "company_war_supplies_deposit",
            f"{player['displayName']} stored {actual_amount} war supplies in {company['name']}'s armory",
            {"playerId": player_id, "companyId": company["companyId"], "amount": actual_amount},
        )
        update_world_goals()
        save_world(WORLD)
        return self.send_json(200, snapshot_for(player["playerId"]))

    def handle_company_withdraw_war_supplies(self, body):
        player_id = str(body.get("playerId") or "").strip()
        amount = int(body.get("amount") or 0)
        player = get_player(player_id)
        if not player:
            return self.send_json(404, {"ok": False, "error": "player not found"})
        company = get_company(player.get("companyId")) if player.get("companyId") else None
        if not company:
            return self.send_json(404, {"ok": False, "error": "company not found"})

        actual_amount = max(0, min(amount, int(company.get("warSupplies", 0))))
        if actual_amount <= 0:
            return self.send_json(400, {"ok": False, "error": "invalid war supplies withdraw amount"})

        company["warSupplies"] = max(0, int(company.get("warSupplies", 0)) - actual_amount)
        player["warSupplies"] = int(player.get("warSupplies", 0)) + actual_amount
        append_event(
            "company_war_supplies_withdraw",
            f"{player['displayName']} took {actual_amount} war supplies from {company['name']}'s armory",
            {"playerId": player_id, "companyId": company["companyId"], "amount": actual_amount},
        )
        update_world_goals()
        save_world(WORLD)
        return self.send_json(200, snapshot_for(player["playerId"]))

    def handle_company_deposit_item(self, body):
        player_id = str(body.get("playerId") or "").strip()
        raw_item_id = body.get("itemId")
        amount = int(body.get("amount") or 0)
        player = get_player(player_id)
        if not player:
            return self.send_json(404, {"ok": False, "error": "player not found"})
        company = get_company(player.get("companyId")) if player.get("companyId") else None
        if not company:
            return self.send_json(404, {"ok": False, "error": "company not found"})
        try:
            item_id = normalize_item_id(raw_item_id)
        except ValueError as exc:
            return self.send_json(400, {"ok": False, "error": str(exc)})
        inventory = ensure_player_inventory(player)
        storage = ensure_company_item_storage(company)
        actual_amount = max(0, min(amount, int(inventory.get(item_id, 0))))
        if actual_amount <= 0:
            return self.send_json(400, {"ok": False, "error": f"invalid {item_name(item_id)} deposit amount"})

        inventory[item_id] = max(0, int(inventory.get(item_id, 0)) - actual_amount)
        storage[item_id] = int(storage.get(item_id, 0)) + actual_amount
        append_event(
            "company_item_deposit",
            f"{player['displayName']} stored {actual_amount} {item_name(item_id)} in {company['name']}'s depot",
            {"playerId": player_id, "companyId": company["companyId"], "itemId": item_id, "amount": actual_amount},
        )
        save_world(WORLD)
        return self.send_json(200, snapshot_for(player["playerId"]))

    def handle_company_withdraw_item(self, body):
        player_id = str(body.get("playerId") or "").strip()
        raw_item_id = body.get("itemId")
        amount = int(body.get("amount") or 0)
        player = get_player(player_id)
        if not player:
            return self.send_json(404, {"ok": False, "error": "player not found"})
        company = get_company(player.get("companyId")) if player.get("companyId") else None
        if not company:
            return self.send_json(404, {"ok": False, "error": "company not found"})
        try:
            item_id = normalize_item_id(raw_item_id)
        except ValueError as exc:
            return self.send_json(400, {"ok": False, "error": str(exc)})
        inventory = ensure_player_inventory(player)
        storage = ensure_company_item_storage(company)
        actual_amount = max(0, min(amount, int(storage.get(item_id, 0))))
        if actual_amount <= 0:
            return self.send_json(400, {"ok": False, "error": f"invalid {item_name(item_id)} withdraw amount"})

        storage[item_id] = max(0, int(storage.get(item_id, 0)) - actual_amount)
        inventory[item_id] = int(inventory.get(item_id, 0)) + actual_amount
        append_event(
            "company_item_withdraw",
            f"{player['displayName']} took {actual_amount} {item_name(item_id)} from {company['name']}'s depot",
            {"playerId": player_id, "companyId": company["companyId"], "itemId": item_id, "amount": actual_amount},
        )
        save_world(WORLD)
        return self.send_json(200, snapshot_for(player["playerId"]))

    def handle_project_start(self, body):
        player_id = str(body.get("playerId") or "").strip()
        template_id = str(body.get("templateId") or "").strip()
        player = get_player(player_id)
        if not player:
            return self.send_json(404, {"ok": False, "error": "player not found"})
        company = get_company(player.get("companyId")) if player.get("companyId") else None
        if not company:
            return self.send_json(404, {"ok": False, "error": "company not found"})
        try:
            create_company_project(company, template_id, player_id)
        except ValueError as exc:
            return self.send_json(400, {"ok": False, "error": str(exc)})
        update_world_goals()
        save_world(WORLD)
        return self.send_json(200, snapshot_for(player["playerId"]))

    def handle_project_contribute(self, path, body):
        project_id = path.split("/")[2]
        player_id = str(body.get("playerId") or "").strip()
        resource_kind = str(body.get("resourceKind") or "").strip()
        amount = int(body.get("amount") or 0)
        player = get_player(player_id)
        project = get_project(project_id)
        if not player:
            return self.send_json(404, {"ok": False, "error": "player not found"})
        if not project:
            return self.send_json(404, {"ok": False, "error": "project not found"})
        try:
            contribute_to_project(player, project, resource_kind, amount)
        except ValueError as exc:
            return self.send_json(400, {"ok": False, "error": str(exc)})
        update_world_goals()
        save_world(WORLD)
        return self.send_json(200, snapshot_for(player["playerId"]))

    def handle_battle_challenge(self, body):
        player_id = str(body.get("playerId") or "").strip()
        settlement_id = str(body.get("settlementId") or "").strip()
        player = get_player(player_id)
        settlement = get_settlement(settlement_id)
        if not player:
            return self.send_json(404, {"ok": False, "error": "player not found"})
        if not settlement:
            return self.send_json(404, {"ok": False, "error": "settlement not found"})
        if not player_in_settlement(player, settlement_id):
            return self.send_json(400, {"ok": False, "error": "player must be inside settlement"})
        if get_open_battle_at_settlement(settlement_id):
            return self.send_json(409, {"ok": False, "error": "battle already active in this settlement"})

        attacker_company_id = player.get("companyId")
        defender_company_id = settlement.get("ownerCompanyId")
        defender_player_id = settlement.get("ownerPlayerId")
        if attacker_company_id and defender_company_id and attacker_company_id == defender_company_id:
            return self.send_json(409, {"ok": False, "error": "cannot challenge your own company holding"})
        if defender_player_id and defender_player_id == player_id:
            return self.send_json(409, {"ok": False, "error": "cannot challenge your own personal holding"})

        battle = {
            "battleId": next_id("battle"),
            "battleType": "siege",
            "settlementId": settlement_id,
            "settlementName": settlement["name"],
            "status": "open",
            "createdTick": WORLD["tick"],
            "createdByPlayerId": player_id,
            "attackerCompanyId": attacker_company_id,
            "attackerFactionName": None,
            "attackerNpcPower": 0,
            "defenderCompanyId": defender_company_id,
            "defenderPlayerId": defender_player_id,
            "attackerPlayerIds": [player_id],
            "defenderPlayerIds": [],
            "attackerReadyPlayerIds": [player_id],
            "defenderReadyPlayerIds": [],
            "winnerSide": None,
            "resolvedTick": None,
        }

        if defender_player_id and defender_player_id != player_id:
            battle["defenderPlayerIds"].append(defender_player_id)
            battle["defenderReadyPlayerIds"].append(defender_player_id)

        WORLD.setdefault("battles", []).append(battle)
        append_event(
            "battle_challenged",
            f"{player['displayName']} opened a battle for {settlement['name']}",
            {"playerId": player_id, "settlementId": settlement_id, "battleId": battle["battleId"]},
        )
        save_world(WORLD)
        return self.send_json(200, {"ok": True, "battle": deepcopy(battle), "world": deepcopy(WORLD)})

    def handle_battle_join(self, path, body):
        battle_id = path.split("/")[2]
        player_id = str(body.get("playerId") or "").strip()
        side = str(body.get("side") or "").strip().lower()
        battle = get_battle(battle_id)
        player = get_player(player_id)
        if not battle:
            return self.send_json(404, {"ok": False, "error": "battle not found"})
        if battle.get("status") != "open":
            return self.send_json(409, {"ok": False, "error": "battle is not open"})
        if not player:
            return self.send_json(404, {"ok": False, "error": "player not found"})
        if not player_in_settlement(player, battle["settlementId"]):
            return self.send_json(400, {"ok": False, "error": "player must be inside battle settlement"})
        if side not in {"attackers", "defenders"}:
            return self.send_json(400, {"ok": False, "error": "side must be attackers or defenders"})

        player_company_id = player.get("companyId")
        if side == "attackers":
            if battle.get("battleType") != "siege":
                return self.send_json(403, {"ok": False, "error": "raider side is not open to players"})
            if battle.get("attackerCompanyId") and player_company_id != battle.get("attackerCompanyId"):
                return self.send_json(403, {"ok": False, "error": "only attacker alliance members can join attackers"})
            if player_id in battle["defenderPlayerIds"]:
                return self.send_json(409, {"ok": False, "error": "player already joined defenders"})
            if player_id not in battle["attackerPlayerIds"]:
                battle["attackerPlayerIds"].append(player_id)
            if player_id in battle.get("defenderReadyPlayerIds", []):
                battle["defenderReadyPlayerIds"] = [pid for pid in battle.get("defenderReadyPlayerIds", []) if pid != player_id]
            if player_id in battle.get("attackerReadyPlayerIds", []):
                battle["attackerReadyPlayerIds"] = [pid for pid in battle.get("attackerReadyPlayerIds", []) if pid != player_id]
        else:
            defender_company_id = battle.get("defenderCompanyId")
            defender_player_id = battle.get("defenderPlayerId")
            if defender_company_id:
                if player_company_id != defender_company_id:
                    return self.send_json(403, {"ok": False, "error": "only defender alliance members can join defenders"})
            elif defender_player_id and player_id != defender_player_id:
                return self.send_json(403, {"ok": False, "error": "only the defender lord can join defenders here"})
            if player_id in battle["attackerPlayerIds"]:
                return self.send_json(409, {"ok": False, "error": "player already joined attackers"})
            if player_id not in battle["defenderPlayerIds"]:
                battle["defenderPlayerIds"].append(player_id)
            if player_id in battle.get("attackerReadyPlayerIds", []):
                battle["attackerReadyPlayerIds"] = [pid for pid in battle.get("attackerReadyPlayerIds", []) if pid != player_id]
            if player_id in battle.get("defenderReadyPlayerIds", []):
                battle["defenderReadyPlayerIds"] = [pid for pid in battle.get("defenderReadyPlayerIds", []) if pid != player_id]

        append_event(
            "battle_joined",
            f"{player['displayName']} joined the {side} at {battle['settlementName']}",
            {"playerId": player_id, "battleId": battle_id, "side": side},
        )
        save_world(WORLD)
        return self.send_json(200, {"ok": True, "battle": deepcopy(battle), "world": deepcopy(WORLD)})

    def handle_battle_ready(self, path, body):
        battle_id = path.split("/")[2]
        player_id = str(body.get("playerId") or "").strip()
        battle = get_battle(battle_id)
        player = get_player(player_id)
        if not battle:
            return self.send_json(404, {"ok": False, "error": "battle not found"})
        if battle.get("status") != "open":
            return self.send_json(409, {"ok": False, "error": "battle is not open"})
        if not player:
            return self.send_json(404, {"ok": False, "error": "player not found"})

        if player_id in battle.get("attackerPlayerIds", []):
            ready_key = "attackerReadyPlayerIds"
        elif player_id in battle.get("defenderPlayerIds", []):
            ready_key = "defenderReadyPlayerIds"
        else:
            return self.send_json(403, {"ok": False, "error": "only battle participants can mark ready"})

        battle.setdefault(ready_key, [])
        if player_id not in battle[ready_key]:
            battle[ready_key].append(player_id)

        append_event(
            "battle_ready",
            f"{player['displayName']} is ready for the battle at {battle['settlementName']}",
            {"playerId": player_id, "battleId": battle_id},
        )
        save_world(WORLD)
        return self.send_json(200, {"ok": True, "battle": deepcopy(battle), "world": deepcopy(WORLD)})

    def handle_battle_resolve(self, path, body):
        battle_id = path.split("/")[2]
        player_id = str(body.get("playerId") or "").strip()
        battle = get_battle(battle_id)
        resolver = get_player(player_id)
        if not battle:
            return self.send_json(404, {"ok": False, "error": "battle not found"})
        if battle.get("status") != "open":
            return self.send_json(409, {"ok": False, "error": "battle is not open"})
        if not resolver:
            return self.send_json(404, {"ok": False, "error": "player not found"})
        if player_id not in battle.get("attackerPlayerIds", []) and player_id not in battle.get("defenderPlayerIds", []):
            return self.send_json(403, {"ok": False, "error": "only battle participants can resolve this battle"})
        if battle.get("battleType") == "raid":
            if not all_battle_players_ready(battle):
                return self.send_json(409, {"ok": False, "error": "not all defenders are ready yet"})
            resolved = resolve_raid_battle(battle)
            if not resolved:
                return self.send_json(404, {"ok": False, "error": "settlement not found"})
            update_world_goals()
            save_world(WORLD)
            return self.send_json(200, {"ok": True, "battle": deepcopy(battle), "world": deepcopy(WORLD)})
        if battle.get("battleType") == "warband_assault":
            if not all_battle_players_ready(battle):
                return self.send_json(409, {"ok": False, "error": "not all defenders are ready yet"})
            resolved = resolve_warband_assault_battle(battle)
            if not resolved:
                return self.send_json(404, {"ok": False, "error": "settlement not found"})
            update_world_goals()
            save_world(WORLD)
            return self.send_json(200, {"ok": True, "battle": deepcopy(battle), "world": deepcopy(WORLD)})
        if not all_battle_players_ready(battle):
            return self.send_json(409, {"ok": False, "error": "not all joined players are ready yet"})

        settlement = get_settlement(battle["settlementId"])
        if not settlement:
            return self.send_json(404, {"ok": False, "error": "settlement not found"})

        attacker_power = 0
        defender_power = max(0, int(settlement.get("garrison", 0)) * 8 + int(settlement.get("militia", 0)) * 5 + int(settlement.get("security", 0)) * 10)
        attacker_parties = []
        defender_parties = []

        for joined_id in battle.get("attackerPlayerIds", []):
            joined_player = get_player(joined_id)
            joined_party = get_party(joined_player.get("partyId")) if joined_player else None
            if joined_player and joined_party:
                inventory = ensure_player_inventory(joined_player)
                attacker_parties.append((joined_player, joined_party))
                contribution = int(joined_party.get("troopCount", 0)) * 10 + int(joined_player.get("renown", 0)) * 2
                contribution += int(joined_player.get("warSupplies", 0)) * 12
                contribution += min(3, int(inventory.get("weapons", 0))) * 10
                contribution += min(2, int(inventory.get("horses", 0))) * 6
                if normalize_role(joined_player.get("playerRole")) == "marshal":
                    contribution += 40
                attacker_power += contribution

        for joined_id in battle.get("defenderPlayerIds", []):
            joined_player = get_player(joined_id)
            joined_party = get_party(joined_player.get("partyId")) if joined_player else None
            if joined_player and joined_party:
                inventory = ensure_player_inventory(joined_player)
                defender_parties.append((joined_player, joined_party))
                contribution = int(joined_party.get("troopCount", 0)) * 9 + int(joined_player.get("renown", 0)) * 2
                contribution += int(joined_player.get("warSupplies", 0)) * 10
                contribution += min(2, int(inventory.get("weapons", 0))) * 8
                contribution += min(2, int(inventory.get("horses", 0))) * 4
                defender_power += contribution

        if attacker_power <= 0:
            return self.send_json(400, {"ok": False, "error": "attackers have no battle power"})

        attacker_victory = attacker_power >= defender_power
        for joined_player, joined_party in attacker_parties:
            inventory = ensure_player_inventory(joined_player)
            supply_spent = min(5, int(joined_player.get("warSupplies", 0)))
            joined_player["warSupplies"] = max(0, int(joined_player.get("warSupplies", 0)) - supply_spent)
            losses = max(1, int(settlement.get("garrison", 0)) // 12 + 1)
            if attacker_victory:
                losses = max(1, losses - min(2, supply_spent // 2))
            if int(inventory.get("medicine", 0)) > 0:
                losses = max(1, losses - 1)
                inventory["medicine"] = max(0, int(inventory.get("medicine", 0)) - 1)
            joined_party["troopCount"] = max(1, int(joined_party.get("troopCount", 0)) - losses)

        for joined_player, joined_party in defender_parties:
            inventory = ensure_player_inventory(joined_player)
            supply_spent = min(4, int(joined_player.get("warSupplies", 0)))
            joined_player["warSupplies"] = max(0, int(joined_player.get("warSupplies", 0)) - supply_spent)
            losses = max(1, max(2, int(attacker_power // 120)))
            losses = max(1, losses - min(2, supply_spent // 2))
            if int(inventory.get("medicine", 0)) > 0:
                losses = max(1, losses - 1)
                inventory["medicine"] = max(0, int(inventory.get("medicine", 0)) - 1)
            joined_party["troopCount"] = max(1, int(joined_party.get("troopCount", 0)) - losses)

        if attacker_victory:
            primary_attacker = get_player(battle["attackerPlayerIds"][0]) if battle.get("attackerPlayerIds") else None
            previous_owner = get_player(settlement.get("ownerPlayerId")) if settlement.get("ownerPlayerId") else None
            previous_company = get_company(settlement.get("ownerCompanyId")) if settlement.get("ownerCompanyId") else None
            remove_settlement_from_player(previous_owner, battle["settlementId"])
            remove_settlement_from_company(previous_company, battle["settlementId"])
            if primary_attacker:
                settlement["ownerPlayerId"] = primary_attacker["playerId"]
                settlement["ownerCompanyId"] = None
                synchronize_settlement_ownership(primary_attacker, settlement, to_company=False)
                primary_attacker["renown"] += 20
                primary_attacker["gold"] += 200
                if previous_owner:
                    update_rival_grudge("rival-frontier", "player", primary_attacker["playerId"], primary_attacker.get("lordName") or primary_attacker["displayName"], 2)
                    update_rival_grudge("rival-frontier", "player", previous_owner["playerId"], previous_owner.get("lordName") or previous_owner["displayName"], 1)
            settlement["garrison"] = max(20, int(settlement.get("garrison", 0)) // 2)
            settlement["militia"] = max(10, int(settlement.get("militia", 0)) // 2)
            battle["winnerSide"] = "attackers"
            append_event(
                "battle_resolved",
                f"Attackers won the battle for {battle['settlementName']}",
                {"battleId": battle_id, "winnerSide": "attackers", "settlementId": battle["settlementId"]},
            )
        else:
            settlement["security"] = min(100, int(settlement.get("security", 0)) + 5)
            battle["winnerSide"] = "defenders"
            append_event(
                "battle_resolved",
                f"Defenders held {battle['settlementName']}",
                {"battleId": battle_id, "winnerSide": "defenders", "settlementId": battle["settlementId"]},
            )

        battle["status"] = "resolved"
        battle["resolvedTick"] = WORLD["tick"]
        update_world_goals()
        save_world(WORLD)
        return self.send_json(200, {"ok": True, "battle": deepcopy(battle), "world": deepcopy(WORLD)})

    def handle_assault(self, path, body):
        settlement_id = path.split("/")[2]
        player_id = str(body.get("playerId") or "").strip()
        player = get_player(player_id)
        settlement = get_settlement(settlement_id)
        if not player:
            return self.send_json(404, {"ok": False, "error": "player not found"})
        if not settlement:
            return self.send_json(404, {"ok": False, "error": "settlement not found"})
        party = get_party(player["partyId"])
        if not party:
            return self.send_json(404, {"ok": False, "error": "party not found"})
        acquired, existing_lock = acquire_lock("settlement", settlement_id, player_id, duration_ticks=3)
        if not acquired:
            owner = get_player(existing_lock.get("playerId"))
            return self.send_json(409, {"ok": False, "error": f"settlement assault locked by {(owner['displayName'] if owner else 'another player')}"})

        attackers = party["troopCount"]
        defenders = int(settlement.get("garrison", 0)) + int(settlement.get("militia", 0))
        if attackers <= 0:
            return self.send_json(400, {"ok": False, "error": "no troops available"})

        attack_power = attackers * 10 + player.get("renown", 0) * 2
        inventory = ensure_player_inventory(player)
        attacker_losses = max(1, min(attackers - 1 if attackers > 1 else 1, defenders // 6 + 2))
        if normalize_role(player.get("playerRole")) == "marshal":
            attack_power += 40
        if int(player.get("warSupplies", 0)) > 0:
            assault_supplies = min(5, int(player.get("warSupplies", 0)))
            attack_power += assault_supplies * 12
            attacker_losses = max(1, attacker_losses - min(2, assault_supplies // 2))
            player["warSupplies"] = max(0, int(player.get("warSupplies", 0)) - assault_supplies)
        attack_power += min(3, int(inventory.get("weapons", 0))) * 10
        attack_power += min(2, int(inventory.get("horses", 0))) * 6
        if int(inventory.get("medicine", 0)) > 0:
            attacker_losses = max(1, attacker_losses - 1)
            inventory["medicine"] = max(0, int(inventory.get("medicine", 0)) - 1)
        defense_power = defenders * 8 + settlement.get("security", 0) * 10
        defender_losses = max(5, attackers // 2)

        party["troopCount"] = max(1, attackers - attacker_losses)
        settlement["garrison"] = max(0, settlement.get("garrison", 0) - defender_losses)
        settlement["militia"] = max(0, settlement.get("militia", 0) - max(0, defender_losses // 2))

        victory = attack_power >= defense_power or (settlement["garrison"] + settlement["militia"]) <= 10
        if victory:
            previous_owner = get_player(settlement.get("ownerPlayerId")) if settlement.get("ownerPlayerId") else None
            previous_company = get_company(settlement.get("ownerCompanyId")) if settlement.get("ownerCompanyId") else None
            remove_settlement_from_player(previous_owner, settlement_id)
            remove_settlement_from_company(previous_company, settlement_id)
            settlement["ownerPlayerId"] = player_id
            settlement["ownerCompanyId"] = None
            synchronize_settlement_ownership(player, settlement, to_company=False)
            append_event(
                "assault_victory",
                f"{player['displayName']} captured {settlement['name']} as a personal fief",
                {"playerId": player_id, "settlementId": settlement_id},
            )
            player["renown"] += 25
            player["gold"] += 150
        else:
            append_event(
                "assault_failed",
                f"{player['displayName']} failed to take {settlement['name']}",
                {"playerId": player_id, "settlementId": settlement_id},
            )

        release_lock("settlement", settlement_id, player_id)
        update_world_goals()
        save_world(WORLD)
        return self.send_json(200, snapshot_for(player["playerId"]))

    def handle_complete_contract(self, path, body):
        contract_id = path.split("/")[2]
        player_id = str(body.get("playerId") or "").strip()
        player = get_player(player_id)
        contract = get_contract(contract_id)
        if not player:
            return self.send_json(404, {"ok": False, "error": "player not found"})
        if not contract:
            return self.send_json(404, {"ok": False, "error": "contract not found"})
        if contract.get("status") != "open":
            return self.send_json(409, {"ok": False, "error": "contract already resolved"})
        if not player_in_settlement(player, contract["settlementId"]):
            return self.send_json(400, {"ok": False, "error": "player must be inside contract settlement"})

        complete_contract(player, contract)
        ensure_contract_pool()
        update_world_goals()
        save_world(WORLD)
        return self.send_json(200, snapshot_for(player["playerId"]))

    def read_json(self):
        content_length = int(self.headers.get("Content-Length") or 0)
        if content_length <= 0:
            return {}
        raw = self.rfile.read(content_length)
        if not raw:
            return {}
        return json.loads(raw.decode("utf-8"))

    def send_json(self, status_code, payload):
        encoded = json.dumps(payload, indent=2, ensure_ascii=False).encode("utf-8")
        self.send_response(status_code)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.send_header("Content-Length", str(len(encoded)))
        self.end_headers()
        self.wfile.write(encoded)

    def log_message(self, format, *args):
        return


def main():
    server = ThreadingHTTPServer((HOST, PORT), PersistentWorldHandler)
    print(f"Persistent world server listening on http://{HOST}:{PORT}")
    print(f"Local loopback: http://127.0.0.1:{PORT}")
    print(f"State file: {STATE_PATH}")
    server.serve_forever()


if __name__ == "__main__":
    main()
