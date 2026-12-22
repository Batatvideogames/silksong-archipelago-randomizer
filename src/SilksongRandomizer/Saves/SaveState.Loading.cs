using Archipelago.MultiClient.Net.Enums;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Xml.Serialization;

namespace SilksongRandomizer
{
    public partial class SaveState
    {
        internal void PrimeMapLogicPayloadCompression()
        {
            _ = MapLogicPayloadGzip;
        }

        private static string CompressMapLogicPayload(string payload)
        {
            if (string.IsNullOrEmpty(payload))
            {
                return string.Empty;
            }

            byte[] input = Encoding.UTF8.GetBytes(payload);
            using (MemoryStream output = new MemoryStream())
            {
                using (GZipStream gzip = new GZipStream(
                    output,
                    CompressionLevel.Fastest,
                    true
                ))
                {
                    gzip.Write(input, 0, input.Length);
                }
                return Convert.ToBase64String(output.ToArray());
            }
        }

        private static string DecompressMapLogicPayload(string payload)
        {
            if (string.IsNullOrEmpty(payload))
            {
                return string.Empty;
            }

            byte[] input = Convert.FromBase64String(payload);
            using (MemoryStream source = new MemoryStream(input))
            using (GZipStream gzip = new GZipStream(
                source,
                CompressionMode.Decompress
            ))
            using (MemoryStream output = new MemoryStream())
            {
                gzip.CopyTo(output);
                return Encoding.UTF8.GetString(output.ToArray());
            }
        }

        internal void RequireExplicitSchemaVersion()
        {
            if (!schemaVersionWasDeserialized)
            {
                throw new InvalidDataException(
                    "Save metadata is missing the required schemaVersion " +
                    "element."
                );
            }
        }

        public void InitializeAfterLoad()
        {
            if (schemaVersion != CurrentSchemaVersion)
            {
                throw new InvalidDataException(
                    "Save metadata schema " + schemaVersion +
                    " does not match the required schema " +
                    CurrentSchemaVersion + "."
                );
            }
            if (randomizeNeedleUpgrades &&
                needleUpgradeRandomization == RandomizationMode.Vanilla &&
                paleOilRandomization == RandomizationMode.Vanilla)
            {
                needleUpgradeRandomization = RandomizationMode.Anywhere;
                paleOilRandomization = RandomizationMode.Anywhere;
            }

            roomSeed = roomSeed ?? string.Empty;
            bossSoulsJson = BossSoulState.NormalizeConfiguration(bossSoulsJson);
            npcSoulsJson = NpcSoulState.NormalizeConfiguration(npcSoulsJson);
            enemySoulsJson = EnemySoulState.NormalizeConfiguration(enemySoulsJson);
            progressionShuffle = progressionShuffle ?? new ProgressionShuffleState();
            if (!string.IsNullOrEmpty(progressionShuffle.assignmentJson))
                progressionShuffle.BindConfiguration(progressionShuffle.assignmentJson,
                    roomSeed + ":" + team + ":" + slot);
            slotName = slotName ?? string.Empty;
            worldVersion = worldVersion ?? string.Empty;
            goal = goal ?? string.Empty;
            spellingBeePhrase = spellingBeePhrase ?? string.Empty;
            if (string.Equals(
                    goal,
                    Archipelago.SpellingBeeGoal,
                    StringComparison.Ordinal
                ) && string.IsNullOrWhiteSpace(spellingBeePhrase))
            {
                spellingBeePhrase = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            }
            mapLogicPayloadJson = mapLogicPayloadJson ?? string.Empty;
            PrimeMapLogicPayloadCompression();
            MapLogicEvaluator.PreparePayload(this);
            if (!Archipelago.IsSupportedFleaHuntGoalCount(
                    fleaHuntGoalCount
                ))
            {
                fleaHuntGoalCount =
                    Archipelago.DefaultFleaHuntGoalCount;
            }
            startingCrest = startingCrest ?? string.Empty;
            startingLocation = startingLocation ?? string.Empty;
            SteelSoulSettings.Validate(gameMode, steelSoulSites);
            preferredF4Hub = FastTravelUtil.NormalizePreferredHubKey(
                preferredF4Hub
            );
            if (!Archipelago.IsSupportedBellwayAccess(bellwayAccess))
            {
                bellwayAccess =
                    Archipelago.BellwayAccessBellBeastRequired;
            }
            if (!Archipelago.IsSupportedTrailsEndRequirement(
                    trailsEndRequirement
                ))
            {
                trailsEndRequirement =
                    Archipelago.TrailsEndRequirementShakraStock;
            }
            if (!Archipelago.IsSupportedEnemyRosaryMultiplier(
                    enemyRosaryMultiplier
                ))
            {
                enemyRosaryMultiplier =
                    Archipelago.RosaryMultiplierVanilla;
            }
            if (!Archipelago.IsSupportedEnemyShardMultiplier(
                    enemyShardMultiplier
                ))
            {
                enemyShardMultiplier =
                    Archipelago.RosaryMultiplierVanilla;
            }
            normalShopPrices = NormalizePurchasePriceMode(
                normalShopPrices
            );
            bellwayPrices = NormalizePurchasePriceMode(bellwayPrices);
            ventricaPrices = NormalizePurchasePriceMode(ventricaPrices);
            benchPrices = NormalizePurchasePriceMode(benchPrices);
            miscellaneousPrices = NormalizePurchasePriceMode(miscellaneousPrices);
            mapPrices = NormalizePurchasePriceMode(mapPrices);
            pinPrices = NormalizePurchasePriceMode(pinPrices);
            upgradePrices = NormalizePurchasePriceMode(upgradePrices);
            donationPrices = NormalizePurchasePriceMode(donationPrices);
            vogHintPrices = NormalizePurchasePriceMode(vogHintPrices);
            SetPurchasePrices(
                (purchasePrices ?? new List<PurchasePriceData>())
                    .Where(entry => entry != null)
                    .GroupBy(
                        entry => entry.key ?? string.Empty,
                        StringComparer.Ordinal
                    )
                    .Where(group =>
                        !string.IsNullOrWhiteSpace(group.Key))
                    .ToDictionary(
                        group => group.Key,
                        group => Math.Max(0, group.Last().price),
                        StringComparer.Ordinal
                    )
            );
            SetRandomizedItemMarkerLocations(
                (randomizedItemMarkerLocations ??
                    new List<ItemMarkerLocationData>())
                    .Where(entry => entry != null)
                    .Select(entry => new KeyValuePair<string, string>(
                        entry.itemName,
                        entry.locationName
                    ))
            );
            SetCrestSlotItemFlags(
                (crestSlotItemFlags ??
                    new List<CrestSlotItemFlagData>())
                    .Where(entry => entry != null)
                    .Select(entry =>
                        new KeyValuePair<string, ItemFlags>(
                            entry.locationName,
                            (ItemFlags)entry.flags
                        ))
            );
            vogHintHistoryReadIndex = Math.Max(0, vogHintHistoryReadIndex);
            receivedItems = new HashSet<string>(
                (receivedItems ?? new HashSet<string>())
                    .Select(ItemSet.GetCanonicalItemName),
                StringComparer.OrdinalIgnoreCase
            );
            receivedItemHistory = (
                receivedItemHistory ?? new List<string>()
            ).Select(itemName =>
                string.IsNullOrWhiteSpace(itemName)
                    ? string.Empty
                    : ItemSet.GetCanonicalItemName(itemName)
            ).ToList();
            silkHeartLevel = Math.Max(
                0,
                Math.Min(3, silkHeartLevel)
            );
            druidsEyeLevel = Math.Max(0, Math.Min(2, druidsEyeLevel));
            clawMirrorLevel = Math.Max(
                0,
                Math.Min(2, clawMirrorLevel)
            );
            curveclawLevel = Math.Max(
                0,
                Math.Min(2, curveclawLevel)
            );
            swiftStepLevel = Math.Max(0, Math.Min(splitDashAndSprint && directionalSwiftStep ? 3 : 2, swiftStepLevel));
            needleUpgradeLevel = Math.Max(
                0,
                Math.Min(4, needleUpgradeLevel)
            );
            selectedNeedleUpgradeLevel = Math.Max(-1, Math.Min(4, selectedNeedleUpgradeLevel));
            selectedCurveclawLevel = Math.Max(-1, Math.Min(2, selectedCurveclawLevel));
            selectedCloakMode = Math.Max(-1, Math.Min(3, selectedCloakMode));
            if (splitDashAndSprint)
            {
                if (swiftStepLevel >= 1)
                {
                    canSprint = true;
                }
                if (swiftStepLevel >= 2)
                {
                    canDash = true;
                }
            }
            checkedLocations = new HashSet<string>(
                (checkedLocations ?? new HashSet<string>())
                    .Select(LocationSet.GetCanonicalLocationName),
                StringComparer.OrdinalIgnoreCase
            );
            roomLocationNames = new HashSet<string>(
                (roomLocationNames ?? new HashSet<string>())
                    .Select(LocationSet.GetCanonicalLocationName)
                    .Where(name => !string.IsNullOrWhiteSpace(name)),
                StringComparer.OrdinalIgnoreCase
            );
            receivedHints = receivedHints ?? new List<HintData>();
            foreach (HintData hint in receivedHints.Where(hint => hint != null))
            {
                hint.locationName =
                    LocationSet.GetCanonicalLocationName(hint.locationName);
                if (hint.game == "Hollow Knight: Silksong")
                    hint.item = ItemSet.GetCanonicalItemName(hint.item);
            }
            items = new ItemSet();
            locations = new LocationSet();
        }
    }
}
