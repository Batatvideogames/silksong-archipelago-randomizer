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
        public bool IsLocationEnabled(string locationName)
        {
            string canonicalName =
                LocationSet.GetCanonicalLocationName(locationName);
            if (string.Equals(
                    canonicalName,
                    Archipelago.GoalLocationName,
                    StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (ScroungeRelicTurnInManifest.IsTurnInLocation(
                    canonicalName
                ) ||
                CardiniusCylinderTurnInManifest.IsTurnInLocation(
                    canonicalName
                ))
            {
                return individualRelicTurnIns;
            }

            if (Patches.FleaPatches.IsNamedNpcFleaLocation(canonicalName))
            {
                return IsLocationInSeed(canonicalName);
            }

            if (automaticCompass &&
                string.Equals(
                    canonicalName,
                    "Compass",
                    StringComparison.OrdinalIgnoreCase))
            {
                // Automatic Compass makes its source an AP check even with tools left vanilla
                return true;
            }

            Location[] currentLocations = locations?.Locations;
            if (!ReferenceEquals(enabledLocationSource, currentLocations))
            {
                enabledLocationSource = currentLocations;
                enabledLocations = currentLocations?
                    .GroupBy(location => location.Name, StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
            }
            Location location = null;
            if (canonicalName != null)
                enabledLocations?.TryGetValue(canonicalName, out location);
            return location == null || IsRandomized(location.Type);
        }

        public bool IsLocationChecked(string locationName)
        {
            return !string.IsNullOrWhiteSpace(locationName) &&
                   checkedLocations.Contains(
                       LocationSet.GetCanonicalLocationName(locationName)
                   );
        }

        public void SetRoomLocationNames(
            IEnumerable<string> locationNames
        )
        {
            roomLocationNames = new HashSet<string>(
                (locationNames ?? Enumerable.Empty<string>())
                    .Select(LocationSet.GetCanonicalLocationName)
                    .Where(name => !string.IsNullOrWhiteSpace(name)),
                StringComparer.OrdinalIgnoreCase
            );
        }

        public void SetRandomizedItemMarkerLocations(
            IEnumerable<KeyValuePair<string, string>> locations
        )
        {
            randomizedItemMarkerLocationLookup = (
                locations ?? Enumerable.Empty<
                    KeyValuePair<string, string>>()
            )
                .Where(entry =>
                    !string.IsNullOrWhiteSpace(entry.Key) &&
                    !string.IsNullOrWhiteSpace(entry.Value))
                .GroupBy(
                    entry => ItemSet.GetCanonicalItemName(entry.Key),
                    StringComparer.OrdinalIgnoreCase
                )
                .ToDictionary(
                    group => group.Key,
                    group => LocationSet.GetCanonicalLocationName(
                        group.Last().Value
                    ),
                    StringComparer.OrdinalIgnoreCase
                );
            randomizedItemMarkerLocations =
                randomizedItemMarkerLocationLookup
                    .OrderBy(entry => entry.Key, StringComparer.Ordinal)
                    .Select(entry => new ItemMarkerLocationData(
                        entry.Key,
                        entry.Value
                    ))
                    .ToList();
        }

        public bool TryGetRandomizedItemMarkerLocation(
            string itemName,
            out string locationName
        )
        {
            locationName = string.Empty;
            return randomizedItemMarkerLocationLookup != null &&
                randomizedItemMarkerLocationLookup.TryGetValue(
                    ItemSet.GetCanonicalItemName(itemName),
                    out locationName
                ) &&
                !string.IsNullOrWhiteSpace(locationName);
        }

        public void SetCrestSlotItemFlags(
            IEnumerable<KeyValuePair<string, ItemFlags>> flags)
        {
            crestSlotItemFlagLookup = (
                flags ?? Enumerable.Empty<
                    KeyValuePair<string, ItemFlags>>()
            )
                .Where(entry =>
                    !string.IsNullOrWhiteSpace(entry.Key) &&
                    (int)entry.Value >= 0)
                .GroupBy(
                    entry => LocationSet.GetCanonicalLocationName(
                        entry.Key
                    ),
                    StringComparer.OrdinalIgnoreCase
                )
                .Where(group =>
                    !string.IsNullOrWhiteSpace(group.Key))
                .ToDictionary(
                    group => group.Key,
                    group => group.Last().Value,
                    StringComparer.OrdinalIgnoreCase
                );
            crestSlotItemFlags = crestSlotItemFlagLookup
                .OrderBy(entry => entry.Key, StringComparer.Ordinal)
                .Select(entry => new CrestSlotItemFlagData(
                    entry.Key,
                    entry.Value
                ))
                .ToList();
        }

        public bool TryGetCrestSlotItemFlags(
            string locationName,
            out ItemFlags flags)
        {
            flags = ItemFlags.None;
            return crestSlotItemFlagLookup != null &&
                crestSlotItemFlagLookup.TryGetValue(
                    LocationSet.GetCanonicalLocationName(locationName),
                    out flags
                );
        }

        public bool IsLocationInSeed(string locationName)
        {
            string canonicalName =
                LocationSet.GetCanonicalLocationName(locationName);
            if (string.IsNullOrWhiteSpace(canonicalName))
            {
                return false;
            }

            if (string.Equals(
                    canonicalName,
                    Archipelago.GoalLocationName,
                    StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (roomLocationNames != null &&
                roomLocationNames.Count > 0)
            {
                return roomLocationNames.Contains(canonicalName);
            }

            // Without the saved room checks, ask the connected server
            // Don't show a check that this seed may have left vanilla
            Archipelago archipelago = Archipelago.Instance;
            return archipelago != null &&
                   archipelago.Connected &&
                   archipelago.IsLocationInRoom(canonicalName);
        }

        public void CheckLocation(string locationName)
        {
            string canonicalName =
                LocationSet.GetCanonicalLocationName(locationName);
            if (string.IsNullOrWhiteSpace(canonicalName))
            {
                return;
            }

            if (!IsLocationEnabled(canonicalName) ||
                !checkedLocations.Add(canonicalName))
            {
                return;
            }

            if (string.Equals(canonicalName, Archipelago.GoalLocationName, StringComparison.OrdinalIgnoreCase))
            {
                goalCompleted = true;
            }

            Archipelago archipelago = Archipelago.Instance;
            if (archipelago != null)
            {
                archipelago.UnlockLocation(canonicalName);
            }

            if (archipelago == null || !archipelago.Connected)
            {
                RandomizerPlugin.Instance?.RequestDisconnectSave();
            }
        }
    }
}
