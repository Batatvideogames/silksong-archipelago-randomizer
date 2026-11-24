using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Archipelago.MultiClient.Net.Enums;
using HarmonyLib;
using TeamCherry.NestedFadeGroup;
using TMProOld;
using UnityEngine;

namespace SilksongRandomizer.Patches
{
    [HarmonyPatch(typeof(JournalItemManager), nameof(JournalItemManager.SetDisplay),
        new[] { typeof(InventoryItemSelectable) })]
    internal static class JournalRewardPatches
    {
        private static void Prefix(JournalItemManager __instance) =>
            __instance.GetComponent<JournalRewardView>()?.Clear();

        private static void Postfix(JournalItemManager __instance, InventoryItemSelectable selectable,
            TextMeshPro ___notesText, NestedFadeGroupBase ___notesGroup)
        {
            var entry = selectable as JournalEntryItem;
            if (entry?.Record == null || !entry.Record.IsVisible || ___notesText == null ||
                !JournalRandomization.TryGetEnemyCompletion(entry.Record.name, out string location)) return;
            var view = __instance.GetComponent<JournalRewardView>() ?? __instance.gameObject.AddComponent<JournalRewardView>();
            view.Show(entry.Record, location, ___notesText, ___notesGroup);
        }
    }

    [HarmonyPatch(typeof(JournalItemManager), nameof(JournalItemManager.SetDisplay), new[] { typeof(GameObject) })]
    internal static class ClearJournalRewardPatch
    {
        private static void Prefix(JournalItemManager __instance) =>
            __instance.GetComponent<JournalRewardView>()?.Clear();
    }

    internal sealed class JournalRewardView : MonoBehaviour
    {
        private SaveState state;
        private Archipelago client;
        private string seed, location, notes;
        private int team, slot;
        private EnemyJournalRecord record;
        private TextMeshPro label;
        private NestedFadeGroupBase group;
        private Task<Dictionary<string, SaveState.HintData>> request;
        private readonly Dictionary<string, SaveState.HintData> previews = new Dictionary<string, SaveState.HintData>();
        private float nextRequest;
        private float fontSize, minFontSize, maxFontSize;
        private bool autoSize;

        internal void Clear()
        {
            if (label != null)
            {
                label.enableAutoSizing = autoSize;
                label.fontSizeMin = minFontSize;
                label.fontSizeMax = maxFontSize;
                label.fontSize = fontSize;
            }
            label = null;
            record = null;
        }

        internal void Show(EnemyJournalRecord selected, string source, TextMeshPro text, NestedFadeGroupBase fade)
        {
            var current = Archipelago.Instance;
            var save = SaveState.Instance;
            if (!ReferenceEquals(state, save) || !ReferenceEquals(client, current) ||
                seed != current?.RoomSeed || team != (current?.Team ?? -1) || slot != (current?.Slot ?? -1))
            {
                previews.Clear();
                request = null;
                state = save;
                client = current;
                seed = current?.RoomSeed;
                team = current?.Team ?? -1;
                slot = current?.Slot ?? -1;
            }
            record = selected;
            location = source;
            label = text;
            group = fade;
            notes = selected.KillCount >= selected.KillsRequired ? text.text : string.Empty;
            fontSize = text.fontSize;
            minFontSize = text.fontSizeMin;
            maxFontSize = text.fontSizeMax;
            autoSize = text.enableAutoSizing;
            label.fontSizeMax = fontSize;
            label.fontSizeMin = fontSize * .75f;
            label.enableAutoSizing = true;
            nextRequest = 0;
            Refresh();
        }

        private void OnDisable() => Clear();

        private void Update()
        {
            if (label == null || record == null) return;
            if (!ReferenceEquals(state, SaveState.Instance) || !ReferenceEquals(client, Archipelago.Instance) ||
                seed != client?.RoomSeed || team != (client?.Team ?? -1) || slot != (client?.Slot ?? -1))
            {
                Clear();
                return;
            }
            Refresh();
        }

        private void Refresh()
        {
            if (request?.IsCompleted == true)
            {
                if (request.Status == TaskStatus.RanToCompletion)
                    foreach (var pair in request.Result) previews[pair.Key] = pair.Value;
                else if (request.IsFaulted) _ = request.Exception;
                request = null;
            }
            SaveState.HintData hint = state.receivedHints?.FirstOrDefault(value => value?.locationName == location);
            if (hint == null) previews.TryGetValue(location, out hint);
            if (hint == null && request == null && client?.Connected == true && Time.unscaledTime >= nextRequest &&
                state.roomSeed == seed && state.team == team && state.slot == slot)
            {
                request = client.RequestHintsAsync(new[] { location }, HintCreationPolicy.None, "journal reward preview");
                nextRequest = Time.unscaledTime + 5f;
            }
            int kills = PlayerData.instance?.EnemyJournalKillData?.GetKillData(record.name).Kills ?? 0;
            string progress = state.IsLocationChecked(location) ? "Collected" : $"Kills: {Math.Min(kills, record.KillsRequired)} / {record.KillsRequired}";
            string reward = hint == null ? "?" : Escape(hint.item) +
                (string.IsNullOrEmpty(hint.user) ? string.Empty : " (" + Escape(hint.user) + ")");
            string content = "Reward: " + reward + "\n" + progress +
                (string.IsNullOrEmpty(notes) ? string.Empty : "\n\n" + notes);
            if (label.text != content) label.text = content;
            if (group != null) group.AlphaSelf = 1f;
        }

        private static string Escape(string value) => (value ?? "?").Replace("<", "‹").Replace(">", "›");
    }
}
