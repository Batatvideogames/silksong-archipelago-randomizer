using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.Enums;
using Archipelago.MultiClient.Net.Helpers;
using Archipelago.MultiClient.Net.MessageLog.Messages;
using Archipelago.MultiClient.Net.Models;
using Archipelago.MultiClient.Net.Packets;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using static SilksongRandomizer.SaveState;

namespace SilksongRandomizer
{
    public sealed partial class Archipelago
    {
        private LoginSuccessful GetSlotDataAfterLogin(
            ArchipelagoSession sourceSession,
            LoginSuccessful login
        )
        {
            if (login == null)
            {
                throw new FormatException(
                    "The Archipelago server returned an invalid login reply."
                );
            }

            Task<Dictionary<string, object>> request =
                sourceSession.DataStorage.GetSlotDataAsync(login.Slot);
            DateTime deadline = DateTime.UtcNow.AddMilliseconds(
                SlotDataTimeoutMilliseconds
            );
            while (!request.IsCompleted)
            {
                if (!IsCurrentSession(sourceSession))
                {
                    throw new InvalidOperationException(
                        "The Archipelago socket closed while receiving world data."
                    );
                }
                if (DateTime.UtcNow >= deadline)
                {
                    throw new TimeoutException(
                        "Timed out while receiving APWorld data."
                    );
                }

                Thread.Sleep(25);
            }

            Dictionary<string, object> slotData =
                request.GetAwaiter().GetResult();
            if (slotData == null)
            {
                throw new FormatException(
                    "The Archipelago server did not return APWorld data."
                );
            }

            return new LoginSuccessful(
                new ConnectedPacket
                {
                    Team = login.Team,
                    Slot = login.Slot,
                    SlotData = slotData
                }
            );
        }

        private static object GetRequiredSlotData(
            LoginSuccessful login,
            string key
        )
        {
            if (login == null || login.SlotData == null)
            {
                throw new FormatException(
                    "The APWorld connection did not provide slot data."
                );
            }

            if (!login.SlotData.TryGetValue(key, out object value) ||
                value == null)
            {
                throw new FormatException(
                    "APWorld slot data is missing required setting '" +
                    key + "'."
                );
            }

            return value;
        }

        private static string GetRequiredStringSlotData(
            LoginSuccessful login,
            string key
        )
        {
            object value = GetRequiredSlotData(login, key);
            if (!(value is string text))
            {
                throw new FormatException(
                    "APWorld setting '" + key + "' must be text."
                );
            }

            return text;
        }

        private static JObject GetRequiredObjectSlotData(
            LoginSuccessful login,
            string key
        )
        {
            object value = GetRequiredSlotData(login, key);
            if (!(value is JObject objectValue))
            {
                throw new FormatException(
                    "APWorld setting '" + key + "' must be an object."
                );
            }

            return objectValue;
        }

        private static string GetWorldVersion(LoginSuccessful login)
        {
            return GetRequiredStringSlotData(login, "world_version");
        }

        private static string GetGoal(LoginSuccessful login)
        {
            return GetRequiredStringSlotData(login, "goal");
        }

        private static string GetContentScope(LoginSuccessful login, string goal)
        {
            if (login?.SlotData != null && login.SlotData.TryGetValue("content_scope", out object value))
            {
                if (value is string scope && (scope == ActOneGoal || scope == ActTwoGoal || scope == ActThreeGoal))
                    return scope;
                throw new FormatException("APWorld content_scope must be act_1, act_2 or act_3.");
            }
            if (goal == ActOneGoal || goal == ActTwoGoal || goal == ActThreeGoal) return goal;
            return goal == CursedEndingGoal ? ActTwoGoal : string.Empty;
        }

        private static string GetSpellingBeePhrase(
            LoginSuccessful login,
            string goal)
        {
            if (login?.SlotData == null ||
                !login.SlotData.TryGetValue(
                    "spelling_bee_phrase",
                    out object value
                ) ||
                value == null)
            {
                return string.Equals(
                        goal,
                        SpellingBeeGoal,
                        StringComparison.Ordinal
                    )
                        ? "ABCDEFGHIJKLMNOPQRSTUVWXYZ"
                        : string.Empty;
            }
            if (!(value is string phrase))
            {
                throw new FormatException(
                    "APWorld setting 'spelling_bee_phrase' must be text."
                );
            }
            return phrase;
        }

        private static IReadOnlyDictionary<string, ItemFlags>
            GetCrestSlotItemFlags(LoginSuccessful login)
        {
            Dictionary<string, ItemFlags> flags =
                new Dictionary<string, ItemFlags>(
                    StringComparer.OrdinalIgnoreCase
                );
            if (login?.SlotData == null ||
                !login.SlotData.TryGetValue(
                    "crest_slot_item_flags",
                    out object value
                ) ||
                value == null)
            {
                return new ReadOnlyDictionary<string, ItemFlags>(flags);
            }
            if (!(value is JObject flagObject))
            {
                throw new FormatException(
                    "APWorld setting 'crest_slot_item_flags' must be an object."
                );
            }

            foreach (JProperty property in flagObject.Properties())
            {
                int rawFlags = property.Value.ToObject<int>();
                string locationName =
                    LocationSet.GetCanonicalLocationName(property.Name);
                if (rawFlags < 0 ||
                    string.IsNullOrWhiteSpace(locationName))
                {
                    throw new FormatException(
                        "APWorld crest slot item flags are invalid."
                    );
                }
                flags[locationName] = (ItemFlags)rawFlags;
            }
            return new ReadOnlyDictionary<string, ItemFlags>(flags);
        }

        private static string GetStartingCrest(LoginSuccessful login)
        {
            return GetRequiredStringSlotData(login, "starting_crest");
        }

        private static string GetStartingLocation(LoginSuccessful login)
        {
            return GetRequiredStringSlotData(login, "starting_location");
        }

        private static bool GetFasterSilkheartAnimation(LoginSuccessful login)
        {
            const string key = "faster_silkheart_animation";
            return login.SlotData.ContainsKey(key) && GetBooleanSlotData(login, key);
        }

        private static bool GetBooleanSlotData(
            LoginSuccessful login,
            string key
        )
        {
            object value = GetRequiredSlotData(login, key);
            if (value is bool boolean)
            {
                return boolean;
            }

            throw new FormatException(
                "APWorld setting '" + key + "' must be true or false."
            );
        }

        private static int GetIntegerSlotData(
            LoginSuccessful login,
            string key,
            int minimum,
            int maximum
        )
        {
            object value = GetRequiredSlotData(login, key);
            if (!(value is long integer) ||
                integer < minimum ||
                integer > maximum)
            {
                throw new FormatException(
                    "APWorld setting '" + key + "' must be between " +
                    minimum + " and " + maximum + " as an integer."
                );
            }

            return (int)integer;
        }

        private static RandomizationMode GetRandomizationModeSlotData(
            LoginSuccessful login,
            string key
        )
        {
            string value = GetRequiredStringSlotData(login, key);
            switch (value)
            {
                case "vanilla":
                    return RandomizationMode.Vanilla;
                case "anywhere":
                    return RandomizationMode.Anywhere;
                case "shuffle":
                    return RandomizationMode.Shuffle;
                default:
                    throw new FormatException(
                        "APWorld setting '" + key + "' has invalid mode '" +
                        value + "'."
                    );
            }
        }

        private static IReadOnlyList<VogAreaHint> GetVogAreaHints(JObject plan)
        {
            if (plan["format"]?.Value<string>() != "area_counts_v1" ||
                !(plan["area_locations"] is JObject areas))
            {
                throw new FormatException("Unsupported Vog area hint format.");
            }
            var result = new List<VogAreaHint>();
            foreach (JProperty area in areas.Properties().OrderBy(p => p.Name, StringComparer.Ordinal))
            {
                if (string.IsNullOrWhiteSpace(area.Name) || !(area.Value is JArray locations) ||
                    locations.Count == 0 || locations.Any(value => value.Type != JTokenType.String ||
                        string.IsNullOrWhiteSpace(value.Value<string>())))
                {
                    throw new FormatException("Invalid Vog area locations.");
                }
                result.Add(new VogAreaHint
                {
                    area = area.Name,
                    locations = locations.Values<string>().Select(LocationSet.GetCanonicalLocationName)
                        .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(name => name, StringComparer.Ordinal).ToList()
                });
            }
            return result;
        }

        private static int GetVogHintPlanInteger(
            LoginSuccessful login,
            string valueName,
            int minimum,
            int maximum
        )
        {
            JObject plan = GetRequiredObjectSlotData(login, "vog_hints");
            JToken rawValue = plan[valueName];
            if (rawValue == null || rawValue.Type == JTokenType.Null)
            {
                throw new FormatException(
                    "APWorld slot data is missing required setting '" +
                    "vog_hints." + valueName + "'."
                );
            }

            if (rawValue.Type != JTokenType.Integer ||
                rawValue.Value<long>() < minimum ||
                rawValue.Value<long>() > maximum)
            {
                throw new FormatException(
                    "APWorld setting 'vog_hints." + valueName +
                    "' must be between " + minimum + " and " + maximum +
                    " as an integer."
                );
            }

            return rawValue.Value<int>();
        }

        private static string GetEnemyRosaryMultiplier(
            LoginSuccessful login
        )
        {
            return GetEnemyDropMultiplier(
                login,
                "enemy_rosary_multiplier",
                "Rosary"
            );
        }

        private static string GetPurchasePriceMode(
            LoginSuccessful login,
            string key
        )
        {
            string value = GetRequiredStringSlotData(login, key);
            if (IsSupportedPurchasePriceMode(value))
            {
                return value;
            }

            throw new FormatException(
                "APWorld setting '" + key +
                "' has invalid price mode '" + value + "'."
            );
        }

        private static IReadOnlyDictionary<string, int>
            GetPurchasePrices(LoginSuccessful login)
        {
            const string key = "purchase_prices";
            Dictionary<string, int> result =
                new Dictionary<string, int>(StringComparer.Ordinal);
            JObject prices = GetRequiredObjectSlotData(login, key);

            foreach (JProperty property in prices.Properties())
            {
                string priceKey = property.Name ?? string.Empty;
                if (!IsSupportedPurchasePriceKey(priceKey) ||
                    property.Value.Type != JTokenType.Integer ||
                    property.Value.Value<long>() < 0 ||
                    property.Value.Value<long>() > 2000)
                {
                    throw new FormatException(
                        "APWorld purchase price '" + priceKey +
                        "' has invalid value '" + property.Value + "'."
                    );
                }

                result.Add(priceKey, property.Value.Value<int>());
            }

            return new ReadOnlyDictionary<string, int>(result);
        }

        private static string GetEnemyShardMultiplier(
            LoginSuccessful login
        )
        {
            return GetEnemyDropMultiplier(
                login,
                "enemy_shard_multiplier",
                "Shell Shard"
            );
        }

        private static string GetEnemyDropMultiplier(
            LoginSuccessful login,
            string key,
            string displayName
        )
        {
            string value = GetRequiredStringSlotData(login, key);
            if (IsSupportedEnemyDropMultiplier(value))
            {
                return value;
            }

            throw new FormatException(
                "APWorld " + displayName + " setting '" + key +
                "' has invalid value '" +
                value + "'."
            );
        }

        private static string GetBellwayAccess(
            LoginSuccessful login
        )
        {
            return GetBooleanSlotData(login, "bellways_require_bell_beast")
                ? BellwayAccessBellBeastRequired
                : BellwayAccessRandomizedStations;
        }

        private static string GetTrailsEndRequirement(
            LoginSuccessful login
        )
        {
            const string key = "trails_end_requirement";
            string value = GetRequiredStringSlotData(login, key);
            if (IsSupportedTrailsEndRequirement(value))
            {
                return value;
            }

            throw new FormatException(
                "APWorld setting '" + key + "' has invalid value '" +
                value + "'."
            );
        }

        internal static bool IsSupportedBellwayAccess(
            string value
        )
        {
            return string.Equals(
                       value,
                       BellwayAccessBellBeastRequired,
                       StringComparison.Ordinal
                   ) ||
                   string.Equals(
                       value,
                       BellwayAccessRandomizedStations,
                       StringComparison.Ordinal
                   );
        }

        internal static bool IsSupportedTrailsEndRequirement(
            string value
        )
        {
            return string.Equals(
                       value,
                       TrailsEndRequirementShakraStock,
                       StringComparison.Ordinal
                   ) ||
                   string.Equals(
                       value,
                       TrailsEndRequirementOwnedMaps,
                       StringComparison.Ordinal
                   );
        }

        internal static bool IsSupportedEnemyRosaryMultiplier(
            string value
        )
        {
            return IsSupportedEnemyDropMultiplier(value);
        }

        internal static bool IsSupportedEnemyShardMultiplier(
            string value
        )
        {
            return IsSupportedEnemyDropMultiplier(value);
        }

        internal static bool IsSupportedPurchasePriceMode(string value)
        {
            return string.Equals(
                       value,
                       PriceModeVanilla,
                       StringComparison.Ordinal
                   ) ||
                   string.Equals(
                       value,
                       PriceModeFree,
                       StringComparison.Ordinal
                   ) ||
                   string.Equals(
                       value,
                       PriceModeShuffle,
                       StringComparison.Ordinal
                   ) ||
                   string.Equals(
                       value,
                       PriceModeCheap,
                       StringComparison.Ordinal
                   ) ||
                   string.Equals(
                       value,
                       PriceModeExpensive,
                       StringComparison.Ordinal
                   );
        }

        private static bool IsSupportedPurchasePriceKey(string value)
        {
            return !string.IsNullOrWhiteSpace(value) &&
                   (
                       value.StartsWith("shop:", StringComparison.Ordinal) ||
                       value.StartsWith("ventrica:", StringComparison.Ordinal) ||
                       value.StartsWith("bench:", StringComparison.Ordinal) ||
                       value.StartsWith("map-machine:", StringComparison.Ordinal) ||
                       value.StartsWith("misc:", StringComparison.Ordinal) ||
                       value.StartsWith(
                           "bellway:",
                           StringComparison.Ordinal
                       ) ||
                       value.StartsWith(
                           "upgrade:plinney:",
                           StringComparison.Ordinal
                       ) ||
                       value.StartsWith(
                           "donation:",
                           StringComparison.Ordinal
                       ) ||
                       string.Equals(
                           value,
                           "vog:area",
                           StringComparison.Ordinal
                       )
                   );
        }

        private static bool IsSupportedEnemyDropMultiplier(
            string value
        )
        {
            return string.Equals(
                       value,
                       RosaryMultiplierVanilla,
                       StringComparison.Ordinal
                   ) ||
                   string.Equals(
                       value,
                       RosaryMultiplierOneAndHalf,
                       StringComparison.Ordinal
                   ) ||
                   string.Equals(
                       value,
                       RosaryMultiplierDouble,
                       StringComparison.Ordinal
                   ) ||
                   string.Equals(
                       value,
                       RosaryMultiplierTriple,
                       StringComparison.Ordinal
                   ) ||
                   string.Equals(
                       value,
                       RosaryMultiplierQuintuple,
                       StringComparison.Ordinal
                   ) ||
                   string.Equals(
                       value,
                       RosaryMultiplierTenfold,
                       StringComparison.Ordinal
                   );
        }

        internal static bool IsSupportedGoal(string goal)
        {
            return string.Equals(goal, ActOneGoal, StringComparison.Ordinal) ||
                   string.Equals(goal, ActTwoGoal, StringComparison.Ordinal) ||
                   string.Equals(goal, ActThreeGoal, StringComparison.Ordinal) ||
                   string.Equals(
                       goal,
                       CursedEndingGoal,
                       StringComparison.Ordinal
                   ) ||
                   string.Equals(
                       goal,
                       FleaHuntGoal,
                       StringComparison.Ordinal
                   ) ||
                   string.Equals(goal, SpellingBeeGoal, StringComparison.Ordinal);
        }

        internal static bool IsSupportedFleaHuntGoalCount(int count)
        {
            return count >= MinimumFleaHuntGoalCount &&
                   count <= MaximumFleaHuntGoalCount;
        }

        internal static bool IsSupportedStartingLocation(string value)
        {
            return value == StartingLocationVanilla ||
                StartingLocationManager.TryGetStart(value, out _, out _, out _, out _);
        }

        internal static bool IsSupportedWorldVersion(string worldVersion)
        {
            return string.Equals(
                worldVersion,
                RandomizerPlugin.PluginVersion,
                StringComparison.Ordinal
            );
        }

        internal static string GetWorldVersionMismatchMessage(string worldVersion)
        {
            if (string.IsNullOrWhiteSpace(worldVersion))
            {
                return "This seed does not report its APWorld version, so it cannot be checked against " +
                       "Silksong Randomizer " + RandomizerPlugin.PluginVersion +
                       ". Ask the host which version was used to generate this seed." + VersionHelpSuffix;
            }

            string installInstruction = "Install Silksong Randomizer version " + worldVersion;
            if (Version.TryParse(worldVersion, out Version requiredVersion) &&
                Version.TryParse(RandomizerPlugin.PluginVersion, out Version installedVersion))
            {
                if (requiredVersion > installedVersion)
                {
                    installInstruction = "Upgrade your mod to version " + worldVersion;
                }
                else if (requiredVersion < installedVersion)
                {
                    installInstruction = "Downgrade your mod to version " + worldVersion;
                }
            }

            return "This seed was generated with APWorld " + worldVersion +
                   ", but you have Silksong Randomizer " + RandomizerPlugin.PluginVersion +
                   " installed. " + installInstruction + " to play this seed, or generate a new seed " +
                   "with the APWorld that matches your installed mod." + VersionHelpSuffix;
        }
    }
}
