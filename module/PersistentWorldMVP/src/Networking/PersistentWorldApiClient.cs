using System;
using System.Net.Http;
using System.Text;
using Newtonsoft.Json;
using PersistentWorldMVP.Models;

namespace PersistentWorldMVP.Networking
{
    public sealed class PersistentWorldApiClient : IDisposable
    {
        private readonly HttpClient _httpClient;

        public PersistentWorldApiClient(string serverBaseUrl)
        {
            _httpClient = new HttpClient
            {
                BaseAddress = new Uri(serverBaseUrl.TrimEnd('/') + "/"),
                Timeout = TimeSpan.FromSeconds(10)
            };
        }

        public ConnectResponseDto Connect(string playerKey, string displayName, string lordName, string clanName, string culture, string companyName, string playerRole)
        {
            return PostJson<ConnectResponseDto>("player/connect", new
            {
                playerKey = playerKey,
                displayName = displayName,
                lordName = lordName,
                clanName = clanName,
                culture = culture,
                companyName = companyName,
                playerRole = playerRole
            });
        }

        public ConnectResponseDto AdvanceTick(string displayName)
        {
            return PostJson<ConnectResponseDto>("tick", new
            {
                displayName = displayName
            });
        }

        public PlayersResponseDto GetPlayers()
        {
            var response = _httpClient.GetAsync("players").Result;
            var responseBody = response.Content.ReadAsStringAsync().Result;
            response.EnsureSuccessStatusCode();
            return JsonConvert.DeserializeObject<PlayersResponseDto>(responseBody);
        }

        public EventsResponseDto GetEvents()
        {
            var response = _httpClient.GetAsync("events").Result;
            var responseBody = response.Content.ReadAsStringAsync().Result;
            response.EnsureSuccessStatusCode();
            return JsonConvert.DeserializeObject<EventsResponseDto>(responseBody);
        }

        public ContractsResponseDto GetContracts()
        {
            var response = _httpClient.GetAsync("contracts").Result;
            var responseBody = response.Content.ReadAsStringAsync().Result;
            response.EnsureSuccessStatusCode();
            return JsonConvert.DeserializeObject<ContractsResponseDto>(responseBody);
        }

        public GoalsResponseDto GetGoals()
        {
            var response = _httpClient.GetAsync("goals").Result;
            var responseBody = response.Content.ReadAsStringAsync().Result;
            response.EnsureSuccessStatusCode();
            return JsonConvert.DeserializeObject<GoalsResponseDto>(responseBody);
        }

        public BattlesResponseDto GetBattles()
        {
            var response = _httpClient.GetAsync("battles").Result;
            var responseBody = response.Content.ReadAsStringAsync().Result;
            response.EnsureSuccessStatusCode();
            return JsonConvert.DeserializeObject<BattlesResponseDto>(responseBody);
        }

        public ProjectsResponseDto GetProjects()
        {
            var response = _httpClient.GetAsync("projects").Result;
            var responseBody = response.Content.ReadAsStringAsync().Result;
            response.EnsureSuccessStatusCode();
            return JsonConvert.DeserializeObject<ProjectsResponseDto>(responseBody);
        }

        public ConnectResponseDto MovePartyAndEnterSettlement(string partyId, string playerId, string settlementId)
        {
            PostJson<object>($"party/{partyId}/move", new
            {
                targetNodeId = settlementId
            });

            return PostJson<ConnectResponseDto>($"settlement/{settlementId}/enter", new
            {
                playerId = playerId
            });
        }

        public ConnectResponseDto RecruitTroops(string settlementId, string playerId, int count)
        {
            return PostJson<ConnectResponseDto>($"settlement/{settlementId}/recruit", new
            {
                playerId = playerId,
                count = count
            });
        }

        public ConnectResponseDto ClaimSettlement(string settlementId, string playerId)
        {
            return PostJson<ConnectResponseDto>($"settlement/{settlementId}/claim", new
            {
                playerId = playerId
            });
        }

        public ConnectResponseDto GrantSettlementToCompany(string settlementId, string playerId)
        {
            return PostJson<ConnectResponseDto>($"settlement/{settlementId}/grant", new
            {
                playerId = playerId
            });
        }

        public ConnectResponseDto InvestInSettlement(string settlementId, string playerId, int amount)
        {
            return PostJson<ConnectResponseDto>($"settlement/{settlementId}/invest", new
            {
                playerId = playerId,
                amount = amount
            });
        }

        public ConnectResponseDto DepositTroopsToGarrison(string settlementId, string playerId, int amount)
        {
            return PostJson<ConnectResponseDto>($"settlement/{settlementId}/garrison/deposit", new
            {
                playerId = playerId,
                amount = amount
            });
        }

        public ConnectResponseDto WithdrawTroopsFromGarrison(string settlementId, string playerId, int amount)
        {
            return PostJson<ConnectResponseDto>($"settlement/{settlementId}/garrison/withdraw", new
            {
                playerId = playerId,
                amount = amount
            });
        }

        public ConnectResponseDto UpgradeSettlement(string settlementId, string playerId, string upgradeType)
        {
            return PostJson<ConnectResponseDto>($"settlement/{settlementId}/upgrade", new
            {
                playerId = playerId,
                upgradeType = upgradeType
            });
        }

        public ConnectResponseDto PatrolSettlement(string settlementId, string playerId)
        {
            return PostJson<ConnectResponseDto>($"settlement/{settlementId}/patrol", new
            {
                playerId = playerId
            });
        }

        public ConnectResponseDto ResupplyParty(string settlementId, string playerId, int amount)
        {
            return PostJson<ConnectResponseDto>($"settlement/{settlementId}/resupply", new
            {
                playerId = playerId,
                amount = amount
            });
        }

        public ConnectResponseDto RepairSettlement(string settlementId, string playerId, int amount)
        {
            return PostJson<ConnectResponseDto>($"settlement/{settlementId}/repair", new
            {
                playerId = playerId,
                amount = amount
            });
        }

        public ConnectResponseDto AssaultSettlement(string settlementId, string playerId)
        {
            return PostJson<ConnectResponseDto>($"settlement/{settlementId}/assault", new
            {
                playerId = playerId
            });
        }

        public ConnectResponseDto CompleteContract(string contractId, string playerId)
        {
            return PostJson<ConnectResponseDto>($"contracts/{contractId}/complete", new
            {
                playerId = playerId
            });
        }

        public ConnectResponseDto DepositToCompany(string playerId, int amount)
        {
            return PostJson<ConnectResponseDto>("company/deposit", new
            {
                playerId = playerId,
                amount = amount
            });
        }

        public ConnectResponseDto WithdrawFromCompany(string playerId, int amount)
        {
            return PostJson<ConnectResponseDto>("company/withdraw", new
            {
                playerId = playerId,
                amount = amount
            });
        }

        public ConnectResponseDto TransferGold(string fromPlayerId, string toPlayerId, int amount)
        {
            return PostJson<ConnectResponseDto>("player/transfer-gold", new
            {
                fromPlayerId = fromPlayerId,
                toPlayerId = toPlayerId,
                amount = amount
            });
        }

        public ConnectResponseDto TransferTroops(string fromPlayerId, string toPlayerId, int amount)
        {
            return PostJson<ConnectResponseDto>("player/transfer-troops", new
            {
                fromPlayerId = fromPlayerId,
                toPlayerId = toPlayerId,
                amount = amount
            });
        }

        public ConnectResponseDto BuyItem(string playerId, string itemId, int amount)
        {
            return PostJson<ConnectResponseDto>("player/buy-item", new
            {
                playerId = playerId,
                itemId = itemId,
                amount = amount
            });
        }

        public ConnectResponseDto TransferItem(string fromPlayerId, string toPlayerId, string itemId, int amount)
        {
            return PostJson<ConnectResponseDto>("player/transfer-item", new
            {
                fromPlayerId = fromPlayerId,
                toPlayerId = toPlayerId,
                itemId = itemId,
                amount = amount
            });
        }

        public ConnectResponseDto SendReliefPackage(string fromPlayerId, string toPlayerId, int packageCount)
        {
            return PostJson<ConnectResponseDto>("player/support-relief", new
            {
                fromPlayerId = fromPlayerId,
                toPlayerId = toPlayerId,
                packageCount = packageCount
            });
        }

        public ConnectResponseDto SendReinforcementPackage(string fromPlayerId, string toPlayerId, int packageCount)
        {
            return PostJson<ConnectResponseDto>("player/support-reinforce", new
            {
                fromPlayerId = fromPlayerId,
                toPlayerId = toPlayerId,
                packageCount = packageCount
            });
        }

        public ConnectResponseDto DepositFoodToCompany(string playerId, int amount)
        {
            return PostJson<ConnectResponseDto>("company/storage/deposit-food", new
            {
                playerId = playerId,
                amount = amount
            });
        }

        public ConnectResponseDto WithdrawFoodFromCompany(string playerId, int amount)
        {
            return PostJson<ConnectResponseDto>("company/storage/withdraw-food", new
            {
                playerId = playerId,
                amount = amount
            });
        }

        public ConnectResponseDto BuyWarSupplies(string playerId, int amount)
        {
            return PostJson<ConnectResponseDto>("player/buy-war-supplies", new
            {
                playerId = playerId,
                amount = amount
            });
        }

        public ConnectResponseDto DepositWarSuppliesToCompany(string playerId, int amount)
        {
            return PostJson<ConnectResponseDto>("company/storage/deposit-war-supplies", new
            {
                playerId = playerId,
                amount = amount
            });
        }

        public ConnectResponseDto WithdrawWarSuppliesFromCompany(string playerId, int amount)
        {
            return PostJson<ConnectResponseDto>("company/storage/withdraw-war-supplies", new
            {
                playerId = playerId,
                amount = amount
            });
        }

        public ConnectResponseDto DepositItemToCompany(string playerId, string itemId, int amount)
        {
            return PostJson<ConnectResponseDto>("company/storage/deposit-item", new
            {
                playerId = playerId,
                itemId = itemId,
                amount = amount
            });
        }

        public ConnectResponseDto WithdrawItemFromCompany(string playerId, string itemId, int amount)
        {
            return PostJson<ConnectResponseDto>("company/storage/withdraw-item", new
            {
                playerId = playerId,
                itemId = itemId,
                amount = amount
            });
        }

        public BattlesResponseDto ChallengeBattle(string playerId, string settlementId)
        {
            return PostJson<BattlesResponseDto>("battle/challenge", new
            {
                playerId = playerId,
                settlementId = settlementId
            });
        }

        public BattlesResponseDto JoinBattle(string battleId, string playerId, string side)
        {
            return PostJson<BattlesResponseDto>($"battle/{battleId}/join", new
            {
                playerId = playerId,
                side = side
            });
        }

        public BattlesResponseDto ReadyBattle(string battleId, string playerId)
        {
            return PostJson<BattlesResponseDto>($"battle/{battleId}/ready", new
            {
                playerId = playerId
            });
        }

        public BattlesResponseDto ResolveBattle(string battleId, string playerId)
        {
            return PostJson<BattlesResponseDto>($"battle/{battleId}/resolve", new
            {
                playerId = playerId
            });
        }

        public ConnectResponseDto ResetCampaign()
        {
            return PostJson<ConnectResponseDto>("campaign/reset", new { });
        }

        public ConnectResponseDto StartProject(string playerId, string templateId)
        {
            return PostJson<ConnectResponseDto>("projects/start", new
            {
                playerId = playerId,
                templateId = templateId
            });
        }

        public ConnectResponseDto ContributeToProject(string projectId, string playerId, string resourceKind, int amount)
        {
            return PostJson<ConnectResponseDto>($"projects/{projectId}/contribute", new
            {
                playerId = playerId,
                resourceKind = resourceKind,
                amount = amount
            });
        }

        private T PostJson<T>(string relativeUrl, object payload)
        {
            var json = JsonConvert.SerializeObject(payload);
            var response = _httpClient
                .PostAsync(relativeUrl, new StringContent(json, Encoding.UTF8, "application/json"))
                .Result;

            var responseBody = response.Content.ReadAsStringAsync().Result;
            response.EnsureSuccessStatusCode();

            return JsonConvert.DeserializeObject<T>(responseBody);
        }

        public void Dispose()
        {
            _httpClient.Dispose();
        }
    }
}
