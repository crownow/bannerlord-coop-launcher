using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using PersistentWorldMVP.Models;
using PersistentWorldMVP.Networking;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace PersistentWorldMVP.Behaviors
{
    public class PersistentWorldBehavior : CampaignBehaviorBase
    {
        private static readonly string[] InventoryItemOrder = { "medicine", "tools", "weapons", "horses" };
        private static readonly Dictionary<string, string> InventoryItemNames = new Dictionary<string, string>
        {
            { "medicine", "Medicine" },
            { "tools", "Tools" },
            { "weapons", "Weapons" },
            { "horses", "Horses" }
        };

        private bool _didInitialConnect;
        private bool _didRegisterDynamicSettlementOptions;
        private ConnectResponseDto _lastSnapshot;
        private PlayersResponseDto _lastPlayersSnapshot;
        private EventsResponseDto _lastEventsSnapshot;
        private ContractsResponseDto _lastContractsSnapshot;
        private GoalsResponseDto _lastGoalsSnapshot;
        private BattlesResponseDto _lastBattlesSnapshot;
        private ProjectsResponseDto _lastProjectsSnapshot;
        private string _playerKey = PersistentWorldConfig.PlayerKey;
        private string _playerDisplayName = PersistentWorldConfig.DefaultDisplayName;
        private string _lordName = PersistentWorldConfig.DefaultLordName;
        private string _clanName = PersistentWorldConfig.DefaultClanName;
        private string _culture = PersistentWorldConfig.DefaultCulture;
        private string _companyName = PersistentWorldConfig.DefaultCompanyName;
        private string _playerRole = PersistentWorldConfig.DefaultPlayerRole;

        public override void RegisterEvents()
        {
            CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, OnSessionLaunched);
            CampaignEvents.HourlyTickEvent.AddNonSerializedListener(this, OnHourlyTick);
        }

        public override void SyncData(IDataStore dataStore)
        {
            dataStore.SyncData("_didInitialConnect", ref _didInitialConnect);
            dataStore.SyncData("_playerKey", ref _playerKey);
            dataStore.SyncData("_playerDisplayName", ref _playerDisplayName);
            dataStore.SyncData("_lordName", ref _lordName);
            dataStore.SyncData("_clanName", ref _clanName);
            dataStore.SyncData("_culture", ref _culture);
            dataStore.SyncData("_companyName", ref _companyName);
            dataStore.SyncData("_playerRole", ref _playerRole);
        }

        private void OnSessionLaunched(CampaignGameStarter starter)
        {
            TryInitialConnect();
            RegisterHubMenu(starter);
            RegisterLogisticsMenus(starter);
            RegisterWarMenus(starter);
            RegisterProjectMenus(starter);
            RegisterTownOptions(starter);
            RegisterDynamicSettlementOptions(starter);
        }

        private void OnHourlyTick()
        {
            if (!_didInitialConnect)
            {
                TryInitialConnect();
            }
        }

        private void RegisterHubMenu(CampaignGameStarter starter)
        {
            starter.AddGameMenu(
                "pw_hub",
                "{=pw_hub_menu_title}Persistent World Command Center",
                args =>
                {
                    TryInitialConnect(true);
                }
            );

            starter.AddGameMenuOption(
                "pw_hub",
                "pw_hub_briefing",
                "{=pw_hub_briefing}Session Briefing",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return true;
                },
                args =>
                {
                    ShowPopup("Session Briefing", BuildSessionBriefingText());
                },
                false,
                1
            );

            starter.AddGameMenuOption(
                "pw_hub",
                "pw_hub_status",
                "{=pw_hub_status}Status",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return true;
                },
                args =>
                {
                    ShowPopup("Persistent World Status", BuildSummaryText());
                },
                false,
                2
            );

            starter.AddGameMenuOption(
                "pw_hub",
                "pw_hub_players",
                "{=pw_hub_players}Players",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return true;
                },
                args =>
                {
                    RefreshPlayersSnapshot();
                    ShowPopup("Players", BuildPlayersSummaryText());
                },
                false,
                3
            );

            starter.AddGameMenuOption(
                "pw_hub",
                "pw_hub_my_lord",
                "{=pw_hub_my_lord}My Lord",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return true;
                },
                args =>
                {
                    ShowPopup("My Lord", BuildMyLordSummaryText());
                },
                false,
                4
            );

            starter.AddGameMenuOption(
                "pw_hub",
                "pw_hub_my_fiefs",
                "{=pw_hub_my_fiefs}My Fiefs",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return true;
                },
                args =>
                {
                    ShowPopup("My Fiefs", BuildMyFiefsSummaryText());
                },
                false,
                5
            );

            starter.AddGameMenuOption(
                "pw_hub",
                "pw_hub_company_fiefs",
                "{=pw_hub_company_fiefs}Company Holdings",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return true;
                },
                args =>
                {
                    ShowPopup("Company Holdings", BuildCompanyHoldingsSummaryText());
                },
                false,
                6
            );

            starter.AddGameMenuOption(
                "pw_hub",
                "pw_hub_settlements",
                "{=pw_hub_settlements}Settlements",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return true;
                },
                args =>
                {
                    ShowPopup("Settlements", BuildSettlementsSummaryText());
                },
                false,
                7
            );

            starter.AddGameMenuOption(
                "pw_hub",
                "pw_hub_contracts",
                "{=pw_hub_contracts}Contracts",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return true;
                },
                args =>
                {
                    RefreshContractsSnapshot();
                    ShowPopup("Contracts", BuildContractsSummaryText());
                },
                false,
                8
            );

            starter.AddGameMenuOption(
                "pw_hub",
                "pw_hub_goals",
                "{=pw_hub_goals}Campaign Goals",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return true;
                },
                args =>
                {
                    RefreshGoalsSnapshot();
                    ShowPopup("Campaign Goals", BuildGoalsSummaryText());
                },
                false,
                9
            );

            starter.AddGameMenuOption(
                "pw_hub",
                "pw_hub_projects",
                "{=pw_hub_projects}Projects",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return true;
                },
                args =>
                {
                    GameMenu.SwitchToMenu("pw_projects");
                },
                false,
                10
            );

            starter.AddGameMenuOption(
                "pw_hub",
                "pw_hub_threats",
                "{=pw_hub_threats}Threats",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return true;
                },
                args =>
                {
                    ShowPopup("Threats", BuildThreatsSummaryText());
                },
                false,
                11
            );

            starter.AddGameMenuOption(
                "pw_hub",
                "pw_hub_logistics",
                "{=pw_hub_logistics}Logistics",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return true;
                },
                args =>
                {
                    GameMenu.SwitchToMenu("pw_logistics");
                },
                false,
                12
            );

            starter.AddGameMenuOption(
                "pw_hub",
                "pw_hub_war_room",
                "{=pw_hub_war_room}War Room",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return true;
                },
                args =>
                {
                    GameMenu.SwitchToMenu("pw_war");
                },
                false,
                13
            );

            starter.AddGameMenuOption(
                "pw_hub",
                "pw_hub_battles",
                "{=pw_hub_battles}Battles",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return true;
                },
                args =>
                {
                    RefreshBattlesSnapshot();
                    ShowPopup("Battles", BuildBattlesSummaryText());
                },
                false,
                14
            );

            starter.AddGameMenuOption(
                "pw_hub",
                "pw_hub_events",
                "{=pw_hub_events}Events",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return true;
                },
                args =>
                {
                    RefreshEventsSnapshot();
                    ShowPopup("Events", BuildEventsSummaryText());
                },
                false,
                15
            );

            starter.AddGameMenuOption(
                "pw_hub",
                "pw_hub_tick",
                "{=pw_hub_tick}Advance Tick",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.HostileAction;
                    return true;
                },
                args =>
                {
                    AdvanceTick();
                },
                false,
                14
            );

            starter.AddGameMenuOption(
                "pw_hub",
                "pw_hub_reset_campaign",
                "{=pw_hub_reset_campaign}Reset Campaign",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.HostileAction;
                    return true;
                },
                args =>
                {
                    ResetCampaign();
                },
                false,
                16
            );

            starter.AddGameMenuOption(
                "pw_hub",
                "pw_hub_back",
                "{=pw_hub_back}Back To Town",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Leave;
                    return true;
                },
                args =>
                {
                    GameMenu.SwitchToMenu("town");
                },
                false,
                99
            );
        }

        private void RegisterLogisticsMenus(CampaignGameStarter starter)
        {
            starter.AddGameMenu(
                "pw_logistics",
                "{=pw_logistics_menu_title}Persistent World Logistics",
                args =>
                {
                    TryInitialConnect(true);
                }
            );

            starter.AddGameMenuOption(
                "pw_logistics",
                "pw_logistics_overview",
                "{=pw_logistics_overview}Overview",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return true;
                },
                args =>
                {
                    ShowPopup("Logistics Overview", BuildInventorySummaryText());
                },
                false,
                1
            );

            starter.AddGameMenuOption(
                "pw_logistics",
                "pw_logistics_transfer_gold",
                "{=pw_logistics_transfer_gold}Transfer Gold To Ally",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Trade;
                    return ResolveLocalAllyTransferTarget() != null;
                },
                args =>
                {
                    TransferGoldToLocalAlly();
                },
                false,
                2
            );

            starter.AddGameMenuOption(
                "pw_logistics",
                "pw_logistics_transfer_troops",
                "{=pw_logistics_transfer_troops}Transfer Troops To Ally",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return ResolveLocalAllyTroopTransferTarget() != null;
                },
                args =>
                {
                    TransferTroopsToLocalAlly();
                },
                false,
                3
            );

            starter.AddGameMenuOption(
                "pw_logistics",
                "pw_logistics_transfer_medicine",
                "{=pw_logistics_transfer_medicine}Transfer Medicine To Ally",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Trade;
                    return ResolveLocalAllyInventoryTransferTarget("medicine") != null;
                },
                args =>
                {
                    TransferItemToLocalAlly("medicine");
                },
                false,
                4
            );

            starter.AddGameMenuOption(
                "pw_logistics",
                "pw_logistics_transfer_tools",
                "{=pw_logistics_transfer_tools}Transfer Tools To Ally",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Trade;
                    return ResolveLocalAllyInventoryTransferTarget("tools") != null;
                },
                args =>
                {
                    TransferItemToLocalAlly("tools");
                },
                false,
                5
            );

            starter.AddGameMenuOption(
                "pw_logistics",
                "pw_logistics_transfer_weapons",
                "{=pw_logistics_transfer_weapons}Transfer Weapons To Ally",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Trade;
                    return ResolveLocalAllyInventoryTransferTarget("weapons") != null;
                },
                args =>
                {
                    TransferItemToLocalAlly("weapons");
                },
                false,
                6
            );

            starter.AddGameMenuOption(
                "pw_logistics",
                "pw_logistics_transfer_horses",
                "{=pw_logistics_transfer_horses}Transfer Horses To Ally",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Trade;
                    return ResolveLocalAllyInventoryTransferTarget("horses") != null;
                },
                args =>
                {
                    TransferItemToLocalAlly("horses");
                },
                false,
                7
            );

            starter.AddGameMenuOption(
                "pw_logistics",
                "pw_logistics_support_relief",
                "{=pw_logistics_support_relief}Send Relief Package To Ally",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Trade;
                    return ResolveLocalAllyTransferTarget() != null;
                },
                args =>
                {
                    SendReliefPackageToLocalAlly();
                },
                false,
                8
            );

            starter.AddGameMenuOption(
                "pw_logistics",
                "pw_logistics_support_reinforce",
                "{=pw_logistics_support_reinforce}Send Reinforcement Package To Ally",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return ResolveLocalAllyTroopTransferTarget() != null;
                },
                args =>
                {
                    SendReinforcementPackageToLocalAlly();
                },
                false,
                9
            );

            starter.AddGameMenuOption(
                "pw_logistics",
                "pw_logistics_buy_medicine",
                "{=pw_logistics_buy_medicine}Market: Buy Supplies",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Trade;
                    return CanActInCurrentSettlement();
                },
                args =>
                {
                    GameMenu.SwitchToMenu("pw_logistics_market");
                },
                false,
                10
            );

            starter.AddGameMenuOption(
                "pw_logistics",
                "pw_logistics_buy_tools",
                "{=pw_logistics_buy_tools}Company Depot: Food",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Trade;
                    return _lastSnapshot != null && _lastSnapshot.Player != null && !string.IsNullOrEmpty(_lastSnapshot.Player.CompanyId);
                },
                args =>
                {
                    GameMenu.SwitchToMenu("pw_logistics_food");
                },
                false,
                11
            );

            starter.AddGameMenuOption(
                "pw_logistics",
                "pw_logistics_buy_weapons",
                "{=pw_logistics_buy_weapons}Company Armory: War Supplies",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Trade;
                    return _lastSnapshot != null && _lastSnapshot.Player != null && !string.IsNullOrEmpty(_lastSnapshot.Player.CompanyId);
                },
                args =>
                {
                    GameMenu.SwitchToMenu("pw_logistics_armory");
                },
                false,
                12
            );

            starter.AddGameMenuOption(
                "pw_logistics",
                "pw_logistics_buy_horses",
                "{=pw_logistics_buy_horses}Company Depot: Items",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Trade;
                    return _lastSnapshot != null && _lastSnapshot.Player != null && !string.IsNullOrEmpty(_lastSnapshot.Player.CompanyId);
                },
                args =>
                {
                    GameMenu.SwitchToMenu("pw_logistics_items");
                },
                false,
                13
            );

            starter.AddGameMenuOption(
                "pw_logistics",
                "pw_logistics_projects",
                "{=pw_logistics_projects}Projects",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return true;
                },
                args =>
                {
                    GameMenu.SwitchToMenu("pw_projects");
                },
                false,
                14
            );

            starter.AddGameMenuOption(
                "pw_logistics",
                "pw_logistics_back",
                "{=pw_logistics_back}Back To Hub",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Leave;
                    return true;
                },
                args =>
                {
                    GameMenu.SwitchToMenu("pw_hub");
                },
                false,
                99
            );

            starter.AddGameMenu(
                "pw_logistics_market",
                "{=pw_logistics_market_title}Persistent World Market",
                args => { TryInitialConnect(true); }
            );

            starter.AddGameMenuOption("pw_logistics_market", "pw_logistics_market_overview", "{=pw_logistics_market_overview}Overview",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Manage; return true; },
                args => { ShowPopup("Market & Personal Stores", BuildInventorySummaryText()); }, false, 1);

            starter.AddGameMenuOption("pw_logistics_market", "pw_logistics_market_buy_medicine", "{=pw_logistics_market_buy_medicine}Buy Medicine",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Trade; return CanActInCurrentSettlement(); },
                args => { PromptBuyItem("medicine", 1, 2, 5, 10); }, false, 2);

            starter.AddGameMenuOption("pw_logistics_market", "pw_logistics_market_buy_tools", "{=pw_logistics_market_buy_tools}Buy Tools",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Trade; return CanActInCurrentSettlement(); },
                args => { PromptBuyItem("tools", 1, 2, 5, 10); }, false, 3);

            starter.AddGameMenuOption("pw_logistics_market", "pw_logistics_market_buy_weapons", "{=pw_logistics_market_buy_weapons}Buy Weapons",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Trade; return CanActInCurrentSettlement(); },
                args => { PromptBuyItem("weapons", 1, 2, 5, 10); }, false, 4);

            starter.AddGameMenuOption("pw_logistics_market", "pw_logistics_market_buy_horses", "{=pw_logistics_market_buy_horses}Buy Horses",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Trade; return CanActInCurrentSettlement(); },
                args => { PromptBuyItem("horses", 1, 2, 5); }, false, 5);

            starter.AddGameMenuOption("pw_logistics_market", "pw_logistics_market_buy_war_supplies", "{=pw_logistics_market_buy_war_supplies}Buy War Supplies",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Trade; return CanActInCurrentSettlement(); },
                args => { PromptBuyWarSupplies(1, 5, 10, 20); }, false, 6);

            starter.AddGameMenuOption("pw_logistics_market", "pw_logistics_market_back", "{=pw_logistics_market_back}Back To Logistics",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Leave; return true; },
                args => { GameMenu.SwitchToMenu("pw_logistics"); }, false, 99);

            starter.AddGameMenu(
                "pw_logistics_food",
                "{=pw_logistics_food_title}Company Food Depot",
                args => { TryInitialConnect(true); }
            );

            starter.AddGameMenuOption("pw_logistics_food", "pw_logistics_food_overview", "{=pw_logistics_food_overview}Overview",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Manage; return true; },
                args => { ShowPopup("Company Food Depot", BuildInventorySummaryText()); }, false, 1);

            starter.AddGameMenuOption("pw_logistics_food", "pw_logistics_food_store", "{=pw_logistics_food_store}Store Food",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Trade; return GetPlayerFoodAmount() > 0; },
                args => { PromptFoodDepotDeposit(5, 10, 20, 50); }, false, 2);

            starter.AddGameMenuOption("pw_logistics_food", "pw_logistics_food_take", "{=pw_logistics_food_take}Take Food",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Trade; return GetCompanyFoodAmount() > 0; },
                args => { PromptFoodDepotWithdraw(5, 10, 20, 50); }, false, 3);

            starter.AddGameMenuOption("pw_logistics_food", "pw_logistics_food_back", "{=pw_logistics_food_back}Back To Logistics",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Leave; return true; },
                args => { GameMenu.SwitchToMenu("pw_logistics"); }, false, 99);

            starter.AddGameMenu(
                "pw_logistics_armory",
                "{=pw_logistics_armory_title}Company Armory",
                args => { TryInitialConnect(true); }
            );

            starter.AddGameMenuOption("pw_logistics_armory", "pw_logistics_armory_overview", "{=pw_logistics_armory_overview}Overview",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Manage; return true; },
                args => { ShowPopup("Company Armory", BuildInventorySummaryText()); }, false, 1);

            starter.AddGameMenuOption("pw_logistics_armory", "pw_logistics_armory_store", "{=pw_logistics_armory_store}Store War Supplies",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Trade; return GetPlayerWarSuppliesAmount() > 0; },
                args => { PromptWarSuppliesDeposit(1, 5, 10, 20); }, false, 2);

            starter.AddGameMenuOption("pw_logistics_armory", "pw_logistics_armory_take", "{=pw_logistics_armory_take}Take War Supplies",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Trade; return GetCompanyWarSuppliesAmount() > 0; },
                args => { PromptWarSuppliesWithdraw(1, 5, 10, 20); }, false, 3);

            starter.AddGameMenuOption("pw_logistics_armory", "pw_logistics_armory_back", "{=pw_logistics_armory_back}Back To Logistics",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Leave; return true; },
                args => { GameMenu.SwitchToMenu("pw_logistics"); }, false, 99);

            starter.AddGameMenu(
                "pw_logistics_items",
                "{=pw_logistics_items_title}Company Item Depot",
                args => { TryInitialConnect(true); }
            );

            starter.AddGameMenuOption("pw_logistics_items", "pw_logistics_items_overview", "{=pw_logistics_items_overview}Overview",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Manage; return true; },
                args => { ShowPopup("Company Item Depot", BuildInventorySummaryText()); }, false, 1);

            starter.AddGameMenuOption("pw_logistics_items", "pw_logistics_items_store_medicine", "{=pw_logistics_items_store_medicine}Store Medicine",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Trade; return GetPlayerInventoryAmount("medicine") > 0; },
                args => { PromptCompanyItemDeposit("medicine", 1, 2, 5, 10); }, false, 2);

            starter.AddGameMenuOption("pw_logistics_items", "pw_logistics_items_take_medicine", "{=pw_logistics_items_take_medicine}Take Medicine",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Trade; return GetCompanyInventoryAmount("medicine") > 0; },
                args => { PromptCompanyItemWithdraw("medicine", 1, 2, 5, 10); }, false, 3);

            starter.AddGameMenuOption("pw_logistics_items", "pw_logistics_items_store_tools", "{=pw_logistics_items_store_tools}Store Tools",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Trade; return GetPlayerInventoryAmount("tools") > 0; },
                args => { PromptCompanyItemDeposit("tools", 1, 2, 5, 10); }, false, 4);

            starter.AddGameMenuOption("pw_logistics_items", "pw_logistics_items_take_tools", "{=pw_logistics_items_take_tools}Take Tools",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Trade; return GetCompanyInventoryAmount("tools") > 0; },
                args => { PromptCompanyItemWithdraw("tools", 1, 2, 5, 10); }, false, 5);

            starter.AddGameMenuOption("pw_logistics_items", "pw_logistics_items_store_weapons", "{=pw_logistics_items_store_weapons}Store Weapons",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Trade; return GetPlayerInventoryAmount("weapons") > 0; },
                args => { PromptCompanyItemDeposit("weapons", 1, 2, 5, 10); }, false, 6);

            starter.AddGameMenuOption("pw_logistics_items", "pw_logistics_items_take_weapons", "{=pw_logistics_items_take_weapons}Take Weapons",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Trade; return GetCompanyInventoryAmount("weapons") > 0; },
                args => { PromptCompanyItemWithdraw("weapons", 1, 2, 5, 10); }, false, 7);

            starter.AddGameMenuOption("pw_logistics_items", "pw_logistics_items_store_horses", "{=pw_logistics_items_store_horses}Store Horses",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Trade; return GetPlayerInventoryAmount("horses") > 0; },
                args => { PromptCompanyItemDeposit("horses", 1, 2, 5, 10); }, false, 8);

            starter.AddGameMenuOption("pw_logistics_items", "pw_logistics_items_take_horses", "{=pw_logistics_items_take_horses}Take Horses",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Trade; return GetCompanyInventoryAmount("horses") > 0; },
                args => { PromptCompanyItemWithdraw("horses", 1, 2, 5, 10); }, false, 9);

            starter.AddGameMenuOption("pw_logistics_items", "pw_logistics_items_back", "{=pw_logistics_items_back}Back To Logistics",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Leave; return true; },
                args => { GameMenu.SwitchToMenu("pw_logistics"); }, false, 99);
        }

        private void RegisterWarMenus(CampaignGameStarter starter)
        {
            starter.AddGameMenu(
                "pw_war",
                "{=pw_war_menu_title}Persistent World War Room",
                args =>
                {
                    TryInitialConnect(true);
                    RefreshBattlesSnapshot();
                    RefreshContractsSnapshot();
                    RefreshEventsSnapshot();
                }
            );

            starter.AddGameMenuOption("pw_war", "pw_war_overview", "{=pw_war_overview}Overview",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Manage; return true; },
                args => { ShowPopup("War Room", BuildWarRoomSummaryText()); }, false, 1);

            starter.AddGameMenuOption("pw_war", "pw_war_threats", "{=pw_war_threats}Threats",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Manage; return true; },
                args => { ShowPopup("Threats", BuildThreatsSummaryText()); }, false, 2);

            starter.AddGameMenuOption("pw_war", "pw_war_battles", "{=pw_war_battles}Battles",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Manage; return true; },
                args => { RefreshBattlesSnapshot(); ShowPopup("Battles", BuildBattlesSummaryText()); }, false, 3);

            starter.AddGameMenuOption("pw_war", "pw_war_contracts", "{=pw_war_contracts}Emergency Contracts",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Manage; return true; },
                args => { RefreshContractsSnapshot(); ShowPopup("Contracts", BuildContractsSummaryText()); }, false, 4);

            starter.AddGameMenuOption("pw_war", "pw_war_events", "{=pw_war_events}Events",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Manage; return true; },
                args => { RefreshEventsSnapshot(); ShowPopup("Events", BuildEventsSummaryText()); }, false, 5);

            starter.AddGameMenuOption("pw_war", "pw_war_projects", "{=pw_war_projects}Projects",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Manage; return true; },
                args => { GameMenu.SwitchToMenu("pw_projects"); }, false, 6);

            starter.AddGameMenuOption("pw_war", "pw_war_open_battle", "{=pw_war_open_battle}Open Battle Here",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.HostileAction; return CanOpenBattleHere(); },
                args => { OpenLocalBattle(); }, false, 7);

            starter.AddGameMenuOption("pw_war", "pw_war_join_attackers", "{=pw_war_join_attackers}Join Attackers",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.HostileAction; return CanJoinLocalBattle("attackers"); },
                args => { JoinLocalBattle("attackers"); }, false, 8);

            starter.AddGameMenuOption("pw_war", "pw_war_join_defenders", "{=pw_war_join_defenders}Join Defenders",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.HostileAction; return CanJoinLocalBattle("defenders"); },
                args => { JoinLocalBattle("defenders"); }, false, 9);

            starter.AddGameMenuOption("pw_war", "pw_war_ready", "{=pw_war_ready}Ready For Local Battle",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.HostileAction; return CanReadyLocalBattle(); },
                args => { ReadyLocalBattle(); }, false, 10);

            starter.AddGameMenuOption("pw_war", "pw_war_resolve", "{=pw_war_resolve}Resolve Local Battle",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.HostileAction; return CanResolveLocalBattle(); },
                args => { ResolveLocalBattle(); }, false, 11);

            starter.AddGameMenuOption("pw_war", "pw_war_assault", "{=pw_war_assault}Assault Settlement",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.HostileAction; return CanActInCurrentSettlement() && GetLocalOpenBattle() == null; },
                args => { AssaultCurrentSettlement(); }, false, 12);

            starter.AddGameMenuOption("pw_war", "pw_war_complete_contract", "{=pw_war_complete_contract}Complete Local Contract",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Manage; return CanCompleteCurrentSettlementContract(); },
                args => { CompleteCurrentSettlementContract(); }, false, 13);

            starter.AddGameMenuOption("pw_war", "pw_war_back", "{=pw_war_back}Back To Hub",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Leave; return true; },
                args => { GameMenu.SwitchToMenu("pw_hub"); }, false, 99);
        }

        private void RegisterProjectMenus(CampaignGameStarter starter)
        {
            starter.AddGameMenu(
                "pw_projects",
                "{=pw_projects_menu_title}Persistent World Projects",
                args =>
                {
                    TryInitialConnect(true);
                    RefreshProjectsSnapshot();
                }
            );

            starter.AddGameMenuOption("pw_projects", "pw_projects_overview", "{=pw_projects_overview}Overview",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Manage; return true; },
                args => { ShowPopup("Projects", BuildProjectsSummaryText()); }, false, 1);

            starter.AddGameMenuOption("pw_projects", "pw_projects_start_fort", "{=pw_projects_start_fort}Start Fortification Program",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Manage; return CanCurrentPlayerStartProjects(); },
                args => { StartProject("fortification_program"); }, false, 2);

            starter.AddGameMenuOption("pw_projects", "pw_projects_start_supply", "{=pw_projects_start_supply}Start Supply Network",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Manage; return CanCurrentPlayerStartProjects(); },
                args => { StartProject("supply_network"); }, false, 3);

            starter.AddGameMenuOption("pw_projects", "pw_projects_start_armory", "{=pw_projects_start_armory}Start Armory Drive",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Manage; return CanCurrentPlayerStartProjects(); },
                args => { StartProject("armory_drive"); }, false, 4);

            starter.AddGameMenuOption("pw_projects", "pw_projects_start_recovery", "{=pw_projects_start_recovery}Start Recovery Corps",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Manage; return CanCurrentPlayerStartProjects(); },
                args => { StartProject("recovery_corps"); }, false, 5);

            starter.AddGameMenuOption("pw_projects", "pw_projects_contribute_gold", "{=pw_projects_contribute_gold}Contribute Gold",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Trade; return HasActiveProjectsNeeding("gold"); },
                args => { PromptProjectContribution("gold", 100, 250, 500, 1000); }, false, 6);

            starter.AddGameMenuOption("pw_projects", "pw_projects_contribute_food", "{=pw_projects_contribute_food}Contribute Food",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Trade; return HasActiveProjectsNeeding("food"); },
                args => { PromptProjectContribution("food", 5, 10, 20, 50); }, false, 7);

            starter.AddGameMenuOption("pw_projects", "pw_projects_contribute_war", "{=pw_projects_contribute_war}Contribute War Supplies",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Trade; return HasActiveProjectsNeeding("warSupplies"); },
                args => { PromptProjectContribution("warSupplies", 1, 5, 10, 20); }, false, 8);

            starter.AddGameMenuOption("pw_projects", "pw_projects_contribute_medicine", "{=pw_projects_contribute_medicine}Contribute Medicine",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Trade; return HasActiveProjectsNeeding("medicine"); },
                args => { PromptProjectContribution("medicine", 1, 2, 5, 10); }, false, 9);

            starter.AddGameMenuOption("pw_projects", "pw_projects_contribute_tools", "{=pw_projects_contribute_tools}Contribute Tools",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Trade; return HasActiveProjectsNeeding("tools"); },
                args => { PromptProjectContribution("tools", 1, 2, 5, 10); }, false, 10);

            starter.AddGameMenuOption("pw_projects", "pw_projects_contribute_weapons", "{=pw_projects_contribute_weapons}Contribute Weapons",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Trade; return HasActiveProjectsNeeding("weapons"); },
                args => { PromptProjectContribution("weapons", 1, 2, 5, 10); }, false, 11);

            starter.AddGameMenuOption("pw_projects", "pw_projects_contribute_horses", "{=pw_projects_contribute_horses}Contribute Horses",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Trade; return HasActiveProjectsNeeding("horses"); },
                args => { PromptProjectContribution("horses", 1, 2, 5, 10); }, false, 12);

            starter.AddGameMenuOption("pw_projects", "pw_projects_back", "{=pw_projects_back}Back To Hub",
                args => { args.optionLeaveType = GameMenuOption.LeaveType.Leave; return true; },
                args => { GameMenu.SwitchToMenu("pw_hub"); }, false, 99);
        }

        private void RegisterTownOptions(CampaignGameStarter starter)
        {
            starter.AddGameMenuOption(
                "town",
                "pw_hub_intro",
                "{=pw_hub_intro}Persistent World: Open Hub",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return true;
                },
                args =>
                {
                    GameMenu.SwitchToMenu("pw_hub");
                },
                false,
                4
            );

            starter.AddGameMenuOption(
                "town",
                "pw_refresh_from_town",
                "{=pw_refresh_from_town}Persistent World: Refresh State",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return true;
                },
                args =>
                {
                    TryInitialConnect(true);
                },
                false,
                5
            );

            starter.AddGameMenuOption(
                "town",
                "pw_tick_from_town",
                "{=pw_tick_from_town}Persistent World: Advance Tick",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.HostileAction;
                    return true;
                },
                args =>
                {
                    AdvanceTick();
                },
                false,
                6
            );

            starter.AddGameMenuOption(
                "town",
                "pw_travel_poros_from_town",
                "{=pw_travel_poros_from_town}Persistent World: Travel To Poros",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Mission;
                    return CanIssuePartyAction();
                },
                args =>
                {
                    MoveToSettlement("s-town-poros");
                },
                false,
                7
            );

            starter.AddGameMenuOption(
                "town",
                "pw_travel_zeonica_from_town",
                "{=pw_travel_zeonica_from_town}Persistent World: Travel To Zeonica",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Mission;
                    return CanIssuePartyAction();
                },
                args =>
                {
                    MoveToSettlement("s-town-zeonica");
                },
                false,
                8
            );

            starter.AddGameMenuOption(
                "town",
                "pw_status_from_town",
                "{=pw_status_from_town}Persistent World: Show Status",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return true;
                },
                args =>
                {
                    ShowPopup("Persistent World Status", BuildSummaryText());
                },
                false,
                9
            );

            starter.AddGameMenuOption(
                "town",
                "pw_roster_from_town",
                "{=pw_roster_from_town}Persistent World: Show Players",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return true;
                },
                args =>
                {
                    RefreshPlayersSnapshot();
                    ShowPopup("Players", BuildPlayersSummaryText());
                },
                false,
                10
            );

            starter.AddGameMenuOption(
                "town",
                "pw_recruit_from_town",
                "{=pw_recruit_from_town}Persistent World: Recruit 5 Troops",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Recruit;
                    return CanActInCurrentSettlement();
                },
                args =>
                {
                    RecruitTroops(5);
                },
                false,
                11
            );

            starter.AddGameMenuOption(
                "town",
                "pw_claim_from_town",
                "{=pw_claim_from_town}Persistent World: Claim Settlement",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return CanActInCurrentSettlement();
                },
                args =>
                {
                    ClaimSettlement();
                },
                false,
                12
            );

            starter.AddGameMenuOption(
                "town",
                "pw_grant_company_from_town",
                "{=pw_grant_company_from_town}Persistent World: Grant Settlement To Company",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return CanGrantCurrentSettlementToCompany();
                },
                args =>
                {
                    GrantSettlementToCompany();
                },
                false,
                13
            );

            starter.AddGameMenuOption(
                "town",
                "pw_invest_from_town",
                "{=pw_invest_from_town}Persistent World: Invest 250 Gold",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Trade;
                    return CanActInCurrentSettlement();
                },
                args =>
                {
                    InvestInSettlement(250);
                },
                false,
                13
            );

            starter.AddGameMenuOption(
                "town",
                "pw_garrison_deposit_from_town",
                "{=pw_garrison_deposit_from_town}Persistent World: Move 10 Troops To Garrison",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return CanManageCurrentSettlement();
                },
                args =>
                {
                    DepositTroopsToGarrison(10);
                },
                false,
                14
            );

            starter.AddGameMenuOption(
                "town",
                "pw_garrison_withdraw_from_town",
                "{=pw_garrison_withdraw_from_town}Persistent World: Take 10 Troops From Garrison",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return CanManageCurrentSettlement();
                },
                args =>
                {
                    WithdrawTroopsFromGarrison(10);
                },
                false,
                15
            );

            starter.AddGameMenuOption(
                "town",
                "pw_upgrade_walls_from_town",
                "{=pw_upgrade_walls_from_town}Persistent World: Upgrade Walls",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return CanManageCurrentSettlement();
                },
                args =>
                {
                    UpgradeSettlement("wallLevel");
                },
                false,
                16
            );

            starter.AddGameMenuOption(
                "town",
                "pw_upgrade_granary_from_town",
                "{=pw_upgrade_granary_from_town}Persistent World: Upgrade Granary",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return CanManageCurrentSettlement();
                },
                args =>
                {
                    UpgradeSettlement("granaryLevel");
                },
                false,
                17
            );

            starter.AddGameMenuOption(
                "town",
                "pw_upgrade_barracks_from_town",
                "{=pw_upgrade_barracks_from_town}Persistent World: Upgrade Barracks",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return CanManageCurrentSettlement();
                },
                args =>
                {
                    UpgradeSettlement("barracksLevel");
                },
                false,
                18
            );

            starter.AddGameMenuOption(
                "town",
                "pw_upgrade_market_from_town",
                "{=pw_upgrade_market_from_town}Persistent World: Upgrade Market",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return CanManageCurrentSettlement();
                },
                args =>
                {
                    UpgradeSettlement("marketLevel");
                },
                false,
                19
            );

            starter.AddGameMenuOption(
                "town",
                "pw_patrol_from_town",
                "{=pw_patrol_from_town}Persistent World: Patrol Lands",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.HostileAction;
                    return CanActInCurrentSettlement();
                },
                args =>
                {
                    PatrolCurrentSettlement();
                },
                false,
                20
            );

            starter.AddGameMenuOption(
                "town",
                "pw_resupply_from_town",
                "{=pw_resupply_from_town}Persistent World: Buy 20 Food For Party",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Trade;
                    return CanActInCurrentSettlement();
                },
                args =>
                {
                    ResupplyParty(20);
                },
                false,
                21
            );

            starter.AddGameMenuOption(
                "town",
                "pw_repair_from_town",
                "{=pw_repair_from_town}Persistent World: Repair Settlement (250 Gold)",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return CanManageCurrentSettlement();
                },
                args =>
                {
                    RepairCurrentSettlement(250);
                },
                false,
                22
            );

            starter.AddGameMenuOption(
                "town",
                "pw_company_deposit_from_town",
                "{=pw_company_deposit_from_town}Persistent World: Deposit 250 To Company",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Trade;
                    return _lastSnapshot != null && _lastSnapshot.Player != null && !string.IsNullOrEmpty(_lastSnapshot.Player.CompanyId);
                },
                args =>
                {
                    DepositToCompany(250);
                },
                false,
                23
            );

            starter.AddGameMenuOption(
                "town",
                "pw_company_withdraw_from_town",
                "{=pw_company_withdraw_from_town}Persistent World: Withdraw 250 From Company",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Trade;
                    return _lastSnapshot != null && _lastSnapshot.Player != null && !string.IsNullOrEmpty(_lastSnapshot.Player.CompanyId);
                },
                args =>
                {
                    WithdrawFromCompany(250);
                },
                false,
                24
            );

            starter.AddGameMenuOption(
                "town",
                "pw_company_food_deposit_from_town",
                "{=pw_company_food_deposit_from_town}Persistent World: Store 20 Food In Company Depot",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Trade;
                    return _lastSnapshot != null && _lastSnapshot.Player != null && !string.IsNullOrEmpty(_lastSnapshot.Player.CompanyId);
                },
                args =>
                {
                    DepositFoodToCompany(20);
                },
                false,
                25
            );

            starter.AddGameMenuOption(
                "town",
                "pw_company_food_withdraw_from_town",
                "{=pw_company_food_withdraw_from_town}Persistent World: Take 20 Food From Company Depot",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Trade;
                    return _lastSnapshot != null && _lastSnapshot.Player != null && !string.IsNullOrEmpty(_lastSnapshot.Player.CompanyId);
                },
                args =>
                {
                    WithdrawFoodFromCompany(20);
                },
                false,
                26
            );

            starter.AddGameMenuOption(
                "town",
                "pw_inventory_from_town",
                "{=pw_inventory_from_town}Persistent World: Show Logistics",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return true;
                },
                args =>
                {
                    GameMenu.SwitchToMenu("pw_logistics");
                },
                false,
                27
            );

            starter.AddGameMenuOption(
                "town",
                "pw_player_gold_transfer_from_town",
                "{=pw_player_gold_transfer_from_town}Persistent World: Send Gold To Ally Here",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Trade;
                    return ResolveLocalAllyTransferTarget() != null;
                },
                args =>
                {
                    TransferGoldToLocalAlly();
                },
                false,
                28
            );

            starter.AddGameMenuOption(
                "town",
                "pw_player_troop_transfer_from_town",
                "{=pw_player_troop_transfer_from_town}Persistent World: Send Troops To Ally Here",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return ResolveLocalAllyTroopTransferTarget() != null;
                },
                args =>
                {
                    TransferTroopsToLocalAlly();
                },
                false,
                29
            );

            starter.AddGameMenuOption(
                "town",
                "pw_buy_war_supplies_from_town",
                "{=pw_buy_war_supplies_from_town}Persistent World: Buy 5 War Supplies",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Trade;
                    return CanActInCurrentSettlement();
                },
                args =>
                {
                    BuyWarSupplies(5);
                },
                false,
                30
            );

            starter.AddGameMenuOption(
                "town",
                "pw_buy_medicine_from_town",
                "{=pw_buy_medicine_from_town}Persistent World: Buy 2 Medicine",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Trade;
                    return CanActInCurrentSettlement();
                },
                args =>
                {
                    BuyItem("medicine", 2);
                },
                false,
                31
            );

            starter.AddGameMenuOption(
                "town",
                "pw_buy_tools_from_town",
                "{=pw_buy_tools_from_town}Persistent World: Buy 2 Tools",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Trade;
                    return CanActInCurrentSettlement();
                },
                args =>
                {
                    BuyItem("tools", 2);
                },
                false,
                32
            );

            starter.AddGameMenuOption(
                "town",
                "pw_buy_weapons_from_town",
                "{=pw_buy_weapons_from_town}Persistent World: Buy 2 Weapons",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Trade;
                    return CanActInCurrentSettlement();
                },
                args =>
                {
                    BuyItem("weapons", 2);
                },
                false,
                33
            );

            starter.AddGameMenuOption(
                "town",
                "pw_buy_horses_from_town",
                "{=pw_buy_horses_from_town}Persistent World: Buy 1 Horse",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Trade;
                    return CanActInCurrentSettlement();
                },
                args =>
                {
                    BuyItem("horses", 1);
                },
                false,
                34
            );

            starter.AddGameMenuOption(
                "town",
                "pw_company_war_supplies_deposit_from_town",
                "{=pw_company_war_supplies_deposit_from_town}Persistent World: Store 5 War Supplies In Company Armory",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Trade;
                    return _lastSnapshot != null && _lastSnapshot.Player != null && !string.IsNullOrEmpty(_lastSnapshot.Player.CompanyId);
                },
                args =>
                {
                    DepositWarSuppliesToCompany(5);
                },
                false,
                35
            );

            starter.AddGameMenuOption(
                "town",
                "pw_company_war_supplies_withdraw_from_town",
                "{=pw_company_war_supplies_withdraw_from_town}Persistent World: Take 5 War Supplies From Company Armory",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Trade;
                    return _lastSnapshot != null && _lastSnapshot.Player != null && !string.IsNullOrEmpty(_lastSnapshot.Player.CompanyId);
                },
                args =>
                {
                    WithdrawWarSuppliesFromCompany(5);
                },
                false,
                36
            );

            starter.AddGameMenuOption(
                "town",
                "pw_company_medicine_deposit_from_town",
                "{=pw_company_medicine_deposit_from_town}Persistent World: Store 2 Medicine In Company Depot",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Trade;
                    return _lastSnapshot != null && _lastSnapshot.Player != null && !string.IsNullOrEmpty(_lastSnapshot.Player.CompanyId);
                },
                args =>
                {
                    DepositItemToCompany("medicine", 2);
                },
                false,
                37
            );

            starter.AddGameMenuOption(
                "town",
                "pw_company_medicine_withdraw_from_town",
                "{=pw_company_medicine_withdraw_from_town}Persistent World: Take 2 Medicine From Company Depot",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Trade;
                    return _lastSnapshot != null && _lastSnapshot.Player != null && !string.IsNullOrEmpty(_lastSnapshot.Player.CompanyId);
                },
                args =>
                {
                    WithdrawItemFromCompany("medicine", 2);
                },
                false,
                38
            );

            starter.AddGameMenuOption(
                "town",
                "pw_company_tools_deposit_from_town",
                "{=pw_company_tools_deposit_from_town}Persistent World: Store 2 Tools In Company Depot",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Trade;
                    return _lastSnapshot != null && _lastSnapshot.Player != null && !string.IsNullOrEmpty(_lastSnapshot.Player.CompanyId);
                },
                args =>
                {
                    DepositItemToCompany("tools", 2);
                },
                false,
                39
            );

            starter.AddGameMenuOption(
                "town",
                "pw_company_tools_withdraw_from_town",
                "{=pw_company_tools_withdraw_from_town}Persistent World: Take 2 Tools From Company Depot",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Trade;
                    return _lastSnapshot != null && _lastSnapshot.Player != null && !string.IsNullOrEmpty(_lastSnapshot.Player.CompanyId);
                },
                args =>
                {
                    WithdrawItemFromCompany("tools", 2);
                },
                false,
                40
            );

            starter.AddGameMenuOption(
                "town",
                "pw_player_item_transfer_from_town",
                "{=pw_player_item_transfer_from_town}Persistent World: Send Medicine To Ally Here",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Trade;
                    return ResolveLocalAllyInventoryTransferTarget("medicine") != null;
                },
                args =>
                {
                    TransferItemToLocalAlly("medicine");
                },
                false,
                41
            );

            starter.AddGameMenuOption(
                "town",
                "pw_player_tools_transfer_from_town",
                "{=pw_player_tools_transfer_from_town}Persistent World: Send Tools To Ally Here",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Trade;
                    return ResolveLocalAllyInventoryTransferTarget("tools") != null;
                },
                args =>
                {
                    TransferItemToLocalAlly("tools");
                },
                false,
                42
            );

            starter.AddGameMenuOption(
                "town",
                "pw_player_weapons_transfer_from_town",
                "{=pw_player_weapons_transfer_from_town}Persistent World: Send Weapons To Ally Here",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Trade;
                    return ResolveLocalAllyInventoryTransferTarget("weapons") != null;
                },
                args =>
                {
                    TransferItemToLocalAlly("weapons");
                },
                false,
                43
            );

            starter.AddGameMenuOption(
                "town",
                "pw_player_horses_transfer_from_town",
                "{=pw_player_horses_transfer_from_town}Persistent World: Send Horses To Ally Here",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Trade;
                    return ResolveLocalAllyInventoryTransferTarget("horses") != null;
                },
                args =>
                {
                    TransferItemToLocalAlly("horses");
                },
                false,
                44
            );

            starter.AddGameMenuOption(
                "town",
                "pw_settlement_list_from_town",
                "{=pw_settlement_list_from_town}Persistent World: Show Settlements",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return true;
                },
                args =>
                {
                    ShowPopup("Settlements", BuildSettlementsSummaryText());
                },
                false,
                45
            );

            starter.AddGameMenuOption(
                "town",
                "pw_events_from_town",
                "{=pw_events_from_town}Persistent World: Show Events",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return true;
                },
                args =>
                {
                    RefreshEventsSnapshot();
                    ShowPopup("Events", BuildEventsSummaryText());
                },
                false,
                46
            );

            starter.AddGameMenuOption(
                "town",
                "pw_war_room_from_town",
                "{=pw_war_room_from_town}Persistent World: War Room",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return true;
                },
                args =>
                {
                    GameMenu.SwitchToMenu("pw_war");
                },
                false,
                47
            );

            starter.AddGameMenuOption(
                "town",
                "pw_assault_from_town",
                "{=pw_assault_from_town}Persistent World: Assault Settlement",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.HostileAction;
                    return CanActInCurrentSettlement() && GetLocalOpenBattle() == null;
                },
                args =>
                {
                    AssaultCurrentSettlement();
                },
                false,
                34
            );

            starter.AddGameMenuOption(
                "town",
                "pw_contracts_from_town",
                "{=pw_contracts_from_town}Persistent World: Show Contracts",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return true;
                },
                args =>
                {
                    RefreshContractsSnapshot();
                    ShowPopup("Contracts", BuildContractsSummaryText());
                },
                false,
                48
            );

            starter.AddGameMenuOption(
                "town",
                "pw_battles_from_town",
                "{=pw_battles_from_town}Persistent World: Show Battles",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return true;
                },
                args =>
                {
                    RefreshBattlesSnapshot();
                    ShowPopup("Battles", BuildBattlesSummaryText());
                },
                false,
                49
            );

            starter.AddGameMenuOption(
                "town",
                "pw_battle_challenge_from_town",
                "{=pw_battle_challenge_from_town}Persistent World: Open Battle Here",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.HostileAction;
                    return CanOpenBattleHere();
                },
                args =>
                {
                    OpenLocalBattle();
                },
                false,
                50
            );

            starter.AddGameMenuOption(
                "town",
                "pw_battle_join_attackers_from_town",
                "{=pw_battle_join_attackers_from_town}Persistent World: Join Attackers",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.HostileAction;
                    return CanJoinLocalBattle("attackers");
                },
                args =>
                {
                    JoinLocalBattle("attackers");
                },
                false,
                51
            );

            starter.AddGameMenuOption(
                "town",
                "pw_battle_join_defenders_from_town",
                "{=pw_battle_join_defenders_from_town}Persistent World: Join Defenders",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.HostileAction;
                    return CanJoinLocalBattle("defenders");
                },
                args =>
                {
                    JoinLocalBattle("defenders");
                },
                false,
                52
            );

            starter.AddGameMenuOption(
                "town",
                "pw_battle_ready_from_town",
                "{=pw_battle_ready_from_town}Persistent World: Ready For Local Battle",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.HostileAction;
                    return CanReadyLocalBattle();
                },
                args =>
                {
                    ReadyLocalBattle();
                },
                false,
                53
            );

            starter.AddGameMenuOption(
                "town",
                "pw_battle_resolve_from_town",
                "{=pw_battle_resolve_from_town}Persistent World: Resolve Local Battle",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.HostileAction;
                    return CanResolveLocalBattle();
                },
                args =>
                {
                    ResolveLocalBattle();
                },
                false,
                54
            );

            starter.AddGameMenuOption(
                "town",
                "pw_contract_complete_from_town",
                "{=pw_contract_complete_from_town}Persistent World: Complete Local Contract",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return CanCompleteCurrentSettlementContract();
                },
                args =>
                {
                    CompleteCurrentSettlementContract();
                },
                false,
                55
            );
        }

        private void RegisterDynamicSettlementOptions(CampaignGameStarter starter)
        {
            if (_didRegisterDynamicSettlementOptions || _lastSnapshot == null || _lastSnapshot.World == null || _lastSnapshot.World.Settlements == null)
            {
                return;
            }

            var orderIndex = 30;
            foreach (var settlement in _lastSnapshot.World.Settlements)
            {
                var capturedSettlement = settlement;
                var optionId = "pw_travel_dynamic_" + SanitizeId(capturedSettlement.SettlementId);
                starter.AddGameMenuOption(
                    "town",
                    optionId,
                    "{=pw_dynamic_travel}Persistent World: Travel To " + capturedSettlement.Name,
                    args =>
                    {
                        args.optionLeaveType = GameMenuOption.LeaveType.Mission;
                        return CanIssuePartyAction();
                    },
                    args =>
                    {
                        MoveToSettlement(capturedSettlement.SettlementId);
                    },
                    false,
                    orderIndex
                );
                orderIndex += 1;
            }

            _didRegisterDynamicSettlementOptions = true;
        }

        private string BuildSummaryText()
        {
            if (_lastSnapshot == null || _lastSnapshot.World == null)
            {
                return "Persistent World not connected yet.";
            }

            var player = _lastSnapshot.Player;
            var world = _lastSnapshot.World;
            var settlementCount = world.Settlements != null ? world.Settlements.Count : 0;
            var partyCount = world.Parties != null ? world.Parties.Count : 0;
            var ownedCount = player != null && player.OwnedSettlementIds != null ? player.OwnedSettlementIds.Count : 0;
            var playerParty = player != null && world.Parties != null
                ? world.Parties.FirstOrDefault(p => p.PartyId == player.PartyId)
                : null;
            var currentSettlement = GetCurrentSnapshotSettlement();
            var company = GetCurrentCompany();

            return
                "Connected to Persistent World." + Environment.NewLine +
                $"Campaign Status: {world.CampaignStatus ?? "active"}" + Environment.NewLine +
                (!string.IsNullOrEmpty(world.CampaignMessage) ? $"Campaign: {world.CampaignMessage}" + Environment.NewLine : string.Empty) +
                $"Lord: {(player != null ? $"{(string.IsNullOrEmpty(player.Title) ? "Lord" : player.Title)} {(string.IsNullOrEmpty(player.LordName) ? player.DisplayName : player.LordName)}" : "unknown")}" + Environment.NewLine +
                $"Clan: {(player != null ? player.ClanName ?? $"House {player.DisplayName}" : "unknown")}" + Environment.NewLine +
                $"Culture: {(player != null ? player.Culture ?? "empire" : "unknown")}" + Environment.NewLine +
                $"Role: {(player != null ? player.PlayerRole ?? _playerRole ?? "marshal" : _playerRole ?? "marshal")}" + Environment.NewLine +
                $"Company: {(company != null ? company.Name : (_companyName ?? "none"))}" + Environment.NewLine +
                $"Company Treasury: {(company != null ? company.Treasury : 0)}" + Environment.NewLine +
                $"Company Food Storage: {(company != null ? company.SharedFood : 0)}" + Environment.NewLine +
                $"Company Armory Supplies: {(company != null ? company.WarSupplies : 0)}" + Environment.NewLine +
                $"Active Rival Factions: {(world.RivalFactions != null ? world.RivalFactions.Count : 0)}" + Environment.NewLine +
                $"Gold: {(player != null ? player.Gold : 0)}" + Environment.NewLine +
                $"Food: {(player != null ? player.Food : 0)}" + Environment.NewLine +
                $"War Supplies: {(player != null ? player.WarSupplies : 0)}" + Environment.NewLine +
                $"Renown: {(player != null ? player.Renown : 0)}" + Environment.NewLine +
                $"Troops: {(playerParty != null ? playerParty.TroopCount : 0)}" + Environment.NewLine +
                $"Tick: {world.Tick}" + Environment.NewLine +
                $"Time: {world.TimeOfDay}" + Environment.NewLine +
                $"Season: {world.Season}" + Environment.NewLine +
                $"Settlements: {settlementCount}" + Environment.NewLine +
                $"Parties: {partyCount}" + Environment.NewLine +
                $"Personal Fiefs: {ownedCount}" + Environment.NewLine +
                "Shared Start City: Zeonica" + Environment.NewLine +
                $"Current Settlement: {(currentSettlement != null ? currentSettlement.Name : (player != null ? player.CurrentSettlementId ?? "none" : "none"))}" + Environment.NewLine +
                $"Home Fief: {(player != null ? player.HomeSettlementId ?? "none" : "none")}";
        }

        private string BuildHubText()
        {
            return
                "Persistent World Hub" + Environment.NewLine +
                BuildSummaryText() + Environment.NewLine + Environment.NewLine +
                BuildRecentEventHeadline() + Environment.NewLine + Environment.NewLine +
                "Use the town menu for travel, recruiting, garrison management, claims, assaults, investing, and company treasury actions.";
        }

        private string BuildSessionBriefingText()
        {
            var playerCount = _lastPlayersSnapshot != null && _lastPlayersSnapshot.Players != null
                ? _lastPlayersSnapshot.Players.Count
                : 0;
            var campaignStatus = _lastSnapshot != null && _lastSnapshot.World != null
                ? _lastSnapshot.World.CampaignStatus ?? "active"
                : "unknown";
            var goalLine = _lastGoalsSnapshot != null && _lastGoalsSnapshot.Goals != null && _lastGoalsSnapshot.Goals.Count > 0
                ? string.Join(Environment.NewLine, _lastGoalsSnapshot.Goals.Select(goal =>
                    $"{(goal.Completed ? "[Done]" : "[Active]")} {goal.Title}: {goal.Current}/{goal.Target}"))
                : "No goals loaded yet.";

            return
                "Session Briefing" + Environment.NewLine +
                $"Campaign Status: {campaignStatus}" + Environment.NewLine +
                $"Connected Lords: {playerCount}" + Environment.NewLine +
                "Shared Start: every lord begins in Zeonica." + Environment.NewLine +
                "Suggested company roles: Marshal, Steward, Quartermaster." + Environment.NewLine +
                "Recommended flow:" + Environment.NewLine +
                "1. Make sure all three lords are connected in Zeonica." + Environment.NewLine +
                "2. Recruit, buy supplies, and use contracts to prepare your parties." + Environment.NewLine +
                "3. Expand outward and secure personal fiefs through claims or assaults." + Environment.NewLine +
                "4. Patrol, repair, and upgrade holdings before threat grows too high." + Environment.NewLine +
                "5. Watch Threats and Battles: rival factions now escalate over time." + Environment.NewLine +
                "6. Transfer strategic settlements into company control when your alliance is ready." + Environment.NewLine + Environment.NewLine +
                goalLine;
        }

        private string BuildThreatsSummaryText()
        {
            if (_lastSnapshot == null || _lastSnapshot.World == null)
            {
                return "No world state available.";
            }

            var world = _lastSnapshot.World;
            var lines = new List<string> { "Persistent World Threats:" };

            if (world.RivalFactions != null && world.RivalFactions.Count > 0)
            {
                foreach (var faction in world.RivalFactions.OrderByDescending(f => f.Strength))
                {
                    var targetName = !string.IsNullOrEmpty(faction.CurrentTargetName)
                        ? faction.CurrentTargetName
                        : (world.Settlements != null
                            ? world.Settlements.FirstOrDefault(s => s.SettlementId == faction.TargetSettlementId)?.Name ?? faction.TargetSettlementId ?? "none"
                            : faction.TargetSettlementId ?? "none");
                    lines.Add(
                        $"{faction.Name}: phase={faction.Phase}, arc={faction.ArcStage}, strength={faction.Strength}, aggression={faction.Aggression}, target={targetName}, grudge={(string.IsNullOrEmpty(faction.GrudgeTargetName) ? "none" : faction.GrudgeTargetName)} ({faction.GrudgeScore})"
                    );
                    if (!string.IsNullOrEmpty(faction.CampaignObjective))
                    {
                        lines.Add($"  objective: {faction.CampaignObjective}");
                    }
                }
            }
            else
            {
                lines.Add("No rival factions are currently tracked.");
            }

            if (world.Settlements != null)
            {
                lines.Add(string.Empty);
                lines.Add("Frontier Pressure:");
                foreach (var settlement in world.Settlements
                             .Where(s => (s.OwnerPlayerId != null || s.OwnerCompanyId != null) && s.ThreatLevel >= 3)
                             .OrderByDescending(s => s.ThreatLevel)
                             .Take(8))
                {
                    lines.Add(
                        $"{settlement.Name}: threat={settlement.ThreatLevel}, security={settlement.Security}, garrison={settlement.Garrison}, militia={settlement.Militia}"
                    );
                }
            }

            return string.Join(Environment.NewLine, lines);
        }

        private string BuildWarRoomSummaryText()
        {
            var lines = new List<string> { "War Room:" };

            lines.Add(BuildThreatsSummaryText());
            lines.Add(string.Empty);

            if (_lastContractsSnapshot != null && _lastContractsSnapshot.Contracts != null)
            {
                var emergency = _lastContractsSnapshot.Contracts
                    .Where(c => c.Status == "open" && c.Kind == "emergency_defense")
                    .OrderBy(c => c.SettlementName)
                    .ToList();
                if (emergency.Count > 0)
                {
                    lines.Add("Emergency Defense Objectives:");
                    foreach (var contract in emergency)
                    {
                        lines.Add(
                            $"{contract.SettlementName}: stage={(contract.ChainStage.HasValue ? contract.ChainStage.Value.ToString() : "-")}, issuer={contract.IssuerName ?? "local defense"}, reward={contract.RewardGold}g/{contract.RewardRenown} renown"
                        );
                        if (!string.IsNullOrEmpty(contract.ObjectiveText))
                        {
                            lines.Add($"  objective: {contract.ObjectiveText}");
                        }
                    }
                    lines.Add(string.Empty);
                }
            }

            if (_lastBattlesSnapshot != null && _lastBattlesSnapshot.Battles != null)
            {
                var openBattles = _lastBattlesSnapshot.Battles.Where(b => b.Status == "open").ToList();
                if (openBattles.Count > 0)
                {
                    lines.Add("Open Battles:");
                    foreach (var battle in openBattles)
                    {
                        var attackerReady = battle.AttackerReadyPlayerIds != null ? battle.AttackerReadyPlayerIds.Count : 0;
                        var defenderReady = battle.DefenderReadyPlayerIds != null ? battle.DefenderReadyPlayerIds.Count : 0;
                        lines.Add(
                            $"{battle.SettlementName}: {battle.BattleType}, attacker={battle.AttackerFactionName ?? "players"}, ready A/D={attackerReady}/{defenderReady}"
                        );
                    }
                }
            }

            return string.Join(Environment.NewLine, lines.Where(line => line != null));
        }

        private string BuildMyLordSummaryText()
        {
            if (_lastSnapshot == null || _lastSnapshot.Player == null || _lastSnapshot.World == null)
            {
                return "No lord data yet.";
            }

            var player = _lastSnapshot.Player;
            var party = _lastSnapshot.World.Parties != null
                ? _lastSnapshot.World.Parties.FirstOrDefault(p => p.PartyId == player.PartyId)
                : null;
            var homeFief = _lastSnapshot.World.Settlements != null
                ? _lastSnapshot.World.Settlements.FirstOrDefault(s => s.SettlementId == player.HomeSettlementId)
                : null;

            return
                $"Lord {(string.IsNullOrEmpty(player.LordName) ? player.DisplayName : player.LordName)}" + Environment.NewLine +
                $"Clan: {player.ClanName ?? "unknown"}" + Environment.NewLine +
                $"Culture: {player.Culture ?? "empire"}" + Environment.NewLine +
                $"Role: {player.PlayerRole ?? "marshal"}" + Environment.NewLine +
                $"Gold: {player.Gold}" + Environment.NewLine +
                $"Renown: {player.Renown}" + Environment.NewLine +
                $"Food: {player.Food}" + Environment.NewLine +
                $"War Supplies: {player.WarSupplies}" + Environment.NewLine +
                $"Party Troops: {(party != null ? party.TroopCount : 0)}" + Environment.NewLine +
                $"Party Supplies: {(party != null ? party.CargoFood : 0)}" + Environment.NewLine +
                $"Home Fief: {(homeFief != null ? homeFief.Name : (player.HomeSettlementId ?? "none"))}" + Environment.NewLine +
                $"Current Settlement: {player.CurrentSettlementId ?? "road"}" + Environment.NewLine +
                $"Role Objective: {player.RoleObjectiveTitle ?? "none"} ({player.RoleObjectiveCurrent}/{player.RoleObjectiveTarget}){(player.RoleObjectiveCompleted ? " [Done]" : string.Empty)}";
        }

        private string BuildInventorySummaryText()
        {
            if (_lastSnapshot == null || _lastSnapshot.Player == null)
            {
                return "No logistics data available yet.";
            }

            var player = _lastSnapshot.Player;
            var company = GetCurrentCompany();
            var lines = new List<string>
            {
                $"Lord Stores: {(string.IsNullOrEmpty(player.LordName) ? player.DisplayName : player.LordName)}",
                $"Gold: {player.Gold}",
                $"Food: {player.Food}",
                $"War Supplies: {player.WarSupplies}",
                "Personal Inventory:"
            };

            lines.AddRange(FormatInventoryLines(player.Inventory));
            lines.Add(string.Empty);
            lines.Add($"Company Treasury: {(company != null ? company.Treasury : 0)}");
            lines.Add($"Company Food Depot: {(company != null ? company.SharedFood : 0)}");
            lines.Add($"Company Armory Supplies: {(company != null ? company.WarSupplies : 0)}");
            lines.Add("Company Item Depot:");
            lines.AddRange(FormatInventoryLines(company != null ? company.ItemStorage : null));
            return string.Join(Environment.NewLine, lines);
        }

        private string BuildMyFiefsSummaryText()
        {
            if (_lastSnapshot == null || _lastSnapshot.Player == null || _lastSnapshot.World == null || _lastSnapshot.World.Settlements == null)
            {
                return "No personal fief data yet.";
            }

            var ownedIds = _lastSnapshot.Player.OwnedSettlementIds ?? new List<string>();
            var personalSettlements = _lastSnapshot.World.Settlements
                .Where(settlement => ownedIds.Contains(settlement.SettlementId))
                .OrderBy(settlement => settlement.Name)
                .ToList();

            if (personalSettlements.Count == 0)
            {
                return "You do not currently hold any personal fiefs.";
            }

            var lines = new List<string> { "My Fiefs:" };
            foreach (var settlement in personalSettlements)
            {
                var isCompany = !string.IsNullOrEmpty(settlement.OwnerCompanyId);
                lines.Add(
                    $"{settlement.Name}: type={settlement.Type}, prosperity={settlement.Prosperity}, security={settlement.Security}, threat={settlement.ThreatLevel}, garrison={settlement.Garrison}, militia={settlement.Militia}, upgrades[w={settlement.WallLevel},g={settlement.GranaryLevel},b={settlement.BarracksLevel},m={settlement.MarketLevel}], status={(isCompany ? "company-held" : "personal")}"
                );
            }

            return string.Join(Environment.NewLine, lines);
        }

        private string BuildCompanyHoldingsSummaryText()
        {
            if (_lastSnapshot == null || _lastSnapshot.World == null || _lastSnapshot.World.Settlements == null)
            {
                return "No company holdings data yet.";
            }

            var company = GetCurrentCompany();
            if (company == null || company.OwnedSettlementIds == null || company.OwnedSettlementIds.Count == 0)
            {
                return "Your company does not currently control any shared holdings.";
            }

            var companySettlements = _lastSnapshot.World.Settlements
                .Where(settlement => company.OwnedSettlementIds.Contains(settlement.SettlementId))
                .OrderBy(settlement => settlement.Name)
                .ToList();

            var lines = new List<string> { $"Company Holdings: {company.Name}" };
            foreach (var settlement in companySettlements)
            {
                lines.Add(
                    $"{settlement.Name}: type={settlement.Type}, prosperity={settlement.Prosperity}, security={settlement.Security}, threat={settlement.ThreatLevel}, garrison={settlement.Garrison}, militia={settlement.Militia}, treasury={settlement.Treasury}, upgrades[w={settlement.WallLevel},g={settlement.GranaryLevel},b={settlement.BarracksLevel},m={settlement.MarketLevel}]"
                );
            }

            return string.Join(Environment.NewLine, lines);
        }

        private string BuildPlayersSummaryText()
        {
            if (_lastPlayersSnapshot == null || _lastPlayersSnapshot.Players == null || _lastPlayersSnapshot.Players.Count == 0)
            {
                return "No players connected yet.";
            }

            var lines = new List<string> { "Persistent World Players:" };
            foreach (var player in _lastPlayersSnapshot.Players)
            {
                var party = _lastPlayersSnapshot.Parties != null
                    ? _lastPlayersSnapshot.Parties.FirstOrDefault(p => p.PartyId == player.PartyId)
                    : null;
                var company = _lastPlayersSnapshot.Companies != null
                    ? _lastPlayersSnapshot.Companies.FirstOrDefault(c => c.CompanyId == player.CompanyId)
                    : null;
                lines.Add(
                    $"{(string.IsNullOrEmpty(player.Title) ? "Lord" : player.Title)} {(string.IsNullOrEmpty(player.LordName) ? player.DisplayName : player.LordName)}: role={player.PlayerRole ?? "marshal"}, clan={player.ClanName ?? "unknown"}, culture={player.Culture ?? "empire"}, company={(company != null ? company.Name : "none")}, fiefs={(player.OwnedSettlementIds != null ? player.OwnedSettlementIds.Count : 0)}, gold={player.Gold}, troops={(party != null ? party.TroopCount : 0)}, settlement={player.CurrentSettlementId ?? "road"}"
                );
            }

            return string.Join(Environment.NewLine, lines);
        }

        private IEnumerable<string> FormatInventoryLines(Dictionary<string, int> inventory)
        {
            inventory = inventory ?? new Dictionary<string, int>();
            foreach (var itemId in InventoryItemOrder)
            {
                var amount = inventory.ContainsKey(itemId) ? inventory[itemId] : 0;
                yield return $"- {ResolveItemDisplayName(itemId)}: {amount}";
            }
        }

        private string BuildEventsSummaryText()
        {
            if (_lastEventsSnapshot == null || _lastEventsSnapshot.Events == null || _lastEventsSnapshot.Events.Count == 0)
            {
                return "No world events yet.";
            }

            var lines = new List<string> { "Persistent World Events:" };
            foreach (var worldEvent in _lastEventsSnapshot.Events.OrderByDescending(e => e.Tick).Take(10))
            {
                lines.Add($"[Tick {worldEvent.Tick}] {worldEvent.Text}");
            }

            return string.Join(Environment.NewLine, lines);
        }

        private string BuildRecentEventHeadline()
        {
            if (_lastEventsSnapshot == null || _lastEventsSnapshot.Events == null || _lastEventsSnapshot.Events.Count == 0)
            {
                return "Recent Events: none yet.";
            }

            var latest = _lastEventsSnapshot.Events.OrderByDescending(e => e.Tick).FirstOrDefault();
            if (latest == null)
            {
                return "Recent Events: none yet.";
            }

            return "Recent Event: " + latest.Text;
        }

        private string BuildContractsSummaryText()
        {
            if (_lastContractsSnapshot == null || _lastContractsSnapshot.Contracts == null || _lastContractsSnapshot.Contracts.Count == 0)
            {
                return "No contracts available.";
            }

            var lines = new List<string> { "Persistent World Contracts:" };
            foreach (var contract in _lastContractsSnapshot.Contracts.Where(c => c.Status == "open").OrderBy(c => c.SettlementName).Take(10))
            {
                lines.Add(
                    $"{contract.SettlementName}: {contract.Kind}, urgency={(contract.Urgency ?? "normal")}, issuer={(contract.IssuerName ?? "local authority")}, chainStage={(contract.ChainStage.HasValue ? contract.ChainStage.Value.ToString() : "-")}, reward={contract.RewardGold}g/{contract.RewardRenown} renown"
                );
                if (!string.IsNullOrEmpty(contract.ObjectiveText))
                {
                    lines.Add($"  objective: {contract.ObjectiveText}");
                }
            }

            return string.Join(Environment.NewLine, lines);
        }

        private string BuildBattlesSummaryText()
        {
            if (_lastBattlesSnapshot == null || _lastBattlesSnapshot.Battles == null || _lastBattlesSnapshot.Battles.Count == 0)
            {
                return "No battles are active in the world.";
            }

            var lines = new List<string> { "Persistent World Battles:" };
            foreach (var battle in _lastBattlesSnapshot.Battles
                         .OrderByDescending(b => b.Status == "open")
                         .ThenBy(b => b.SettlementName)
                         .Take(10))
            {
                var attackerCount = battle.AttackerPlayerIds != null ? battle.AttackerPlayerIds.Count : 0;
                var defenderCount = battle.DefenderPlayerIds != null ? battle.DefenderPlayerIds.Count : 0;
                var attackerReady = battle.AttackerReadyPlayerIds != null ? battle.AttackerReadyPlayerIds.Count : 0;
                var defenderReady = battle.DefenderReadyPlayerIds != null ? battle.DefenderReadyPlayerIds.Count : 0;
                var battleType = string.IsNullOrEmpty(battle.BattleType) ? "battle" : battle.BattleType;
                var attackerLabel = !string.IsNullOrEmpty(battle.AttackerFactionName) ? battle.AttackerFactionName : "attackers";
                lines.Add(
                    $"{battle.SettlementName}: type={battleType}, status={battle.Status}, {attackerLabel}={attackerCount} (ready {attackerReady}), defenders={defenderCount} (ready {defenderReady}), winner={(battle.WinnerSide ?? "pending")}"
                );
            }

            return string.Join(Environment.NewLine, lines);
        }

        private string BuildGoalsSummaryText()
        {
            if (_lastSnapshot == null || _lastSnapshot.World == null)
            {
                return "No campaign state available.";
            }

            if (_lastGoalsSnapshot == null || _lastGoalsSnapshot.Goals == null || _lastGoalsSnapshot.Goals.Count == 0)
            {
                return "No campaign goals are active.";
            }

            var lines = new List<string>
            {
                $"Campaign Status: {_lastSnapshot.World.CampaignStatus ?? "active"}",
                !string.IsNullOrEmpty(_lastSnapshot.World.CampaignMessage) ? _lastSnapshot.World.CampaignMessage : string.Empty,
                "Campaign Goals:"
            };
            foreach (var goal in _lastGoalsSnapshot.Goals)
            {
                lines.Add($"{(goal.Completed ? "[Done]" : "[Active]")} {goal.Title}: {goal.Current}/{goal.Target}");
            }

            return string.Join(Environment.NewLine, lines.Where(line => !string.IsNullOrEmpty(line)));
        }

        private string BuildProjectsSummaryText()
        {
            if (_lastProjectsSnapshot == null || _lastProjectsSnapshot.Projects == null)
            {
                return "No project data available.";
            }

            var company = GetCurrentCompany();
            if (company == null)
            {
                return "You are not currently in a company.";
            }

            var activeProjects = _lastProjectsSnapshot.Projects
                .Where(project => project.CompanyId == company.CompanyId)
                .OrderBy(project => project.Status == "active" ? 0 : 1)
                .ThenBy(project => project.Name)
                .ToList();

            if (activeProjects.Count == 0)
            {
                return $"Projects: {company.Name}" + Environment.NewLine + "No company projects are active yet.";
            }

            var lines = new List<string> { $"Projects: {company.Name}" };
            foreach (var project in activeProjects)
            {
                lines.Add($"{project.Name}: status={project.Status}");
                if (!string.IsNullOrEmpty(project.Description))
                {
                    lines.Add($"  {project.Description}");
                }

                var requirements = project.Requirements ?? new Dictionary<string, int>();
                var progress = project.Progress ?? new Dictionary<string, int>();
                foreach (var requirement in requirements.OrderBy(pair => pair.Key))
                {
                    var current = progress.ContainsKey(requirement.Key) ? progress[requirement.Key] : 0;
                    lines.Add($"  - {ResolveResourceDisplayName(requirement.Key)}: {current}/{requirement.Value}");
                }
            }

            return string.Join(Environment.NewLine, lines);
        }

        private string BuildSettlementsSummaryText()
        {
            if (_lastSnapshot == null || _lastSnapshot.World == null || _lastSnapshot.World.Settlements == null || _lastSnapshot.World.Settlements.Count == 0)
            {
                return "No settlements are available in the persistent world yet.";
            }

            var lines = new List<string> { "Persistent World Settlements:" };
            foreach (var settlement in _lastSnapshot.World.Settlements.OrderBy(s => s.Name))
            {
                var playerOwner = !string.IsNullOrEmpty(settlement.OwnerPlayerId) && _lastSnapshot.World.Players != null
                    ? _lastSnapshot.World.Players.FirstOrDefault(p => p.PlayerId == settlement.OwnerPlayerId)
                    : null;
                var companyOwner = !string.IsNullOrEmpty(settlement.OwnerCompanyId) && _lastSnapshot.World.Companies != null
                    ? _lastSnapshot.World.Companies.FirstOrDefault(c => c.CompanyId == settlement.OwnerCompanyId)
                    : null;
                var owner = companyOwner != null
                    ? companyOwner.Name + " (company)"
                    : (playerOwner != null
                        ? $"{(string.IsNullOrEmpty(playerOwner.Title) ? "Lord" : playerOwner.Title)} {(string.IsNullOrEmpty(playerOwner.LordName) ? playerOwner.DisplayName : playerOwner.LordName)}"
                        : settlement.OwnerFactionId ?? "neutral");
                lines.Add(
                    $"{settlement.Name}: type={settlement.Type}, owner={owner}, prosperity={settlement.Prosperity}, security={settlement.Security}, threat={settlement.ThreatLevel}, garrison={settlement.Garrison}, militia={settlement.Militia}, treasury={settlement.Treasury}, upgrades[w={settlement.WallLevel},g={settlement.GranaryLevel},b={settlement.BarracksLevel},m={settlement.MarketLevel}]"
                );
            }

            return string.Join(Environment.NewLine, lines);
        }

        private bool CanIssuePartyAction()
        {
            return _lastSnapshot != null && _lastSnapshot.Player != null && !string.IsNullOrEmpty(_lastSnapshot.Player.PartyId);
        }

        private bool CanActInCurrentSettlement()
        {
            return CanIssuePartyAction() && GetCurrentSnapshotSettlement() != null;
        }

        private bool CanManageCurrentSettlement()
        {
            if (!CanActInCurrentSettlement())
            {
                return false;
            }

            var settlement = GetCurrentSnapshotSettlement();
            var player = _lastSnapshot != null ? _lastSnapshot.Player : null;
            if (settlement == null || player == null)
            {
                return false;
            }

            if (settlement.OwnerPlayerId == player.PlayerId)
            {
                return true;
            }

            return !string.IsNullOrEmpty(player.CompanyId) && settlement.OwnerCompanyId == player.CompanyId;
        }

        private bool CanGrantCurrentSettlementToCompany()
        {
            var settlement = GetCurrentSnapshotSettlement();
            return _lastSnapshot != null
                && _lastSnapshot.Player != null
                && settlement != null
                && !string.IsNullOrEmpty(_lastSnapshot.Player.CompanyId)
                && settlement.OwnerPlayerId == _lastSnapshot.Player.PlayerId
                && string.IsNullOrEmpty(settlement.OwnerCompanyId);
        }

        private SettlementDto GetCurrentSnapshotSettlement()
        {
            if (_lastSnapshot == null || _lastSnapshot.Player == null || _lastSnapshot.World == null || _lastSnapshot.World.Settlements == null)
            {
                return null;
            }

            return _lastSnapshot.World.Settlements.FirstOrDefault(
                settlement => settlement.SettlementId == _lastSnapshot.Player.CurrentSettlementId
            );
        }

        private CompanyDto GetCurrentCompany()
        {
            if (_lastSnapshot == null || _lastSnapshot.Player == null || _lastSnapshot.World == null || _lastSnapshot.World.Companies == null)
            {
                return null;
            }

            return _lastSnapshot.World.Companies.FirstOrDefault(
                company => company.CompanyId == _lastSnapshot.Player.CompanyId
            );
        }

        private bool CanCompleteCurrentSettlementContract()
        {
            var settlement = GetCurrentSnapshotSettlement();
            if (settlement == null || _lastContractsSnapshot == null || _lastContractsSnapshot.Contracts == null)
            {
                return false;
            }

            return _lastContractsSnapshot.Contracts.Any(
                contract => contract.Status == "open" && contract.SettlementId == settlement.SettlementId
            );
        }

        private void TryInitialConnect(bool forceRefresh = false)
        {
            if (_didInitialConnect && !forceRefresh)
            {
                return;
            }

            try
            {
                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                {
                    _lastSnapshot = client.Connect(_playerKey, _playerDisplayName, _lordName, _clanName, _culture, _companyName, _playerRole);
                    RefreshSnapshots(client);
                    _lastBattlesSnapshot = client.GetBattles();
                }

                _didInitialConnect = _lastSnapshot != null && _lastSnapshot.Ok;

                if (_didInitialConnect)
                {
                    ShowPopup("Persistent World Connected", $"Tick={_lastSnapshot.World.Tick}\nSettlements={_lastSnapshot.World.Settlements.Count}");
                    ShowCampaignStateHint();
                }
                else
                {
                    ShowPopup("Persistent World", "Connect failed.");
                }
            }
            catch (Exception exception)
            {
                ShowPopup("Persistent World Error", $"{exception.GetType().Name}: {exception.Message}");
            }
        }

        private void AdvanceTick()
        {
            try
            {
                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                {
                    _lastSnapshot = client.AdvanceTick(_playerDisplayName);
                    RefreshSnapshots(client);
                    _lastBattlesSnapshot = client.GetBattles();
                }

                ShowPopup("Advance Tick", $"Persistent World tick advanced to {_lastSnapshot.World.Tick}.");
                ShowCampaignStateHint();
            }
            catch (Exception exception)
            {
                ShowPopup("Advance Tick Failed", exception.Message);
            }
        }

        private void ResetCampaign()
        {
            try
            {
                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                {
                    client.ResetCampaign();
                    _lastSnapshot = client.Connect(_playerKey, _playerDisplayName, _lordName, _clanName, _culture, _companyName, _playerRole);
                    RefreshSnapshots(client);
                    _lastBattlesSnapshot = client.GetBattles();
                }

                _didInitialConnect = _lastSnapshot != null && _lastSnapshot.Ok;
                ShowPopup("Campaign Reset", "Persistent World campaign reset. Your lord has re-entered the fresh world. Other players should reconnect now.");
                ShowCampaignStateHint();
            }
            catch (Exception exception)
            {
                ShowPopup("Reset Failed", exception.Message);
            }
        }

        private void MoveToSettlement(string settlementId)
        {
            if (!CanIssuePartyAction())
            {
                ShowPopup("Move Failed", "Persistent World player is not initialized.");
                return;
            }

            try
            {
                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                {
                    _lastSnapshot = client.MovePartyAndEnterSettlement(
                        _lastSnapshot.Player.PartyId,
                        _lastSnapshot.Player.PlayerId,
                        settlementId
                    );
                    RefreshSnapshots(client);
                }

                var settlement = _lastSnapshot.World.Settlements.FirstOrDefault(s => s.SettlementId == settlementId);
                ShowPopup("Travel", $"Moved to {(settlement != null ? settlement.Name : settlementId)}.");
            }
            catch (Exception exception)
            {
                ShowPopup("Travel Failed", exception.Message);
            }
        }

        private void RefreshPlayersSnapshot()
        {
            try
            {
                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                {
                    RefreshSnapshots(client);
                }
            }
            catch (Exception exception)
            {
                ShowPopup("Refresh Failed", exception.Message);
            }
        }

        private void RefreshProjectsSnapshot()
        {
            try
            {
                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                {
                    _lastProjectsSnapshot = client.GetProjects();
                }
            }
            catch (Exception exception)
            {
                ShowPopup("Projects Refresh Failed", exception.Message);
            }
        }

        private void RecruitTroops(int count)
        {
            var settlement = GetCurrentSnapshotSettlement();
            if (settlement == null)
            {
                ShowPopup("Recruit Troops", "Enter a tracked settlement first.");
                return;
            }

            try
            {
                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                {
                    _lastSnapshot = client.RecruitTroops(settlement.SettlementId, _lastSnapshot.Player.PlayerId, count);
                    _lastPlayersSnapshot = client.GetPlayers();
                    _lastEventsSnapshot = client.GetEvents();
                    _lastContractsSnapshot = client.GetContracts();
                }

                var party = _lastSnapshot.World.Parties.FirstOrDefault(p => p.PartyId == _lastSnapshot.Player.PartyId);
                ShowPopup("Recruit Troops", $"Recruited troops. Party size is now {(party != null ? party.TroopCount : 0)}.");
            }
            catch (Exception exception)
            {
                ShowPopup("Recruit Failed", exception.Message);
            }
        }

        private void ClaimSettlement()
        {
            var settlement = GetCurrentSnapshotSettlement();
            if (settlement == null)
            {
                ShowPopup("Claim Settlement", "Enter a tracked settlement first.");
                return;
            }

            try
            {
                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                {
                    _lastSnapshot = client.ClaimSettlement(settlement.SettlementId, _lastSnapshot.Player.PlayerId);
                    _lastPlayersSnapshot = client.GetPlayers();
                    _lastEventsSnapshot = client.GetEvents();
                    _lastContractsSnapshot = client.GetContracts();
                }

                ShowPopup("Claim Settlement", $"Claimed {settlement.Name} for {_lastSnapshot.Player.DisplayName}.");
            }
            catch (Exception exception)
            {
                ShowPopup("Claim Failed", exception.Message);
            }
        }

        private void GrantSettlementToCompany()
        {
            var settlement = GetCurrentSnapshotSettlement();
            if (settlement == null)
            {
                ShowPopup("Grant To Company", "Enter a tracked settlement first.");
                return;
            }

            try
            {
                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                {
                    _lastSnapshot = client.GrantSettlementToCompany(settlement.SettlementId, _lastSnapshot.Player.PlayerId);
                    _lastPlayersSnapshot = client.GetPlayers();
                    _lastEventsSnapshot = client.GetEvents();
                    _lastContractsSnapshot = client.GetContracts();
                    _lastGoalsSnapshot = client.GetGoals();
                }

                var company = GetCurrentCompany();
                ShowPopup("Grant To Company", $"Granted {settlement.Name} to {(company != null ? company.Name : "your company")}.");
                ShowCampaignStateHint();
            }
            catch (Exception exception)
            {
                ShowPopup("Grant Failed", exception.Message);
            }
        }

        private void InvestInSettlement(int amount)
        {
            var settlement = GetCurrentSnapshotSettlement();
            if (settlement == null)
            {
                ShowPopup("Invest", "Enter a tracked settlement first.");
                return;
            }

            try
            {
                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                {
                    _lastSnapshot = client.InvestInSettlement(settlement.SettlementId, _lastSnapshot.Player.PlayerId, amount);
                    _lastPlayersSnapshot = client.GetPlayers();
                    _lastEventsSnapshot = client.GetEvents();
                    _lastContractsSnapshot = client.GetContracts();
                }

                var updatedSettlement = GetCurrentSnapshotSettlement();
                ShowPopup("Invest", $"Invested {amount} gold. Prosperity is now {(updatedSettlement != null ? updatedSettlement.Prosperity : 0)}.");
            }
            catch (Exception exception)
            {
                ShowPopup("Invest Failed", exception.Message);
            }
        }

        private void DepositTroopsToGarrison(int amount)
        {
            var settlement = GetCurrentSnapshotSettlement();
            if (settlement == null)
            {
                ShowPopup("Garrison", "Enter a tracked settlement first.");
                return;
            }

            try
            {
                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                {
                    _lastSnapshot = client.DepositTroopsToGarrison(settlement.SettlementId, _lastSnapshot.Player.PlayerId, amount);
                    _lastPlayersSnapshot = client.GetPlayers();
                    _lastEventsSnapshot = client.GetEvents();
                    _lastContractsSnapshot = client.GetContracts();
                }

                var updatedSettlement = GetCurrentSnapshotSettlement();
                var party = _lastSnapshot.World.Parties.FirstOrDefault(p => p.PartyId == _lastSnapshot.Player.PartyId);
                ShowPopup("Garrison Updated", $"Moved troops to garrison.\nParty={(party != null ? party.TroopCount : 0)}\nGarrison={(updatedSettlement != null ? updatedSettlement.Garrison : 0)}");
            }
            catch (Exception exception)
            {
                ShowPopup("Garrison Deposit Failed", exception.Message);
            }
        }

        private void WithdrawTroopsFromGarrison(int amount)
        {
            var settlement = GetCurrentSnapshotSettlement();
            if (settlement == null)
            {
                ShowPopup("Garrison", "Enter a tracked settlement first.");
                return;
            }

            try
            {
                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                {
                    _lastSnapshot = client.WithdrawTroopsFromGarrison(settlement.SettlementId, _lastSnapshot.Player.PlayerId, amount);
                    _lastPlayersSnapshot = client.GetPlayers();
                    _lastEventsSnapshot = client.GetEvents();
                    _lastContractsSnapshot = client.GetContracts();
                }

                var updatedSettlement = GetCurrentSnapshotSettlement();
                var party = _lastSnapshot.World.Parties.FirstOrDefault(p => p.PartyId == _lastSnapshot.Player.PartyId);
                ShowPopup("Garrison Updated", $"Withdrew troops from garrison.\nParty={(party != null ? party.TroopCount : 0)}\nGarrison={(updatedSettlement != null ? updatedSettlement.Garrison : 0)}");
            }
            catch (Exception exception)
            {
                ShowPopup("Garrison Withdraw Failed", exception.Message);
            }
        }

        private void UpgradeSettlement(string upgradeType)
        {
            var settlement = GetCurrentSnapshotSettlement();
            if (settlement == null)
            {
                ShowPopup("Upgrade", "Enter a tracked settlement first.");
                return;
            }

            try
            {
                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                {
                    _lastSnapshot = client.UpgradeSettlement(settlement.SettlementId, _lastSnapshot.Player.PlayerId, upgradeType);
                    _lastPlayersSnapshot = client.GetPlayers();
                    _lastEventsSnapshot = client.GetEvents();
                    _lastContractsSnapshot = client.GetContracts();
                }

                var updatedSettlement = GetCurrentSnapshotSettlement();
                ShowPopup("Upgrade Complete", $"Upgraded {settlement.Name}.\nWalls={updatedSettlement?.WallLevel ?? 0}\nGranary={updatedSettlement?.GranaryLevel ?? 0}\nBarracks={updatedSettlement?.BarracksLevel ?? 0}\nMarket={updatedSettlement?.MarketLevel ?? 0}");
            }
            catch (Exception exception)
            {
                ShowPopup("Upgrade Failed", exception.Message);
            }
        }

        private void PatrolCurrentSettlement()
        {
            var settlement = GetCurrentSnapshotSettlement();
            if (settlement == null)
            {
                ShowPopup("Patrol", "Enter a tracked settlement first.");
                return;
            }

            try
            {
                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                {
                    _lastSnapshot = client.PatrolSettlement(settlement.SettlementId, _lastSnapshot.Player.PlayerId);
                    _lastPlayersSnapshot = client.GetPlayers();
                    _lastEventsSnapshot = client.GetEvents();
                    _lastContractsSnapshot = client.GetContracts();
                }

                var updatedSettlement = GetCurrentSnapshotSettlement();
                var party = _lastSnapshot.World.Parties.FirstOrDefault(p => p.PartyId == _lastSnapshot.Player.PartyId);
                ShowPopup("Patrol Complete", $"Threat={(updatedSettlement != null ? updatedSettlement.ThreatLevel : 0)}\nSecurity={(updatedSettlement != null ? updatedSettlement.Security : 0)}\nParty={(party != null ? party.TroopCount : 0)}");
            }
            catch (Exception exception)
            {
                ShowPopup("Patrol Failed", exception.Message);
            }
        }

        private void ResupplyParty(int amount)
        {
            var settlement = GetCurrentSnapshotSettlement();
            if (settlement == null)
            {
                ShowPopup("Resupply", "Enter a tracked settlement first.");
                return;
            }

            try
            {
                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                {
                    _lastSnapshot = client.ResupplyParty(settlement.SettlementId, _lastSnapshot.Player.PlayerId, amount);
                    _lastPlayersSnapshot = client.GetPlayers();
                    _lastEventsSnapshot = client.GetEvents();
                    _lastContractsSnapshot = client.GetContracts();
                }

                var party = _lastSnapshot.World.Parties.FirstOrDefault(p => p.PartyId == _lastSnapshot.Player.PartyId);
                var updatedSettlement = GetCurrentSnapshotSettlement();
                ShowPopup("Resupply Complete", $"Party food={(party != null ? party.CargoFood : 0)}\nSettlement food={(updatedSettlement != null ? updatedSettlement.Food : 0)}");
            }
            catch (Exception exception)
            {
                ShowPopup("Resupply Failed", exception.Message);
            }
        }

        private void RepairCurrentSettlement(int amount)
        {
            var settlement = GetCurrentSnapshotSettlement();
            if (settlement == null)
            {
                ShowPopup("Repair", "Enter a tracked settlement first.");
                return;
            }

            try
            {
                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                {
                    _lastSnapshot = client.RepairSettlement(settlement.SettlementId, _lastSnapshot.Player.PlayerId, amount);
                    _lastPlayersSnapshot = client.GetPlayers();
                    _lastEventsSnapshot = client.GetEvents();
                    _lastContractsSnapshot = client.GetContracts();
                    _lastGoalsSnapshot = client.GetGoals();
                }

                var updatedSettlement = GetCurrentSnapshotSettlement();
                ShowPopup("Repair Complete", $"Security={(updatedSettlement != null ? updatedSettlement.Security : 0)}\nProsperity={(updatedSettlement != null ? updatedSettlement.Prosperity : 0)}\nThreat={(updatedSettlement != null ? updatedSettlement.ThreatLevel : 0)}");
            }
            catch (Exception exception)
            {
                ShowPopup("Repair Failed", exception.Message);
            }
        }

        private void DepositToCompany(int amount)
        {
            try
            {
                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                {
                    _lastSnapshot = client.DepositToCompany(_lastSnapshot.Player.PlayerId, amount);
                    _lastPlayersSnapshot = client.GetPlayers();
                    _lastEventsSnapshot = client.GetEvents();
                    _lastContractsSnapshot = client.GetContracts();
                }

                var company = GetCurrentCompany();
                ShowPopup("Company Treasury", $"Deposited {amount} gold.\nCompany treasury is now {(company != null ? company.Treasury : 0)}.");
            }
            catch (Exception exception)
            {
                ShowPopup("Company Deposit Failed", exception.Message);
            }
        }

        private void StartProject(string templateId)
        {
            try
            {
                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                {
                    _lastSnapshot = client.StartProject(_lastSnapshot.Player.PlayerId, templateId);
                    RefreshSnapshots(client);
                    _lastProjectsSnapshot = client.GetProjects();
                }

                ShowPopup("Project Started", $"Started {ResolveProjectTemplateName(templateId)}.\n\n{BuildProjectsSummaryText()}");
            }
            catch (Exception exception)
            {
                ShowPopup("Project Start Failed", exception.Message);
            }
        }

        private void PromptProjectContribution(string resourceKind, params int[] defaults)
        {
            var activeProjects = GetCurrentCompanyActiveProjects()
                .Where(project => ProjectNeedsResource(project, resourceKind))
                .ToList();
            if (activeProjects.Count == 0)
            {
                ShowPopup("Project Contribution", $"No active project currently needs {ResolveResourceDisplayName(resourceKind)}.");
                return;
            }

            ShowProjectSelectionPopup(
                $"Choose Project For {ResolveResourceDisplayName(resourceKind)}",
                $"Choose which active project should receive {ResolveResourceDisplayName(resourceKind)}.",
                activeProjects,
                project =>
                {
                    var maxAvailable = GetMaxAvailableProjectContribution(resourceKind, project);
                    ShowQuantitySelectionPopup(
                        $"Contribute {ResolveResourceDisplayName(resourceKind)}",
                        $"How much {ResolveResourceDisplayName(resourceKind)} do you want to contribute to {project.Name}?",
                        BuildQuantityOptions(maxAvailable, defaults),
                        amount => ContributeToProject(project.ProjectId, resourceKind, amount));
                });
        }

        private void ContributeToProject(string projectId, string resourceKind, int amount)
        {
            try
            {
                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                {
                    _lastSnapshot = client.ContributeToProject(projectId, _lastSnapshot.Player.PlayerId, resourceKind, amount);
                    RefreshSnapshots(client);
                    _lastProjectsSnapshot = client.GetProjects();
                }

                ShowPopup("Project Contribution", $"Contributed {amount} {ResolveResourceDisplayName(resourceKind)}.\n\n{BuildProjectsSummaryText()}");
            }
            catch (Exception exception)
            {
                ShowPopup("Project Contribution Failed", exception.Message);
            }
        }

        private void WithdrawFromCompany(int amount)
        {
            try
            {
                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                {
                    _lastSnapshot = client.WithdrawFromCompany(_lastSnapshot.Player.PlayerId, amount);
                    _lastPlayersSnapshot = client.GetPlayers();
                    _lastEventsSnapshot = client.GetEvents();
                    _lastContractsSnapshot = client.GetContracts();
                }

                var company = GetCurrentCompany();
                ShowPopup("Company Treasury", $"Withdrew {amount} gold.\nCompany treasury is now {(company != null ? company.Treasury : 0)}.");
            }
            catch (Exception exception)
            {
                ShowPopup("Company Withdraw Failed", exception.Message);
            }
        }

        private void RefreshEventsSnapshot()
        {
            try
            {
                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                {
                    _lastEventsSnapshot = client.GetEvents();
                    _lastBattlesSnapshot = client.GetBattles();
                }
            }
            catch (Exception exception)
            {
                ShowPopup("Events Refresh Failed", exception.Message);
            }
        }

        private void AssaultCurrentSettlement()
        {
            var settlement = GetCurrentSnapshotSettlement();
            if (settlement == null)
            {
                ShowPopup("Assault", "Enter a tracked settlement first.");
                return;
            }

            try
            {
                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                {
                    _lastSnapshot = client.AssaultSettlement(settlement.SettlementId, _lastSnapshot.Player.PlayerId);
                    _lastPlayersSnapshot = client.GetPlayers();
                    _lastEventsSnapshot = client.GetEvents();
                    _lastContractsSnapshot = client.GetContracts();
                    _lastGoalsSnapshot = client.GetGoals();
                }

                ShowPopup("Assault Resolved", $"Assault on {settlement.Name} resolved. Check events and holdings for the outcome.");
                ShowCampaignStateHint();
            }
            catch (Exception exception)
            {
                ShowPopup("Assault Failed", exception.Message);
            }
        }

        private void RefreshContractsSnapshot()
        {
            try
            {
                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                {
                    _lastContractsSnapshot = client.GetContracts();
                    _lastBattlesSnapshot = client.GetBattles();
                }
            }
            catch (Exception exception)
            {
                ShowPopup("Contracts Refresh Failed", exception.Message);
            }
        }

        private void RefreshGoalsSnapshot()
        {
            try
            {
                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                {
                    _lastGoalsSnapshot = client.GetGoals();
                    _lastBattlesSnapshot = client.GetBattles();
                }
            }
            catch (Exception exception)
            {
                ShowPopup("Goals Refresh Failed", exception.Message);
            }
        }

        private void RefreshBattlesSnapshot()
        {
            try
            {
                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                {
                    _lastBattlesSnapshot = client.GetBattles();
                }
            }
            catch (Exception exception)
            {
                ShowPopup("Battles Refresh Failed", exception.Message);
            }
        }

        private BattleDto GetLocalOpenBattle()
        {
            var settlement = GetCurrentSnapshotSettlement();
            if (settlement == null || _lastBattlesSnapshot == null || _lastBattlesSnapshot.Battles == null)
            {
                return null;
            }

            return _lastBattlesSnapshot.Battles.FirstOrDefault(
                battle => battle.Status == "open" && battle.SettlementId == settlement.SettlementId
            );
        }

        private bool CanOpenBattleHere()
        {
            var settlement = GetCurrentSnapshotSettlement();
            if (settlement == null || _lastSnapshot == null || _lastSnapshot.Player == null)
            {
                return false;
            }

            if (GetLocalOpenBattle() != null)
            {
                return false;
            }

            if (settlement.OwnerPlayerId == _lastSnapshot.Player.PlayerId)
            {
                return false;
            }

            return string.IsNullOrEmpty(settlement.OwnerCompanyId) || settlement.OwnerCompanyId != _lastSnapshot.Player.CompanyId;
        }

        private bool CanJoinLocalBattle(string side)
        {
            var battle = GetLocalOpenBattle();
            if (battle == null || _lastSnapshot == null || _lastSnapshot.Player == null)
            {
                return false;
            }

            var player = _lastSnapshot.Player;
            if (side == "attackers")
            {
                if (battle.BattleType == "raid")
                {
                    return false;
                }

                if (!string.IsNullOrEmpty(battle.AttackerCompanyId))
                {
                    return battle.AttackerCompanyId == player.CompanyId;
                }

                return !string.IsNullOrEmpty(player.CompanyId);
            }

            if (!string.IsNullOrEmpty(battle.DefenderCompanyId))
            {
                return battle.DefenderCompanyId == player.CompanyId;
            }

            if (!string.IsNullOrEmpty(battle.DefenderPlayerId))
            {
                return battle.DefenderPlayerId == player.PlayerId;
            }

            return true;
        }

        private bool CanResolveLocalBattle()
        {
            var battle = GetLocalOpenBattle();
            if (battle == null || _lastSnapshot == null || _lastSnapshot.Player == null)
            {
                return false;
            }

            return (battle.AttackerPlayerIds != null && battle.AttackerPlayerIds.Contains(_lastSnapshot.Player.PlayerId))
                || (battle.DefenderPlayerIds != null && battle.DefenderPlayerIds.Contains(_lastSnapshot.Player.PlayerId));
        }

        private bool CanReadyLocalBattle()
        {
            var battle = GetLocalOpenBattle();
            if (battle == null || _lastSnapshot == null || _lastSnapshot.Player == null)
            {
                return false;
            }

            var playerId = _lastSnapshot.Player.PlayerId;
            var isAttacker = battle.AttackerPlayerIds != null && battle.AttackerPlayerIds.Contains(playerId);
            var isDefender = battle.DefenderPlayerIds != null && battle.DefenderPlayerIds.Contains(playerId);
            if (!isAttacker && !isDefender)
            {
                return false;
            }

            if (isAttacker)
            {
                return battle.AttackerReadyPlayerIds == null || !battle.AttackerReadyPlayerIds.Contains(playerId);
            }

            return battle.DefenderReadyPlayerIds == null || !battle.DefenderReadyPlayerIds.Contains(playerId);
        }

        private void OpenLocalBattle()
        {
            var settlement = GetCurrentSnapshotSettlement();
            if (settlement == null)
            {
                ShowPopup("Open Battle", "Enter a tracked settlement first.");
                return;
            }

            try
            {
                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                {
                    _lastBattlesSnapshot = client.ChallengeBattle(_lastSnapshot.Player.PlayerId, settlement.SettlementId);
                    RefreshSnapshots(client);
                    _lastBattlesSnapshot = client.GetBattles();
                }

                ShowPopup("Battle Opened", $"Opened a battle for {settlement.Name}. Allies and rivals here can now choose a side.");
            }
            catch (Exception exception)
            {
                ShowPopup("Open Battle Failed", exception.Message);
            }
        }

        private void JoinLocalBattle(string side)
        {
            var battle = GetLocalOpenBattle();
            if (battle == null)
            {
                ShowPopup("Join Battle", "No open battle in this settlement.");
                return;
            }

            try
            {
                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                {
                    _lastBattlesSnapshot = client.JoinBattle(battle.BattleId, _lastSnapshot.Player.PlayerId, side);
                    RefreshSnapshots(client);
                    _lastBattlesSnapshot = client.GetBattles();
                }

                ShowPopup("Join Battle", $"Joined {side} in the battle for {battle.SettlementName}.");
            }
            catch (Exception exception)
            {
                ShowPopup("Battle Join Failed", exception.Message);
            }
        }

        private void ReadyLocalBattle()
        {
            var battle = GetLocalOpenBattle();
            if (battle == null)
            {
                ShowPopup("Ready Battle", "No open battle in this settlement.");
                return;
            }

            try
            {
                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                {
                    _lastBattlesSnapshot = client.ReadyBattle(battle.BattleId, _lastSnapshot.Player.PlayerId);
                    RefreshSnapshots(client);
                    _lastBattlesSnapshot = client.GetBattles();
                }

                ShowPopup("Battle Ready", $"You are now ready for the battle at {battle.SettlementName}.");
            }
            catch (Exception exception)
            {
                ShowPopup("Battle Ready Failed", exception.Message);
            }
        }

        private void ResolveLocalBattle()
        {
            var battle = GetLocalOpenBattle();
            if (battle == null)
            {
                ShowPopup("Resolve Battle", "No open battle in this settlement.");
                return;
            }

            try
            {
                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                {
                    _lastBattlesSnapshot = client.ResolveBattle(battle.BattleId, _lastSnapshot.Player.PlayerId);
                    RefreshSnapshots(client);
                    _lastBattlesSnapshot = client.GetBattles();
                }

                ShowPopup("Battle Resolved", $"Resolved battle for {battle.SettlementName}. Check status, events, and holdings for the outcome.");
                ShowCampaignStateHint();
            }
            catch (Exception exception)
            {
                ShowPopup("Battle Resolve Failed", exception.Message);
            }
        }

        private void CompleteCurrentSettlementContract()
        {
            var settlement = GetCurrentSnapshotSettlement();
            if (settlement == null)
            {
                ShowPopup("Contract", "Enter a tracked settlement first.");
                return;
            }

            if (_lastContractsSnapshot == null || _lastContractsSnapshot.Contracts == null)
            {
                RefreshContractsSnapshot();
            }

            var contract = _lastContractsSnapshot != null
                ? _lastContractsSnapshot.Contracts.FirstOrDefault(c => c.Status == "open" && c.SettlementId == settlement.SettlementId)
                : null;

            if (contract == null)
            {
                ShowPopup("Contract", "No open contract in this settlement.");
                return;
            }

            try
            {
                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                {
                    _lastSnapshot = client.CompleteContract(contract.ContractId, _lastSnapshot.Player.PlayerId);
                    _lastPlayersSnapshot = client.GetPlayers();
                    _lastEventsSnapshot = client.GetEvents();
                    _lastContractsSnapshot = client.GetContracts();
                    _lastGoalsSnapshot = client.GetGoals();
                }

                ShowPopup("Contract Completed", $"Completed {contract.Kind} contract in {contract.SettlementName}.");
                ShowCampaignStateHint();
            }
            catch (Exception exception)
            {
                ShowPopup("Contract Completion Failed", exception.Message);
            }
        }

        private PlayerDto ResolveLocalAllyTransferTarget()
        {
            if (_lastSnapshot == null || _lastSnapshot.Player == null)
            {
                return null;
            }

            if (_lastPlayersSnapshot == null || _lastPlayersSnapshot.Players == null)
            {
                return null;
            }

            var me = _lastSnapshot.Player;
            if (string.IsNullOrEmpty(me.CompanyId) || string.IsNullOrEmpty(me.CurrentSettlementId))
            {
                return null;
            }

            return _lastPlayersSnapshot.Players
                .Where(player =>
                    player.PlayerId != me.PlayerId &&
                    player.CompanyId == me.CompanyId &&
                    player.CurrentSettlementId == me.CurrentSettlementId)
                .OrderBy(player => player.Gold)
                .FirstOrDefault();
        }

        private List<PlayerDto> GetLocalAlliedTargets()
        {
            if (_lastSnapshot == null || _lastSnapshot.Player == null || _lastPlayersSnapshot == null || _lastPlayersSnapshot.Players == null)
            {
                return new List<PlayerDto>();
            }

            var me = _lastSnapshot.Player;
            if (string.IsNullOrEmpty(me.CompanyId) || string.IsNullOrEmpty(me.CurrentSettlementId))
            {
                return new List<PlayerDto>();
            }

            return _lastPlayersSnapshot.Players
                .Where(player =>
                    player.PlayerId != me.PlayerId &&
                    player.CompanyId == me.CompanyId &&
                    player.CurrentSettlementId == me.CurrentSettlementId)
                .OrderBy(player => string.IsNullOrEmpty(player.LordName) ? player.DisplayName : player.LordName)
                .ToList();
        }

        private PlayerDto ResolveLocalAllyTroopTransferTarget()
        {
            if (_lastSnapshot == null || _lastSnapshot.Player == null || _lastPlayersSnapshot == null || _lastPlayersSnapshot.Players == null)
            {
                return null;
            }

            var me = _lastSnapshot.Player;
            if (string.IsNullOrEmpty(me.CompanyId) || string.IsNullOrEmpty(me.CurrentSettlementId))
            {
                return null;
            }

            return _lastPlayersSnapshot.Players
                .Where(player =>
                    player.PlayerId != me.PlayerId &&
                    player.CompanyId == me.CompanyId &&
                    player.CurrentSettlementId == me.CurrentSettlementId)
                .OrderBy(player =>
                {
                    var party = _lastPlayersSnapshot.Parties != null
                        ? _lastPlayersSnapshot.Parties.FirstOrDefault(p => p.PartyId == player.PartyId)
                        : null;
                    return party != null ? party.TroopCount : 0;
                })
                .FirstOrDefault();
        }

        private PlayerDto ResolveLocalAllyInventoryTransferTarget(string itemId)
        {
            if (_lastSnapshot == null || _lastSnapshot.Player == null || _lastPlayersSnapshot == null || _lastPlayersSnapshot.Players == null)
            {
                return null;
            }

            var me = _lastSnapshot.Player;
            if (string.IsNullOrEmpty(me.CompanyId) || string.IsNullOrEmpty(me.CurrentSettlementId))
            {
                return null;
            }

            return _lastPlayersSnapshot.Players
                .Where(player =>
                    player.PlayerId != me.PlayerId &&
                    player.CompanyId == me.CompanyId &&
                    player.CurrentSettlementId == me.CurrentSettlementId)
                .OrderBy(player => player.Inventory != null && player.Inventory.ContainsKey(itemId) ? player.Inventory[itemId] : 0)
                .FirstOrDefault();
        }

        private void TransferGoldToLocalAlly()
        {
            var targets = GetLocalAlliedTargets();
            if (targets.Count == 0)
            {
                ShowPopup("Gold Transfer", "No allied lord in this settlement can receive gold right now.");
                return;
            }
            var maxAvailable = _lastSnapshot != null && _lastSnapshot.Player != null ? _lastSnapshot.Player.Gold : 0;
            ShowAllySelectionPopup("Choose Ally For Gold Transfer", "Choose which allied lord should receive gold.", targets, target =>
            {
                ShowQuantitySelectionPopup(
                    "Choose Gold Amount",
                    $"How much gold do you want to send to {(string.IsNullOrEmpty(target.LordName) ? target.DisplayName : target.LordName)}?",
                    BuildQuantityOptions(maxAvailable, 100, 250, 500, 1000),
                    amount =>
                    {
                        try
                        {
                            using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                            {
                                _lastSnapshot = client.TransferGold(_lastSnapshot.Player.PlayerId, target.PlayerId, amount);
                                RefreshSnapshots(client);
                            }

                            ShowPopup("Gold Transfer", $"Sent {amount} gold to {(string.IsNullOrEmpty(target.LordName) ? target.DisplayName : target.LordName)}.");
                        }
                        catch (Exception exception)
                        {
                            ShowPopup("Gold Transfer Failed", exception.Message);
                        }
                    });
            });
        }

        private void TransferTroopsToLocalAlly()
        {
            var targets = GetLocalAlliedTargets();
            if (targets.Count == 0)
            {
                ShowPopup("Troop Transfer", "No allied lord in this settlement can receive troops right now.");
                return;
            }
            var myParty = _lastSnapshot != null && _lastSnapshot.World != null && _lastSnapshot.Player != null
                ? _lastSnapshot.World.Parties.FirstOrDefault(p => p.PartyId == _lastSnapshot.Player.PartyId)
                : null;
            var maxTransfer = Math.Max(0, (myParty != null ? myParty.TroopCount : 0) - 1);
            ShowAllySelectionPopup("Choose Ally For Troop Transfer", "Choose which allied lord should receive troops.", targets, target =>
            {
                ShowQuantitySelectionPopup(
                    "Choose Troop Amount",
                    $"How many troops do you want to send to {(string.IsNullOrEmpty(target.LordName) ? target.DisplayName : target.LordName)}?",
                    BuildQuantityOptions(maxTransfer, 1, 5, 10, 20),
                    amount =>
                    {
                        try
                        {
                            using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                            {
                                _lastSnapshot = client.TransferTroops(_lastSnapshot.Player.PlayerId, target.PlayerId, amount);
                                RefreshSnapshots(client);
                            }

                            ShowPopup("Troop Transfer", $"Sent {amount} troops to {(string.IsNullOrEmpty(target.LordName) ? target.DisplayName : target.LordName)}.");
                        }
                        catch (Exception exception)
                        {
                            ShowPopup("Troop Transfer Failed", exception.Message);
                        }
                    });
            });
        }

        private void BuyItem(string itemId, int amount)
        {
            try
            {
                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                {
                    _lastSnapshot = client.BuyItem(_lastSnapshot.Player.PlayerId, itemId, amount);
                    RefreshSnapshots(client);
                }

                ShowPopup("Inventory Updated", $"Bought {amount} {ResolveItemDisplayName(itemId)}.\n\n{BuildInventorySummaryText()}");
            }
            catch (Exception exception)
            {
                ShowPopup("Item Purchase Failed", exception.Message);
            }
        }

        private void TransferItemToLocalAlly(string itemId)
        {
            var targets = GetLocalAlliedTargets()
                .Where(player => player.Inventory == null || !player.Inventory.ContainsKey(itemId) || player.Inventory[itemId] < 99)
                .ToList();
            if (targets.Count == 0)
            {
                ShowPopup("Item Transfer", $"No allied lord in this settlement can receive {ResolveItemDisplayName(itemId)} right now.");
                return;
            }
            ShowAllySelectionPopup(
                $"Choose Ally For {ResolveItemDisplayName(itemId)}",
                $"Choose which allied lord should receive {ResolveItemDisplayName(itemId)}.",
                targets,
                target =>
                {
                    var maxAvailable = _lastSnapshot != null && _lastSnapshot.Player != null && _lastSnapshot.Player.Inventory != null && _lastSnapshot.Player.Inventory.ContainsKey(itemId)
                        ? _lastSnapshot.Player.Inventory[itemId]
                        : 0;
                    ShowQuantitySelectionPopup(
                        $"Choose {ResolveItemDisplayName(itemId)} Amount",
                        $"How many {ResolveItemDisplayName(itemId)} do you want to send to {(string.IsNullOrEmpty(target.LordName) ? target.DisplayName : target.LordName)}?",
                        BuildQuantityOptions(maxAvailable, 1, 2, 5, 10),
                        amount =>
                        {
                            try
                            {
                                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                                {
                                    _lastSnapshot = client.TransferItem(_lastSnapshot.Player.PlayerId, target.PlayerId, itemId, amount);
                                    RefreshSnapshots(client);
                                }

                                ShowPopup("Item Transfer", $"Sent {amount} {ResolveItemDisplayName(itemId)} to {(string.IsNullOrEmpty(target.LordName) ? target.DisplayName : target.LordName)}.");
                            }
                            catch (Exception exception)
                            {
                                ShowPopup("Item Transfer Failed", exception.Message);
                            }
                        });
                });
        }

        private void SendReliefPackageToLocalAlly()
        {
            var targets = GetLocalAlliedTargets();
            if (targets.Count == 0)
            {
                ShowPopup("Relief Package", "No allied lord in this settlement can receive a relief package right now.");
                return;
            }

            var maxPackages = Math.Min(
                _lastSnapshot != null && _lastSnapshot.Player != null ? _lastSnapshot.Player.Gold / 100 : 0,
                Math.Min(GetPlayerFoodAmount() / 10, GetPlayerInventoryAmount("medicine"))
            );

            ShowAllySelectionPopup(
                "Choose Ally For Relief Package",
                "Choose which allied lord should receive relief supplies.",
                targets,
                target =>
                {
                    ShowQuantitySelectionPopup(
                        "Choose Relief Package Count",
                        "Each package sends 100 gold, 10 food, and 1 medicine.",
                        BuildQuantityOptions(maxPackages, 1, 2, 3, 5),
                        amount =>
                        {
                            try
                            {
                                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                                {
                                    _lastSnapshot = client.SendReliefPackage(_lastSnapshot.Player.PlayerId, target.PlayerId, amount);
                                    RefreshSnapshots(client);
                                }

                                ShowPopup("Relief Package", $"Sent {amount} relief package(s) to {(string.IsNullOrEmpty(target.LordName) ? target.DisplayName : target.LordName)}.");
                            }
                            catch (Exception exception)
                            {
                                ShowPopup("Relief Package Failed", exception.Message);
                            }
                        });
                });
        }

        private void SendReinforcementPackageToLocalAlly()
        {
            var targets = GetLocalAlliedTargets();
            if (targets.Count == 0)
            {
                ShowPopup("Reinforcement Package", "No allied lord in this settlement can receive a reinforcement package right now.");
                return;
            }

            var myParty = _lastSnapshot != null && _lastSnapshot.World != null && _lastSnapshot.Player != null
                ? _lastSnapshot.World.Parties.FirstOrDefault(p => p.PartyId == _lastSnapshot.Player.PartyId)
                : null;
            var maxPackages = Math.Min(
                Math.Max(0, (myParty != null ? myParty.TroopCount : 0) - 1) / 5,
                Math.Min(
                    GetPlayerInventoryAmount("weapons"),
                    Math.Min(GetPlayerInventoryAmount("horses"), GetPlayerWarSuppliesAmount())
                )
            );

            ShowAllySelectionPopup(
                "Choose Ally For Reinforcement Package",
                "Choose which allied lord should receive reinforcements.",
                targets,
                target =>
                {
                    ShowQuantitySelectionPopup(
                        "Choose Reinforcement Package Count",
                        "Each package sends 5 troops, 1 weapons bundle, 1 horse, and 1 war supplies.",
                        BuildQuantityOptions(maxPackages, 1, 2, 3, 5),
                        amount =>
                        {
                            try
                            {
                                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                                {
                                    _lastSnapshot = client.SendReinforcementPackage(_lastSnapshot.Player.PlayerId, target.PlayerId, amount);
                                    RefreshSnapshots(client);
                                }

                                ShowPopup("Reinforcement Package", $"Sent {amount} reinforcement package(s) to {(string.IsNullOrEmpty(target.LordName) ? target.DisplayName : target.LordName)}.");
                            }
                            catch (Exception exception)
                            {
                                ShowPopup("Reinforcement Package Failed", exception.Message);
                            }
                        });
                });
        }

        private void DepositFoodToCompany(int amount)
        {
            try
            {
                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                {
                    _lastSnapshot = client.DepositFoodToCompany(_lastSnapshot.Player.PlayerId, amount);
                    RefreshSnapshots(client);
                }

                ShowPopup("Company Depot", $"Stored {amount} food in the company depot.\n\n{BuildInventorySummaryText()}");
            }
            catch (Exception exception)
            {
                ShowPopup("Company Depot Error", exception.Message);
            }
        }

        private void DepositItemToCompany(string itemId, int amount)
        {
            try
            {
                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                {
                    _lastSnapshot = client.DepositItemToCompany(_lastSnapshot.Player.PlayerId, itemId, amount);
                    RefreshSnapshots(client);
                }

                ShowPopup("Company Depot", $"Stored {amount} {ResolveItemDisplayName(itemId)}.\n\n{BuildInventorySummaryText()}");
            }
            catch (Exception exception)
            {
                ShowPopup("Company Depot Error", exception.Message);
            }
        }

        private void WithdrawFoodFromCompany(int amount)
        {
            try
            {
                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                {
                    _lastSnapshot = client.WithdrawFoodFromCompany(_lastSnapshot.Player.PlayerId, amount);
                    RefreshSnapshots(client);
                }

                ShowPopup("Company Depot", $"Took {amount} food from the company depot.\n\n{BuildInventorySummaryText()}");
            }
            catch (Exception exception)
            {
                ShowPopup("Company Depot Error", exception.Message);
            }
        }

        private void WithdrawItemFromCompany(string itemId, int amount)
        {
            try
            {
                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                {
                    _lastSnapshot = client.WithdrawItemFromCompany(_lastSnapshot.Player.PlayerId, itemId, amount);
                    RefreshSnapshots(client);
                }

                ShowPopup("Company Depot", $"Took {amount} {ResolveItemDisplayName(itemId)}.\n\n{BuildInventorySummaryText()}");
            }
            catch (Exception exception)
            {
                ShowPopup("Company Depot Error", exception.Message);
            }
        }

        private void BuyWarSupplies(int amount)
        {
            try
            {
                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                {
                    _lastSnapshot = client.BuyWarSupplies(_lastSnapshot.Player.PlayerId, amount);
                    RefreshSnapshots(client);
                }

                ShowPopup("War Supplies", $"Bought {amount} war supplies.\n\n{BuildInventorySummaryText()}");
            }
            catch (Exception exception)
            {
                ShowPopup("War Supplies Purchase Failed", exception.Message);
            }
        }

        private void DepositWarSuppliesToCompany(int amount)
        {
            try
            {
                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                {
                    _lastSnapshot = client.DepositWarSuppliesToCompany(_lastSnapshot.Player.PlayerId, amount);
                    RefreshSnapshots(client);
                }

                ShowPopup("Company Armory", $"Stored {amount} war supplies in the company armory.\n\n{BuildInventorySummaryText()}");
            }
            catch (Exception exception)
            {
                ShowPopup("Company Armory Error", exception.Message);
            }
        }

        private void WithdrawWarSuppliesFromCompany(int amount)
        {
            try
            {
                using (var client = new PersistentWorldApiClient(PersistentWorldConfig.ServerBaseUrl))
                {
                    _lastSnapshot = client.WithdrawWarSuppliesFromCompany(_lastSnapshot.Player.PlayerId, amount);
                    RefreshSnapshots(client);
                }

                ShowPopup("Company Armory", $"Took {amount} war supplies from the company armory.\n\n{BuildInventorySummaryText()}");
            }
            catch (Exception exception)
            {
                ShowPopup("Company Armory Error", exception.Message);
            }
        }

        private void RefreshSnapshots(
            PersistentWorldApiClient client,
            bool includePlayers = true,
            bool includeEvents = true,
            bool includeContracts = true,
            bool includeGoals = true,
            bool includeBattles = true,
            bool includeProjects = true)
        {
            if (includePlayers)
            {
                _lastPlayersSnapshot = client.GetPlayers();
            }

            if (includeEvents)
            {
                _lastEventsSnapshot = client.GetEvents();
            }

            if (includeContracts)
            {
                _lastContractsSnapshot = client.GetContracts();
            }

            if (includeGoals)
            {
                _lastGoalsSnapshot = client.GetGoals();
            }

            if (includeBattles)
            {
                _lastBattlesSnapshot = client.GetBattles();
            }

            if (includeProjects)
            {
                _lastProjectsSnapshot = client.GetProjects();
            }
        }

        private void ShowCampaignStateHint()
        {
            if (_lastSnapshot == null || _lastSnapshot.World == null)
            {
                return;
            }

            var world = _lastSnapshot.World;
            if (string.Equals(world.CampaignStatus, "won", StringComparison.OrdinalIgnoreCase))
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    "Campaign victory achieved. You can keep playing or use Reset Campaign in the hub to begin a fresh three-lord run."
                ));
                return;
            }

            if (string.Equals(world.CampaignStatus, "lost", StringComparison.OrdinalIgnoreCase))
            {
                ShowPopup("Campaign Lost", "Campaign lost. Use Reset Campaign in the hub to restart the shared run.");
            }
        }

        private string ResolveItemDisplayName(string itemId)
        {
            return InventoryItemNames.ContainsKey(itemId) ? InventoryItemNames[itemId] : itemId;
        }

        private int GetPlayerFoodAmount()
        {
            return _lastSnapshot != null && _lastSnapshot.Player != null ? _lastSnapshot.Player.Food : 0;
        }

        private int GetCompanyFoodAmount()
        {
            var company = GetCurrentCompany();
            return company != null ? company.SharedFood : 0;
        }

        private int GetPlayerWarSuppliesAmount()
        {
            return _lastSnapshot != null && _lastSnapshot.Player != null ? _lastSnapshot.Player.WarSupplies : 0;
        }

        private int GetCompanyWarSuppliesAmount()
        {
            var company = GetCurrentCompany();
            return company != null ? company.WarSupplies : 0;
        }

        private int GetPlayerInventoryAmount(string itemId)
        {
            if (_lastSnapshot == null || _lastSnapshot.Player == null || _lastSnapshot.Player.Inventory == null)
            {
                return 0;
            }

            return _lastSnapshot.Player.Inventory.ContainsKey(itemId) ? _lastSnapshot.Player.Inventory[itemId] : 0;
        }

        private int GetCompanyInventoryAmount(string itemId)
        {
            var company = GetCurrentCompany();
            if (company == null || company.ItemStorage == null)
            {
                return 0;
            }

            return company.ItemStorage.ContainsKey(itemId) ? company.ItemStorage[itemId] : 0;
        }

        private bool CanCurrentPlayerStartProjects()
        {
            return _lastSnapshot != null && _lastSnapshot.Player != null && !string.IsNullOrEmpty(_lastSnapshot.Player.CompanyId);
        }

        private List<ProjectDto> GetCurrentCompanyActiveProjects()
        {
            var company = GetCurrentCompany();
            if (company == null || _lastProjectsSnapshot == null || _lastProjectsSnapshot.Projects == null)
            {
                return new List<ProjectDto>();
            }

            return _lastProjectsSnapshot.Projects
                .Where(project => project.CompanyId == company.CompanyId && string.Equals(project.Status, "active", StringComparison.OrdinalIgnoreCase))
                .OrderBy(project => project.Name)
                .ToList();
        }

        private bool HasActiveProjectsNeeding(string resourceKind)
        {
            return GetCurrentCompanyActiveProjects().Any(project => ProjectNeedsResource(project, resourceKind));
        }

        private bool ProjectNeedsResource(ProjectDto project, string resourceKind)
        {
            if (project == null || project.Requirements == null)
            {
                return false;
            }

            if (!project.Requirements.ContainsKey(resourceKind))
            {
                return false;
            }

            var target = project.Requirements[resourceKind];
            var current = project.Progress != null && project.Progress.ContainsKey(resourceKind) ? project.Progress[resourceKind] : 0;
            return current < target;
        }

        private int GetRemainingProjectRequirement(ProjectDto project, string resourceKind)
        {
            if (project == null || project.Requirements == null || !project.Requirements.ContainsKey(resourceKind))
            {
                return 0;
            }

            var target = project.Requirements[resourceKind];
            var current = project.Progress != null && project.Progress.ContainsKey(resourceKind) ? project.Progress[resourceKind] : 0;
            return Math.Max(0, target - current);
        }

        private int GetMaxAvailableProjectContribution(string resourceKind, ProjectDto project)
        {
            var remaining = GetRemainingProjectRequirement(project, resourceKind);
            switch (resourceKind)
            {
                case "gold":
                    return Math.Min(remaining, _lastSnapshot != null && _lastSnapshot.Player != null ? _lastSnapshot.Player.Gold : 0);
                case "food":
                    return Math.Min(remaining, GetPlayerFoodAmount());
                case "warSupplies":
                    return Math.Min(remaining, GetPlayerWarSuppliesAmount());
                default:
                    return Math.Min(remaining, GetPlayerInventoryAmount(resourceKind));
            }
        }

        private string ResolveProjectTemplateName(string templateId)
        {
            switch (templateId)
            {
                case "fortification_program":
                    return "Fortification Program";
                case "supply_network":
                    return "Supply Network";
                case "armory_drive":
                    return "Armory Drive";
                case "recovery_corps":
                    return "Recovery Corps";
                default:
                    return templateId;
            }
        }

        private string ResolveResourceDisplayName(string resourceKind)
        {
            switch (resourceKind)
            {
                case "gold":
                    return "Gold";
                case "food":
                    return "Food";
                case "warSupplies":
                    return "War Supplies";
                default:
                    return ResolveItemDisplayName(resourceKind);
            }
        }

        private void PromptBuyItem(string itemId, params int[] defaults)
        {
            var maxByGold = ResolveMaxAffordableUnits(itemId);
            ShowQuantitySelectionPopup(
                $"Buy {ResolveItemDisplayName(itemId)}",
                $"Choose how many {ResolveItemDisplayName(itemId)} to buy.",
                BuildQuantityOptions(maxByGold, defaults),
                amount => BuyItem(itemId, amount));
        }

        private void PromptBuyWarSupplies(params int[] defaults)
        {
            var maxByGold = _lastSnapshot != null && _lastSnapshot.Player != null ? Math.Max(0, _lastSnapshot.Player.Gold / 40) : 0;
            ShowQuantitySelectionPopup(
                "Buy War Supplies",
                "Choose how many war supplies to buy.",
                BuildQuantityOptions(maxByGold, defaults),
                BuyWarSupplies);
        }

        private void PromptFoodDepotDeposit(params int[] defaults)
        {
            ShowQuantitySelectionPopup(
                "Store Food In Company Depot",
                "Choose how much food to store in the company depot.",
                BuildQuantityOptions(GetPlayerFoodAmount(), defaults),
                DepositFoodToCompany);
        }

        private void PromptFoodDepotWithdraw(params int[] defaults)
        {
            ShowQuantitySelectionPopup(
                "Take Food From Company Depot",
                "Choose how much food to take from the company depot.",
                BuildQuantityOptions(GetCompanyFoodAmount(), defaults),
                WithdrawFoodFromCompany);
        }

        private void PromptWarSuppliesDeposit(params int[] defaults)
        {
            ShowQuantitySelectionPopup(
                "Store War Supplies In Company Armory",
                "Choose how many war supplies to store in the company armory.",
                BuildQuantityOptions(GetPlayerWarSuppliesAmount(), defaults),
                DepositWarSuppliesToCompany);
        }

        private void PromptWarSuppliesWithdraw(params int[] defaults)
        {
            ShowQuantitySelectionPopup(
                "Take War Supplies From Company Armory",
                "Choose how many war supplies to take from the company armory.",
                BuildQuantityOptions(GetCompanyWarSuppliesAmount(), defaults),
                WithdrawWarSuppliesFromCompany);
        }

        private void PromptCompanyItemDeposit(string itemId, params int[] defaults)
        {
            ShowQuantitySelectionPopup(
                $"Store {ResolveItemDisplayName(itemId)} In Company Depot",
                $"Choose how many {ResolveItemDisplayName(itemId)} to store.",
                BuildQuantityOptions(GetPlayerInventoryAmount(itemId), defaults),
                amount => DepositItemToCompany(itemId, amount));
        }

        private void PromptCompanyItemWithdraw(string itemId, params int[] defaults)
        {
            ShowQuantitySelectionPopup(
                $"Take {ResolveItemDisplayName(itemId)} From Company Depot",
                $"Choose how many {ResolveItemDisplayName(itemId)} to take.",
                BuildQuantityOptions(GetCompanyInventoryAmount(itemId), defaults),
                amount => WithdrawItemFromCompany(itemId, amount));
        }

        private int ResolveMaxAffordableUnits(string itemId)
        {
            if (_lastSnapshot == null || _lastSnapshot.Player == null)
            {
                return 0;
            }

            var unitCost = 0;
            switch (itemId)
            {
                case "medicine":
                    unitCost = 45;
                    break;
                case "tools":
                    unitCost = 55;
                    break;
                case "weapons":
                    unitCost = 90;
                    break;
                case "horses":
                    unitCost = 150;
                    break;
            }

            return unitCost > 0 ? Math.Max(0, _lastSnapshot.Player.Gold / unitCost) : 0;
        }

        private List<int> BuildQuantityOptions(int maxAvailable, params int[] defaults)
        {
            var options = defaults
                .Where(value => value > 0 && value <= maxAvailable)
                .Distinct()
                .OrderBy(value => value)
                .ToList();

            if (maxAvailable > 0 && !options.Contains(maxAvailable))
            {
                options.Add(maxAvailable);
            }

            return options;
        }

        private void ShowAllySelectionPopup(string title, string description, List<PlayerDto> players, Action<PlayerDto> onSelected)
        {
            if (players == null || players.Count == 0)
            {
                ShowPopup(title, "No eligible allied lords are available here.");
                return;
            }

            try
            {
                var elements = players
                    .Select(player => new InquiryElement(
                        player.PlayerId,
                        $"{(string.IsNullOrEmpty(player.LordName) ? player.DisplayName : player.LordName)} [{player.PlayerRole ?? "lord"}]",
                        null,
                        true,
                        $"{player.ClanName ?? "Unknown clan"} | Gold {player.Gold}"
                    ))
                    .ToList();

                var inquiry = new MultiSelectionInquiryData(
                    title,
                    description,
                    elements,
                    true,
                    1,
                    1,
                    "Select",
                    "Cancel",
                    selected =>
                    {
                        var picked = selected != null ? selected.FirstOrDefault() : null;
                        var playerId = picked != null ? picked.Identifier as string : null;
                        var target = players.FirstOrDefault(player => player.PlayerId == playerId);
                        if (target != null)
                        {
                            onSelected(target);
                        }
                    },
                    null,
                    string.Empty
                );

                if (TryShowMultiSelectionInquiry(inquiry))
                {
                    return;
                }
            }
            catch
            {
            }

            var lines = players.Select((player, index) =>
                $"{index + 1}. {(string.IsNullOrEmpty(player.LordName) ? player.DisplayName : player.LordName)} [{player.PlayerRole ?? "lord"}]").ToList();
            ShowPopup(title, description + Environment.NewLine + Environment.NewLine + string.Join(Environment.NewLine, lines));
        }

        private void ShowProjectSelectionPopup(string title, string description, List<ProjectDto> projects, Action<ProjectDto> onSelected)
        {
            if (projects == null || projects.Count == 0)
            {
                ShowPopup(title, "No eligible projects are available.");
                return;
            }

            try
            {
                var elements = projects
                    .Select(project => new InquiryElement(
                        project.ProjectId,
                        project.Name,
                        null,
                        true,
                        project.Description ?? string.Empty
                    ))
                    .ToList();

                var inquiry = new MultiSelectionInquiryData(
                    title,
                    description,
                    elements,
                    true,
                    1,
                    1,
                    "Select",
                    "Cancel",
                    selected =>
                    {
                        var picked = selected != null ? selected.FirstOrDefault() : null;
                        var projectId = picked != null ? picked.Identifier as string : null;
                        var project = projects.FirstOrDefault(item => item.ProjectId == projectId);
                        if (project != null)
                        {
                            onSelected(project);
                        }
                    },
                    null,
                    string.Empty
                );

                if (TryShowMultiSelectionInquiry(inquiry))
                {
                    return;
                }
            }
            catch
            {
            }

            var lines = projects.Select((project, index) => $"{index + 1}. {project.Name}").ToList();
            ShowPopup(title, description + Environment.NewLine + Environment.NewLine + string.Join(Environment.NewLine, lines));
        }

        private void ShowQuantitySelectionPopup(string title, string description, List<int> quantities, Action<int> onSelected)
        {
            if (quantities == null || quantities.Count == 0)
            {
                ShowPopup(title, "No valid amount is available right now.");
                return;
            }

            try
            {
                var elements = quantities
                    .Select(value => new InquiryElement(value, value.ToString(), null, true, $"Amount: {value}"))
                    .ToList();

                var inquiry = new MultiSelectionInquiryData(
                    title,
                    description,
                    elements,
                    true,
                    1,
                    1,
                    "Select",
                    "Cancel",
                    selected =>
                    {
                        var picked = selected != null ? selected.FirstOrDefault() : null;
                        if (picked != null && picked.Identifier is int value)
                        {
                            onSelected(value);
                        }
                    },
                    null,
                    string.Empty
                );

                if (TryShowMultiSelectionInquiry(inquiry))
                {
                    return;
                }
            }
            catch
            {
            }

            ShowPopup(title, description + Environment.NewLine + Environment.NewLine + "Available amounts: " + string.Join(", ", quantities));
        }

        private void ShowPopup(string title, string text)
        {
            if (TryShowInquiryPopup(title, text))
            {
                return;
            }

            InformationManager.DisplayMessage(new InformationMessage($"{title}: {text}"));
        }

        private bool TryShowMultiSelectionInquiry(MultiSelectionInquiryData inquiry)
        {
            try
            {
                var managerTypes = new[]
                {
                    Type.GetType("TaleWorlds.Core.MBInformationManager, TaleWorlds.Core"),
                    typeof(InformationManager)
                }.Where(type => type != null).ToList();

                foreach (var managerType in managerTypes)
                {
                    var method = managerType.GetMethods(BindingFlags.Public | BindingFlags.Static)
                        .FirstOrDefault(m => m.Name == "ShowMultiSelectionInquiry");
                    if (method == null)
                    {
                        continue;
                    }

                    var parameters = method.GetParameters();
                    if (parameters.Length == 1)
                    {
                        method.Invoke(null, new object[] { inquiry });
                    }
                    else if (parameters.Length == 2)
                    {
                        method.Invoke(null, new object[] { inquiry, false });
                    }
                    else
                    {
                        var args = new object[parameters.Length];
                        args[0] = inquiry;
                        for (var i = 1; i < parameters.Length; i++)
                        {
                            args[i] = parameters[i].ParameterType == typeof(bool) ? (object)false : null;
                        }
                        method.Invoke(null, args);
                    }

                    return true;
                }
            }
            catch
            {
            }

            return false;
        }

        private bool TryShowInquiryPopup(string title, string text)
        {
            try
            {
                var inquiryType = AppDomain.CurrentDomain.GetAssemblies()
                    .Select(a => a.GetType("TaleWorlds.Core.InquiryData"))
                    .FirstOrDefault(t => t != null);
                if (inquiryType == null)
                {
                    return false;
                }

                object inquiry = null;
                var constructors = inquiryType.GetConstructors().OrderByDescending(c => c.GetParameters().Length).ToList();
                foreach (var ctor in constructors)
                {
                    var p = ctor.GetParameters();
                    try
                    {
                        if (p.Length == 8)
                        {
                            inquiry = ctor.Invoke(new object[] { title, text, true, false, "OK", string.Empty, null, null });
                            break;
                        }

                        if (p.Length == 7)
                        {
                            inquiry = ctor.Invoke(new object[] { title, text, true, false, "OK", null, null });
                            break;
                        }
                    }
                    catch
                    {
                    }
                }

                if (inquiry == null)
                {
                    return false;
                }

                var managerTypes = new[]
                {
                    Type.GetType("TaleWorlds.Core.MBInformationManager, TaleWorlds.Core"),
                    typeof(InformationManager)
                }.Where(type => type != null).ToList();

                foreach (var managerType in managerTypes)
                {
                    var showMethod = managerType.GetMethods(BindingFlags.Public | BindingFlags.Static)
                        .FirstOrDefault(m => m.Name == "ShowInquiry");
                    if (showMethod == null)
                    {
                        continue;
                    }

                    var parameters = showMethod.GetParameters();
                    if (parameters.Length == 1)
                    {
                        showMethod.Invoke(null, new object[] { inquiry });
                    }
                    else if (parameters.Length == 2)
                    {
                        showMethod.Invoke(null, new object[] { inquiry, false });
                    }
                    else
                    {
                        var args = new object[parameters.Length];
                        args[0] = inquiry;
                        for (var i = 1; i < parameters.Length; i++)
                        {
                            args[i] = parameters[i].ParameterType == typeof(bool) ? (object)false : null;
                        }
                        showMethod.Invoke(null, args);
                    }

                    return true;
                }
            }
            catch
            {
            }

            return false;
        }

        private static string SanitizeId(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return "unknown";
            }

            return value.Replace("-", "_").Replace(":", "_").Replace("/", "_");
        }
    }
}
