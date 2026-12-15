using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using SilksongRandomizer.Patches;
using UnityEngine;

namespace SilksongRandomizer
{
    internal static class SeaOfSorrowContent
    {
        internal const string SeafarerItem = "Progressive Seafarer Crest";
        private static readonly JObject Catalogue = Load();
        internal static readonly Dictionary<string, JObject> ItemsByName =
            Catalogue["items"].Children<JObject>().ToDictionary(row => (string)row["name"]);
        internal static readonly Dictionary<string, JObject> FishByAsset =
            Catalogue["fish"].Children<JObject>().ToDictionary(row => (string)row["asset"]);
        private static readonly Dictionary<string, string> FishIconAssets =
            FishByAsset.Values.SelectMany(row => new[] { "name", "location", "asset" }
                .Select(key => new KeyValuePair<string, string>((string)row[key], (string)row["asset"])))
                .ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.OrdinalIgnoreCase);
        [ThreadStatic] private static int grantDepth;
        internal static bool IsGranting => grantDepth > 0;

        private static JObject Load()
        {
            using (var reader = new StreamReader(typeof(SeaOfSorrowContent).Assembly.GetManifestResourceStream(
                "SilksongRandomizer.SeaOfSorrow.json")))
                return JObject.Parse(reader.ReadToEnd());
        }

        internal static IEnumerable<Item> Items() => ItemsByName.Values.Select(row => new Item(
            (string)row["name"], (ItemType)Enum.Parse(typeof(ItemType), (string)row["category"]),
            () => Grant(row), (bool?)row["repeatable"] == true));

        internal static IEnumerable<Location> FishLocations() => FishByAsset.Values.Select(row =>
            new Location((string)row["location"], ItemType.Fish, null));

        private static void Grant(JObject row)
        {
            grantDepth++;
            try
            {
                string asset = (string)row["asset"];
                switch ((string)row["kind"])
                {
                    case "crest": GrantSeafarer(); break;
                    case "tool": ItemGrants.GrantTool(asset); break;
                    case "collectable": GrantCollectable(row); break;
                    case "relic": ItemGrants.GrantRelic(asset); break;
                    case "flag":
                        PlayerData.instance.SetBool((string)row["flag"], true);
                        CollectableItemManager.IncrementVersion();
                        ToolItemManager.SendEquippedChangedEvent(true);
                        break;
                    case "slot":
                        SynchronizeSeafarerSlots((string)row["name"]);
                        break;
                    default: throw new InvalidOperationException("Unknown Sea of Sorrow item: " + row["name"]);
                }
            }
            finally { grantDepth--; }
        }

        private static void GrantCollectable(JObject row)
        {
            string flag = (string)row["source_flag"];
            if (string.IsNullOrEmpty(flag))
            {
                ItemGrants.GrantCollectable((string)row["asset"]);
                return;
            }
            bool collected = PlayerData.instance.GetBool(flag);
            try
            {
                PlayerData.instance.SetBool(flag, false);
                ItemGrants.GrantCollectable((string)row["asset"]);
            }
            finally { PlayerData.instance.SetBool(flag, collected); }
        }

        private static void GrantSeafarer()
        {
            SaveState state = SaveState.Instance ?? throw new InvalidOperationException("No randomizer save.");
            int level = Math.Min(2, state.GetReceivedItemCount(SeafarerItem) + 1);
            ToolCrest crest = ToolItemManager.GetCrestByName(level == 1 ? "Seafarer" : "Seafarer_v2");
            if (crest == null) throw new InvalidOperationException("Seafarer crest is not ready.");
            bool bypass = ToolPatches.canCrestBeUnlockedByRandomizer;
            ToolPatches.canCrestBeUnlockedByRandomizer = true;
            try
            {
                crest.Unlock();
                SynchronizeSeafarerSlots(null);
                if (level == 1 || IsSeafarer(PlayerData.instance.CurrentCrestID))
                {
                    if (!Utils.ForceCrest(crest.name)) throw new InvalidOperationException("Could not equip Seafarer.");
                }
                ToolPatches.RemoveUnreceivedSilkspearFromCrests();
            }
            finally { ToolPatches.canCrestBeUnlockedByRandomizer = bypass; }
        }

        internal static bool IsSeafarer(string name) => name == "Seafarer" || name == "Seafarer_v2";

        private static bool HoldSlot(InventoryToolCrestSlot slot) =>
            SaveState.Instance?.IsRoomBound == true && SaveState.Instance.IsRandomized(ItemType.CrestSlot) &&
            slot?.Crest?.CrestData != null && IsSeafarer(slot.Crest.CrestData.name) && slot.SlotInfo.IsLocked;

        [HarmonyPatch(typeof(InventoryItemToolManager), "get_CanUnlockSlot")]
        private static class ExtraSlotPrompt
        {
            [HarmonyPostfix]
            private static void Postfix(InventoryItemToolManager __instance, ref bool __result)
            {
                if (HoldSlot(__instance.CurrentSelected as InventoryToolCrestSlot)) __result = false;
            }
        }

        [HarmonyPatch(typeof(InventoryToolCrestSlot), "UnlockHoldRoutine")]
        private static class ExtraSlotUnlock
        {
            [HarmonyPrefix]
            private static bool Prefix(InventoryToolCrestSlot __instance, ref IEnumerator __result)
            {
                if (!HoldSlot(__instance)) return true;
                __result = NoUnlock();
                return false;
            }

            private static IEnumerator NoUnlock() { yield break; }
        }

        internal static bool IsPreparedRelic(string asset) => ItemsByName.Values.Any(
            row => (string)row["kind"] == "relic" && (string)row["asset"] == asset);

        private static void SynchronizeSeafarerSlots(string incoming)
        {
            foreach (string name in new[] { "Seafarer", "Seafarer_v2" })
            {
                ToolCrest crest = ToolItemManager.GetCrestByName(name);
                if (crest == null) throw new InvalidOperationException("Seafarer crest is not ready.");
                var data = crest.SaveData;
                if (!data.IsUnlocked || data.Slots == null) continue;
                foreach (JObject row in ItemsByName.Values.Where(row => (string)row["kind"] == "slot"))
                {
                    string itemName = (string)row["name"];
                    if (itemName != incoming && !SaveState.Instance.receivedItems.Contains(itemName)) continue;
                    int slot = (int)row["slot"];
                    var slotData = data.Slots[slot];
                    slotData.IsUnlocked = true;
                    data.Slots[slot] = slotData;
                }
                crest.SaveData = data;
            }
            ToolItemManager.SendEquippedChangedEvent(true);
        }

        internal static Sprite GetIcon(string name)
        {
            if (name == "Seafarer Bind") return ToolItemManager.GetCrestByName("Seafarer")?.CrestSilhouette;
            if (FishIconAssets.TryGetValue(name, out string fishAsset))
                return CollectableItemManager.GetItemByName(fishAsset)?.GetIcon(CollectableItem.ReadSource.GetPopup);
            if (!ItemsByName.TryGetValue(name, out JObject row)) return null;
            string asset = (string)row["asset"];
            switch ((string)row["kind"])
            {
                case "crest": return ToolItemManager.GetCrestByName("Seafarer")?.CrestSilhouette;
                case "tool": return ToolItemManager.GetToolByName(asset)?.InventorySpriteBase;
                case "collectable": return CollectableItemManager.GetItemByName(asset)?.GetIcon(CollectableItem.ReadSource.GetPopup);
                case "relic": return CollectableRelicManager.GetRelic(asset)?.GetPopupIcon();
                case "flag": return string.IsNullOrEmpty(asset) ? null : Utils.FindToolScriptableObject<PlayerDataCollectable>(asset)?.GetPopupIcon();
                default: return null;
            }
        }

        [HarmonyPatch(typeof(CollectableItem), nameof(CollectableItem.Collect))]
        private static class FirstFish
        {
            private static void Prefix(CollectableItem __instance, out int __state) =>
                __state = __instance is CollectableItemReelbug ? __instance.CollectedAmount : -1;

            private static void Postfix(CollectableItem __instance, int __state)
            {
                SaveState state = SaveState.Instance;
                if (__state < 0 || IsGranting || state?.IsRoomBound != true || !state.fishSanity ||
                    __instance.CollectedAmount <= __state || !FishByAsset.TryGetValue(__instance.name, out JObject row)) return;
                string location = (string)row["location"];
                if (state.IsLocationInSeed(location) && state.IsLocationEnabled(location)) state.CheckLocation(location);
            }
        }
    }
}
