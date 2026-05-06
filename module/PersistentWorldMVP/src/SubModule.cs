using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using PersistentWorldMVP.Behaviors;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace PersistentWorldMVP
{
    public class SubModule : MBSubModuleBase
    {
        private const string PersistentWorldOptionId = "PersistentWorldMVP.Start";
        private bool _didRegisterInitialOption;

        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();
        }

        protected override void OnBeforeInitialModuleScreenSetAsRoot()
        {
            base.OnBeforeInitialModuleScreenSetAsRoot();
            TryRegisterInitialStateOption();
        }

        protected override void OnGameStart(Game game, IGameStarter gameStarterObject)
        {
            base.OnGameStart(game, gameStarterObject);

            if (game.GameType is Campaign && gameStarterObject is CampaignGameStarter campaignGameStarter)
            {
                campaignGameStarter.AddBehavior(new PersistentWorldBehavior());
            }
        }

        private void TryRegisterInitialStateOption()
        {
            if (_didRegisterInitialOption)
            {
                return;
            }

            try
            {
                var moduleType = typeof(TaleWorlds.MountAndBlade.Module);
                var currentModuleProperty = moduleType.GetProperty("CurrentModule", BindingFlags.Public | BindingFlags.Static);
                var currentModule = currentModuleProperty?.GetValue(null, null);
                if (currentModule == null)
                {
                    return;
                }

                var getInitialStateOptions = moduleType.GetMethod("GetInitialStateOptions", BindingFlags.Public | BindingFlags.Instance);
                if (getInitialStateOptions?.Invoke(currentModule, null) is IEnumerable options)
                {
                    foreach (var option in options)
                    {
                        var existingId = option.GetType().GetProperty("Id")?.GetValue(option, null) as string;
                        if (string.Equals(existingId, PersistentWorldOptionId, StringComparison.Ordinal))
                        {
                            _didRegisterInitialOption = true;
                            return;
                        }
                    }
                }

                var mountAndBladeAssembly = moduleType.Assembly;
                var initialStateOptionType = mountAndBladeAssembly.GetType("TaleWorlds.MountAndBlade.InitialStateOption");
                var delegateType = mountAndBladeAssembly.GetType("TaleWorlds.MountAndBlade.OnInitialMenuOptionInvokedDelegate");
                if (initialStateOptionType == null || delegateType == null)
                {
                    return;
                }

                var invokeMethod = delegateType.GetMethod("Invoke");
                var handlerName = invokeMethod != null && invokeMethod.GetParameters().Length == 0
                    ? nameof(OnPersistentWorldSelected)
                    : nameof(OnPersistentWorldSelectedWithArgument);
                var handlerMethod = GetType().GetMethod(handlerName, BindingFlags.Instance | BindingFlags.NonPublic);
                if (handlerMethod == null)
                {
                    return;
                }

                var actionDelegate = Delegate.CreateDelegate(delegateType, this, handlerMethod);
                var initialStateOption = Activator.CreateInstance(initialStateOptionType);
                if (initialStateOption == null)
                {
                    return;
                }

                SetProperty(initialStateOption, "Id", PersistentWorldOptionId);
                SetProperty(initialStateOption, "Name", "Persistent World");
                SetProperty(initialStateOption, "OrderIndex", 95);
                SetProperty(initialStateOption, "IsHidden", false);
                SetProperty(initialStateOption, "EnabledHint", null);
                SetProperty(initialStateOption, "IsDisabledAndReason", null);

                var actionProperty = initialStateOptionType.GetProperty("Action", BindingFlags.Public | BindingFlags.Instance | BindingFlags.NonPublic);
                actionProperty?.SetValue(initialStateOption, actionDelegate, null);

                var addInitialStateOption = moduleType.GetMethod("AddInitialStateOption", BindingFlags.Public | BindingFlags.Instance);
                addInitialStateOption?.Invoke(currentModule, new[] { initialStateOption });
                _didRegisterInitialOption = true;
                Log("Registered Persistent World option in main menu.");
            }
            catch (Exception exception)
            {
                Log("Failed to register main menu option: " + exception);
            }
        }

        private void OnPersistentWorldSelected()
        {
            StartPersistentWorldCampaign();
        }

        private void OnPersistentWorldSelectedWithArgument(object _)
        {
            StartPersistentWorldCampaign();
        }

        private void StartPersistentWorldCampaign()
        {
            try
            {
                var moduleType = typeof(TaleWorlds.MountAndBlade.Module);
                var currentModuleProperty = moduleType.GetProperty("CurrentModule", BindingFlags.Public | BindingFlags.Static);
                var currentModule = currentModuleProperty?.GetValue(null, null);
                if (currentModule == null)
                {
                    return;
                }

                var executeInitialStateOptionWithId = moduleType.GetMethod("ExecuteInitialStateOptionWithId", BindingFlags.Public | BindingFlags.Instance);
                var getInitialStateOptions = moduleType.GetMethod("GetInitialStateOptions", BindingFlags.Public | BindingFlags.Instance);

                var initialStateOptionsObject = getInitialStateOptions != null
                    ? getInitialStateOptions.Invoke(currentModule, null)
                    : null;
                var options = initialStateOptionsObject as IEnumerable;
                if (executeInitialStateOptionWithId == null || options == null)
                {
                    Log("Could not access initial state options.");
                    return;
                }

                string[] preferredTerms =
                {
                    "sandbox",
                    "campaign",
                    "story",
                    "singleplayer"
                };

                string fallbackId = null;
                foreach (var option in options)
                {
                    var optionType = option.GetType();
                    var optionId = optionType.GetProperty("Id")?.GetValue(option, null) as string;
                    if (string.IsNullOrEmpty(optionId) || string.Equals(optionId, PersistentWorldOptionId, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    if (fallbackId == null)
                    {
                        fallbackId = optionId;
                    }

                    var nameObject = optionType.GetProperty("NameTextObject")?.GetValue(option, null);
                    var optionName = nameObject?.ToString() ?? optionType.GetProperty("Name")?.GetValue(option, null)?.ToString() ?? string.Empty;
                    var haystack = (optionId + " " + optionName).ToLowerInvariant();
                    if (preferredTerms.Any(term => haystack.Contains(term)))
                    {
                        Log("Launching initial state option: " + optionId + " (" + optionName + ")");
                        executeInitialStateOptionWithId.Invoke(currentModule, new object[] { optionId });
                        return;
                    }
                }

                if (!string.IsNullOrEmpty(fallbackId))
                {
                    Log("Launching fallback initial state option: " + fallbackId);
                    executeInitialStateOptionWithId.Invoke(currentModule, new object[] { fallbackId });
                }
            }
            catch (Exception exception)
            {
                Log("Failed to start Persistent World campaign: " + exception);
            }
        }

        private static void SetProperty(object target, string propertyName, object value)
        {
            var property = target.GetType().GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.NonPublic);
            if (property == null || !property.CanWrite)
            {
                return;
            }

            if (value == null)
            {
                property.SetValue(target, null, null);
                return;
            }

            var propertyType = property.PropertyType;
            if (propertyType.IsAssignableFrom(value.GetType()))
            {
                property.SetValue(target, value, null);
                return;
            }

            try
            {
                var convertedValue = Convert.ChangeType(value, propertyType);
                property.SetValue(target, convertedValue, null);
            }
            catch
            {
                // Ignore incompatible optional properties.
            }
        }

        private static void Log(string message)
        {
            try
            {
                var logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "persistent-world.log");
                File.AppendAllText(logPath, "[" + DateTime.Now.ToString("s") + "] " + message + Environment.NewLine);
            }
            catch
            {
            }
        }
    }
}
