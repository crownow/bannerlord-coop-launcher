using System.Collections.Generic;

namespace PersistentWorldMVP.Models
{
    public class ConnectResponseDto
    {
        public bool Ok { get; set; }
        public WorldStateDto World { get; set; }
        public PlayerDto Player { get; set; }
    }

    public class WorldStateDto
    {
        public string WorldId { get; set; }
        public int Tick { get; set; }
        public string TimeOfDay { get; set; }
        public string Season { get; set; }
        public string CampaignStatus { get; set; }
        public string CampaignOutcome { get; set; }
        public string CampaignMessage { get; set; }
        public List<RivalFactionDto> RivalFactions { get; set; }
        public List<CompanyDto> Companies { get; set; }
        public List<PlayerDto> Players { get; set; }
        public List<PartyDto> Parties { get; set; }
        public List<SettlementDto> Settlements { get; set; }
        public List<ProjectDto> Projects { get; set; }
    }

    public class RivalFactionDto
    {
        public string FactionId { get; set; }
        public string Name { get; set; }
        public int Strength { get; set; }
        public int Aggression { get; set; }
        public string Phase { get; set; }
        public string ArcStage { get; set; }
        public string CampaignObjective { get; set; }
        public int ArcProgress { get; set; }
        public string TargetSettlementId { get; set; }
        public string CurrentTargetName { get; set; }
        public string GrudgeTargetType { get; set; }
        public string GrudgeTargetId { get; set; }
        public string GrudgeTargetName { get; set; }
        public int GrudgeScore { get; set; }
        public int LastActionTick { get; set; }
    }

    public class CompanyDto
    {
        public string CompanyId { get; set; }
        public string Name { get; set; }
        public int Treasury { get; set; }
        public int SharedFood { get; set; }
        public int WarSupplies { get; set; }
        public int Renown { get; set; }
        public Dictionary<string, int> ItemStorage { get; set; }
        public List<string> MemberPlayerIds { get; set; }
        public List<string> OwnedSettlementIds { get; set; }
    }

    public class PlayerDto
    {
        public string PlayerId { get; set; }
        public string PlayerKey { get; set; }
        public string DisplayName { get; set; }
        public string Title { get; set; }
        public string LordName { get; set; }
        public string ClanName { get; set; }
        public string Culture { get; set; }
        public string PlayerRole { get; set; }
        public int Gold { get; set; }
        public int Renown { get; set; }
        public int Food { get; set; }
        public int WarSupplies { get; set; }
        public Dictionary<string, int> Inventory { get; set; }
        public string CompanyId { get; set; }
        public string PartyId { get; set; }
        public string CurrentSettlementId { get; set; }
        public string HomeSettlementId { get; set; }
        public List<string> OwnedSettlementIds { get; set; }
        public string RoleObjectiveTitle { get; set; }
        public int RoleObjectiveCurrent { get; set; }
        public int RoleObjectiveTarget { get; set; }
        public bool RoleObjectiveCompleted { get; set; }
    }

    public class PartyDto
    {
        public string PartyId { get; set; }
        public string OwnerPlayerId { get; set; }
        public string LocationNodeId { get; set; }
        public int TroopCount { get; set; }
        public string Status { get; set; }
        public int Speed { get; set; }
        public int CargoFood { get; set; }
    }

    public class SettlementDto
    {
        public string SettlementId { get; set; }
        public string Name { get; set; }
        public string Type { get; set; }
        public string OwnerFactionId { get; set; }
        public string OwnerPlayerId { get; set; }
        public string OwnerCompanyId { get; set; }
        public int Prosperity { get; set; }
        public int Security { get; set; }
        public int Food { get; set; }
        public int Garrison { get; set; }
        public int Militia { get; set; }
        public int Treasury { get; set; }
        public int WallLevel { get; set; }
        public int GranaryLevel { get; set; }
        public int BarracksLevel { get; set; }
        public int MarketLevel { get; set; }
        public int ThreatLevel { get; set; }
        public int LastRaidTick { get; set; }
    }

    public class PlayersResponseDto
    {
        public bool Ok { get; set; }
        public List<CompanyDto> Companies { get; set; }
        public List<PlayerDto> Players { get; set; }
        public List<PartyDto> Parties { get; set; }
    }

    public class EventsResponseDto
    {
        public bool Ok { get; set; }
        public List<WorldEventDto> Events { get; set; }
    }

    public class ContractsResponseDto
    {
        public bool Ok { get; set; }
        public List<ContractDto> Contracts { get; set; }
    }

    public class GoalsResponseDto
    {
        public bool Ok { get; set; }
        public List<WorldGoalDto> Goals { get; set; }
    }

    public class BattlesResponseDto
    {
        public bool Ok { get; set; }
        public List<BattleDto> Battles { get; set; }
    }

    public class ProjectsResponseDto
    {
        public bool Ok { get; set; }
        public List<ProjectDto> Projects { get; set; }
    }

    public class ContractDto
    {
        public string ContractId { get; set; }
        public string SettlementId { get; set; }
        public string SettlementName { get; set; }
        public string Kind { get; set; }
        public string Status { get; set; }
        public string Urgency { get; set; }
        public string IssuerName { get; set; }
        public string BattleId { get; set; }
        public string ChainId { get; set; }
        public int? ChainStage { get; set; }
        public string ObjectiveText { get; set; }
        public int RewardGold { get; set; }
        public int RewardRenown { get; set; }
    }

    public class WorldEventDto
    {
        public string EventId { get; set; }
        public int Tick { get; set; }
        public string Kind { get; set; }
        public string Text { get; set; }
    }

    public class WorldGoalDto
    {
        public string GoalId { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string Kind { get; set; }
        public int Target { get; set; }
        public int Current { get; set; }
        public bool Completed { get; set; }
    }

    public class BattleDto
    {
        public string BattleId { get; set; }
        public string BattleType { get; set; }
        public string SettlementId { get; set; }
        public string SettlementName { get; set; }
        public string Status { get; set; }
        public string AttackerCompanyId { get; set; }
        public string AttackerFactionName { get; set; }
        public string DefenderCompanyId { get; set; }
        public string DefenderPlayerId { get; set; }
        public List<string> AttackerPlayerIds { get; set; }
        public List<string> DefenderPlayerIds { get; set; }
        public List<string> AttackerReadyPlayerIds { get; set; }
        public List<string> DefenderReadyPlayerIds { get; set; }
        public string WinnerSide { get; set; }
    }

    public class ProjectDto
    {
        public string ProjectId { get; set; }
        public string CompanyId { get; set; }
        public string TemplateId { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string Status { get; set; }
        public Dictionary<string, int> Requirements { get; set; }
        public Dictionary<string, int> Progress { get; set; }
        public int StartedTick { get; set; }
        public int? CompletedTick { get; set; }
    }
}
