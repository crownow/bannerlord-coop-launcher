using System;
using System.IO;
using Newtonsoft.Json;

namespace PersistentWorldMVP
{
    public static class PersistentWorldConfig
    {
        private static PersistentWorldClientConfig _cached;

        public static string ServerBaseUrl => Load().ServerBaseUrl;

        public static string DefaultDisplayName => Load().DisplayName;

        public static string PlayerKey => Load().PlayerKey;

        public static string DefaultLordName => Load().LordName;

        public static string DefaultClanName => Load().ClanName;

        public static string DefaultCulture => Load().Culture;

        public static string DefaultCompanyName => Load().CompanyName;

        public static string DefaultPlayerRole => Load().PlayerRole;

        public static PersistentWorldClientConfig Load()
        {
            if (_cached != null)
            {
                return _cached;
            }

            var config = new PersistentWorldClientConfig
            {
                ServerBaseUrl = "http://127.0.0.1:8787",
                PlayerKey = "player-local",
                DisplayName = "Player",
                LordName = "Player",
                ClanName = "House Player",
                Culture = "empire",
                CompanyName = "CompanyA",
                PlayerRole = "marshal"
            };

            try
            {
                var baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
                var configPath = Path.GetFullPath(Path.Combine(
                    baseDirectory,
                    "..",
                    "..",
                    "Modules",
                    "PersistentWorldMVP",
                    "ModuleData",
                    "persistent-world-config.json"
                ));

                if (File.Exists(configPath))
                {
                    var json = File.ReadAllText(configPath);
                    var fileConfig = JsonConvert.DeserializeObject<PersistentWorldClientConfig>(json);
                    if (fileConfig != null)
                    {
                        if (!string.IsNullOrWhiteSpace(fileConfig.ServerBaseUrl))
                        {
                            config.ServerBaseUrl = fileConfig.ServerBaseUrl.Trim();
                        }

                        if (!string.IsNullOrWhiteSpace(fileConfig.DisplayName))
                        {
                            config.DisplayName = fileConfig.DisplayName.Trim();
                        }

                        if (!string.IsNullOrWhiteSpace(fileConfig.PlayerKey))
                        {
                            config.PlayerKey = fileConfig.PlayerKey.Trim();
                        }

                        if (!string.IsNullOrWhiteSpace(fileConfig.LordName))
                        {
                            config.LordName = fileConfig.LordName.Trim();
                        }

                        if (!string.IsNullOrWhiteSpace(fileConfig.ClanName))
                        {
                            config.ClanName = fileConfig.ClanName.Trim();
                        }

                        if (!string.IsNullOrWhiteSpace(fileConfig.Culture))
                        {
                            config.Culture = fileConfig.Culture.Trim().ToLowerInvariant();
                        }

                        if (!string.IsNullOrWhiteSpace(fileConfig.CompanyName))
                        {
                            config.CompanyName = fileConfig.CompanyName.Trim();
                        }

                        if (!string.IsNullOrWhiteSpace(fileConfig.PlayerRole))
                        {
                            config.PlayerRole = fileConfig.PlayerRole.Trim().ToLowerInvariant();
                        }
                    }
                }
            }
            catch
            {
                // Fall back to defaults if config loading fails.
            }

            _cached = config;
            return _cached;
        }
    }

    public class PersistentWorldClientConfig
    {
        public string ServerBaseUrl { get; set; }

        public string PlayerKey { get; set; }

        public string DisplayName { get; set; }

        public string LordName { get; set; }

        public string ClanName { get; set; }

        public string Culture { get; set; }

        public string CompanyName { get; set; }

        public string PlayerRole { get; set; }
    }
}
