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
        [System.Serializable]
        public class HintData
        {
            public string locationName;
            public string user;
            public int receivingPlayer;
            public string item;
            public string game;
            public ItemFlags flags;
            public bool official;
            public bool found;
        }

        internal bool CacheHint(HintData hint)
        {
            if (hint == null ||
                string.IsNullOrWhiteSpace(hint.locationName))
            {
                return false;
            }

            string canonicalLocationName =
                LocationSet.GetCanonicalLocationName(hint.locationName);
            if (receivedHints == null)
            {
                receivedHints = new List<HintData>();
            }

            HintData existingHint = receivedHints.FirstOrDefault(candidate =>
                candidate != null &&
                string.Equals(
                    candidate.locationName,
                    canonicalLocationName,
                    StringComparison.OrdinalIgnoreCase
                ));
            if (existingHint != null)
            {
                if (!hint.official)
                {
                    if (string.IsNullOrEmpty(existingHint.game) && !string.IsNullOrEmpty(hint.game))
                    {
                        existingHint.game = hint.game;
                        return true;
                    }
                    return false;
                }

                bool found = existingHint.found || hint.found;
                bool changed = !existingHint.official ||
                               existingHint.receivingPlayer != hint.receivingPlayer ||
                               existingHint.found != found ||
                               !string.Equals(
                                   existingHint.user,
                                   hint.user,
                                   StringComparison.Ordinal
                               ) ||
                               !string.Equals(
                                   existingHint.item,
                                   hint.item,
                                   StringComparison.Ordinal
                               ) ||
                               existingHint.flags != hint.flags;
                existingHint.user = hint.user;
                existingHint.receivingPlayer = hint.receivingPlayer;
                existingHint.item = hint.item;
                existingHint.game = hint.game;
                existingHint.flags = hint.flags;
                existingHint.official = true;
                existingHint.found = found;
                return changed;
            }

            hint.locationName = canonicalLocationName;
            receivedHints.Add(hint);
            return true;
        }

        internal IReadOnlyList<string> BuildHintJournalEntries()
        {
            List<HintData> officialHints = (receivedHints ??
                    new List<HintData>())
                .Where(hint =>
                    hint != null &&
                    hint.official &&
                    !string.IsNullOrWhiteSpace(hint.locationName) &&
                    !string.IsNullOrWhiteSpace(hint.item))
                .ToList();
            HashSet<string> addedOfficialLocations = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase
            );
            HashSet<string> addedEntries = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase
            );
            List<string> entries = new List<string>(GetVogAreaReports());

            foreach (HintData hint in officialHints)
            {
                if (!addedOfficialLocations.Add(hint.locationName))
                {
                    continue;
                }

                if (IsHintFound(hint))
                {
                    continue;
                }

                string text = FormatOfficialJournalEntry(hint);
                if (addedEntries.Add(text))
                {
                    entries.Add(text);
                }
            }

            return entries;
        }

        private static string FormatOfficialHint(HintData hint)
        {
            string recipient = string.IsNullOrWhiteSpace(hint.user)
                ? "Unknown player"
                : hint.user;
            return hint.locationName + " contains " + hint.item +
                   " for " + recipient + ".";
        }

        private bool IsHintFound(HintData hint)
        {
            return hint.found || IsLocationChecked(hint.locationName);
        }

        private static string FormatOfficialJournalEntry(HintData hint)
        {
            return "Unfound: " + FormatOfficialHint(hint);
        }

        public bool GetHint(
            string locationName,
            out string user,
            out string item,
            out ItemFlags flags,
            bool allowNetworkRequest = true)
        {
            user = null;
            item = null;
            flags = ItemFlags.None;

            if (string.IsNullOrWhiteSpace(locationName))
            {
                return false;
            }
            string canonicalLocationName =
                LocationSet.GetCanonicalLocationName(locationName);

            if (receivedHints == null)
            {
                receivedHints = new List<HintData>();
            }

            HintData hint = receivedHints.FirstOrDefault(x =>
                string.Equals(
                    x.locationName,
                    canonicalLocationName,
                    StringComparison.OrdinalIgnoreCase
                ));

            if (hint == null &&
                allowNetworkRequest &&
                Archipelago.Instance != null &&
                Archipelago.Instance.Connected)
            {
                hint = Archipelago.Instance.GetHint(canonicalLocationName);

                if (hint != null)
                {
                    CacheHint(hint);
                }
            }

            if (hint == null)
            {
                return false;
            }

            user = hint.user;
            item = hint.item;
            flags = hint.flags;
            return true;
        }
    }
}
