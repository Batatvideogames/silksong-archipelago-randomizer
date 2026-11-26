using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace SilksongRandomizer
{
    internal static class EnemySoulState
    {
        internal static readonly JArray Catalogue = Load();
        internal static readonly string[] Names = Catalogue.Where(row => (bool?)row["journal_only"] != true)
            .Select(row => (string)row["name"]).ToArray();
        private static readonly Dictionary<string, string> Records = Catalogue
            .ToDictionary(row => (string)row["record"], row => (string)row["name"], StringComparer.Ordinal);
        private static readonly HashSet<string> ScriptedDeaths = new HashSet<string>(
            Catalogue.Where(row => (bool?)row["scripted_death"] == true).Select(row => (string)row["name"]), StringComparer.Ordinal);
        internal static bool HasScriptedDeath(string species) => ScriptedDeaths.Contains(species);
        private static readonly HashSet<string> JournalCredits = new HashSet<string>(
            Catalogue.Where(row => (bool?)row["journal_credit"] == true).Select(row => (string)row["name"]), StringComparer.Ordinal);
        internal static bool HasJournalCredit(string species) => JournalCredits.Contains(species);
        private static readonly HashSet<string> JournalStates = new HashSet<string>(
            Catalogue.SelectMany(row => (row["journal_states"] ?? new JArray()).SelectMany(gate =>
                gate["states"].Values<string>().Select(state => (string)row["name"] + "|" + (string)gate["fsm"] + "|" + state))),
            StringComparer.Ordinal);
        internal static bool IsJournalDeath(string species, string fsm, string state) =>
            JournalStates.Contains(species + "|" + fsm + "|" + state);
        private static string cachedJson;
        private static Dictionary<string, string> cachedItems = new Dictionary<string, string>(StringComparer.Ordinal);

        private static JArray Load()
        {
            using (Stream stream = typeof(EnemySoulState).Assembly.GetManifestResourceStream("SilksongRandomizer.EnemySouls.json"))
            using (var reader = new StreamReader(stream)) return JArray.Parse(reader.ReadToEnd());
        }

        internal static string ItemName(string npc) => "Soul of " + npc;

        internal static string NormalizeConfiguration(string json)
        {
            var values = JToken.Parse(string.IsNullOrEmpty(json) ? "[]" : json) as JArray;
            if (values == null || values.Any(value => value.Type != JTokenType.String))
                throw new FormatException("Enemy Souls must list supported enemy species.");
            string[] names = values.Values<string>().ToArray();
            if (names.Distinct(StringComparer.Ordinal).Count() != names.Length || names.Any(name => !Names.Contains(name)))
                throw new FormatException("This seed needs a different Enemy Souls build.");
            return new JArray(names.OrderBy(name => name, StringComparer.Ordinal)).ToString(Formatting.None);
        }

        internal static bool IsMissing(SaveState state, string npc)
        {
            return IsEnabled(state, npc) && state.receivedItems?.Contains(cachedItems[npc]) != true;
        }

        internal static Sprite GetIcon(string itemName)
        {
            const string prefix = "Soul of ";
            if (!itemName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return null;
            string species = itemName.Substring(prefix.Length);
            string recordName = Records.FirstOrDefault(pair => string.Equals(pair.Value, species, StringComparison.OrdinalIgnoreCase)).Key;
            EnemyJournalRecord record = recordName == null ? null : EnemyJournalManager.GetRecord(recordName);
            return record != null ? record.IconSprite : null;
        }

        internal static string LocationName(string name) => "Journal: " + name;

        internal static bool HasKilled(string name)
        {
            string record = Records.FirstOrDefault(pair => pair.Value == name).Key;
            return record != null && (PlayerData.instance?.EnemyJournalKillData?.GetKillData(record).Kills ?? 0) > 0;
        }

        internal static bool IsJournalCheckPending(SaveState state, string name)
        {
            if (state == null) return false;
            return new[] { LocationName(name), "Journal Completion: " + name }.Any(location =>
                state.IsLocationInSeed(location) && !state.IsLocationChecked(location));
        }

        internal static bool HasPendingMemoryKills(SaveState state, string scene) => Catalogue.Any(row =>
            string.Equals((string)row["memory_scene"], scene, StringComparison.Ordinal) &&
            IsJournalCheckPending(state, (string)row["name"]));

        internal static bool TryGetSpecies(EnemyJournalRecord record, out string species)
        {
            species = null;
            return record != null && Records.TryGetValue(record.name, out species);
        }

        internal static bool IsEnabled(SaveState state, string name)
        {
            if (state == null || string.IsNullOrEmpty(state.enemySoulsJson) || state.enemySoulsJson == "[]") return false;
            if (cachedJson != state.enemySoulsJson)
            {
                cachedItems = JArray.Parse(state.enemySoulsJson).Values<string>().Distinct(StringComparer.Ordinal)
                    .ToDictionary(species => species, species => ItemSet.GetCanonicalItemName(ItemName(species)), StringComparer.Ordinal);
                cachedJson = state.enemySoulsJson;
            }
            return cachedItems.ContainsKey(name);
        }
    }
}
