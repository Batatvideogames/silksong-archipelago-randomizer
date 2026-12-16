using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using TeamCherry.Localization;

namespace SilksongRandomizer
{
    internal static class ItemPresentation
    {
        internal sealed class Entry
        {
            internal string Description;
            internal Sprite Icon;
            internal float Scale = 1f;
        }

        private static readonly Dictionary<string, string> Collectables = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "Frayed Rosary String", "Rosary_Set_Frayed" },
            { "Rosary String", "Rosary_Set_Small" },
            { "Rosary Necklace", "Rosary_Set_Medium" },
            { "Heavy Rosary Necklace", "Rosary_Set_Large" },
            { "Pale Rosary Necklace", "Rosary_Set_Huge_White" },
            { "Shard Bundle", "Shard Pouch" },
            { "Beast Shard", "Great Shard" },
            { "Maiden Soul", "Snare Soul Churchkeeper" },
            { "Hermit Soul", "Snare Soul Bell Hermit" },
            { "Seeker Soul", "Snare Soul Swamp Bug" },
            { "Pollen Heart", "Flower Heart" },
            { "Hunter's Heart", "Hunter Heart" },
            { "Encrusted Heart", "Coral Heart" },
            { "Conjoined Heart", "Clover Heart" },
            { "Twisted Bud", "Wood Witch Item" },
            { "Everbloom", "White Flower" },
            { "Sprintmaster's Memento", "Sprintmaster Memento" },
            { "Guardian's Memento", "Memento Seth" },
            { "Hero's Memento", "Memento Garmond" },
            { "Surface Memento", "Memento Surface" },
            { "Craw Memento", "Crowman Memento" },
            { "Memory Locket", "Crest Socket Unlocker" },
            { "Craftmetal", "Tool Metal" },
            { "Pollip Heart", "Shell Flower" },
            { "Silkeater", "Silk Grub" },
            { "Cogheart Piece", "Cog Heart Pieces" },
            { "Grass Doll", "Ant Trapper Item" },
            { "Horn Fragment", "Beastfly Remains" },
            { "Crown Fragment", "Skull King Fragment" },
            { "Broodmother's Eye", "Broodmother Remains" },
            { "Diving Bell Key", "Dock Key" },
            { "Hornet Statuette", "Fixer Idol" }
        };

        private static readonly Dictionary<string, string> Descriptions = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "Faydown Cloak", "UI:INV_DESC_DRESS_DJ" },
            { "Drifter's Cloak", "UI:INV_DESC_DRESS_BROLLY" },
            { "Cling Grip", "UI:INV_DESC_WALLJUMP" },
            { "Clawline", "UI:INV_DESC_SKILL_HARPOON" },
            { "Swift Step", "UI:INV_DESC_SKILL_SPRINT" },
            { "Item: Quill", "UI:INV_DESC_QUILL" },
            { "Pale Oil", "UI:INV_DESC_PLINNEY_TOOLS" },
            { "Ruined Tool", "UI:INV_DESC_BROKEN_SILKSHOT" },
            { "White Key", "UI:INV_DESC_WARD_KEY" },
            { "Surgeon's Key", "UI:INV_DESC_WARD_BOSS_KEY" },
            { "Architect's Key", "UI:INV_DESC_ARCHITECT_KEY" },
            { "Key of Indolent", "UI:INV_DESC_SLAB_KEYRING_SINGLE" },
            { "Key of Apostate", "UI:INV_DESC_SLAB_KEYRING_SINGLE_SWAMP" },
            { "Lava Lure", "Bay:INV_DESC_LAVA_LURE" },
            { "Lifeblood Lure", "Bay:INV_DESC_LOCKET_LURE" },
            { "Evolved Hunter Crest", "Tools:CREST_HUNTER_UPGRADED_DESC" },
            { "Bench Pins", "Wanderers:MAPPER_ITEM_PIN_BENCH_DESC" },
            { "Ventrica Pins", "Wanderers:MAPPER_ITEM_TUBE_PIN_DESC" },
            { "Bellway Pins", "Wanderers:MAPPER_ITEM_PIN_BELLWAY_DESC" },
            { "Vendor Pins", "Wanderers:MAPPER_ITEM_PIN_SHOP_DESC" }
        };

        private static readonly Dictionary<string, Entry> Cache = new Dictionary<string, Entry>();
        private static string language;
        private static SaveState owner;
        private static int received;
        private static float refreshAt;

        internal static Entry Get(string itemName)
        {
            string name = ItemSet.GetCanonicalItemName(itemName);
            if (string.IsNullOrWhiteSpace(name)) return null;
            var state = SaveState.Instance;
            string currentLanguage = TeamCherry.Localization.Language.CurrentLanguage().ToString();
            int currentReceived = state?.receivedItemIndex ?? 0;
            if (owner != state || language != currentLanguage || received != currentReceived || Time.unscaledTime >= refreshAt)
            {
                owner = state; language = currentLanguage; received = currentReceived;
                refreshAt = Time.unscaledTime + 2f;
                Cache.Clear();
            }
            if (!Cache.TryGetValue(name, out Entry result))
            {
                result = Resolve(name);
                Cache[name] = result;
            }
            return result;
        }

        private static Entry Resolve(string name)
        {
            if (Descriptions.TryGetValue(name, out string textKey))
            {
                string[] parts = textKey.Split(':');
                if (Language.Has(parts[1], parts[0])) return new Entry { Description = Language.Get(parts[1], parts[0]).Replace("<br>", "\n") };
            }
            string asset;
            if (name.StartsWith(CrestNames.CrestItemPrefix, StringComparison.Ordinal) || name == SeaOfSorrowContent.SeafarerItem)
            {
                string key = name == SeaOfSorrowContent.SeafarerItem ? "seafarer" : name.Substring(CrestNames.CrestItemPrefix.Length).ToLowerInvariant();
                var crest = ToolItemManager.GetCrestByName(CrestNames.GetInternalCrestName(key));
                if (crest != null) return new Entry { Description = crest.Description, Icon = crest.CrestSilhouette };
            }
            if (SeaOfSorrowContent.ItemsByName.TryGetValue(name, out var seaItem))
            {
                asset = (string)seaItem["asset"];
                if ((string)seaItem["kind"] == "tool")
                {
                    var tool = ToolItemManager.GetToolByName(asset);
                    if (tool != null) return Tool(tool);
                }
                if ((string)seaItem["kind"] == "collectable")
                {
                    var item = CollectableItemManager.GetItemByName(asset);
                    if (item != null) return Collectable(item);
                }
                if ((string)seaItem["kind"] == "relic")
                {
                    var relic = Resources.FindObjectsOfTypeAll<CollectableRelic>().FirstOrDefault(item => item.name == asset);
                    if (relic != null) return Relic(relic);
                }
            }
            var tools = ToolItemManager.GetAllTools();
            var nativeTool = tools.FirstOrDefault(tool => tool != null &&
                (ItemSet.GetCanonicalItemName("Tool: " + tool.name) == name || ItemSet.GetCanonicalItemName("Spell: " + tool.name) == name));
            if (nativeTool != null) return Tool(nativeTool);
            var collectable = CollectableItemManager.GetItemByName(Collectables.TryGetValue(name, out asset) ? asset : name);
            if (collectable != null) return Collectable(collectable);
            var sample = CollectionItemSources.FindSample(name == "Flintstone" ? "Smeltstone" : name == "Voltridian" ? "Voltstone" : name);
            if (sample != null) return new Entry { Description = sample.Description, Icon = sample.Icon };
            if (name.StartsWith("Relic: ", StringComparison.Ordinal))
            {
                var relic = Resources.FindObjectsOfTypeAll<CollectableRelic>().FirstOrDefault(item => ItemSet.GetCanonicalItemName("Relic: " + item.name) == name);
                if (relic != null) return Relic(relic);
            }
            string display = name.StartsWith("Progressive ", StringComparison.Ordinal) ? name.Substring(12) : name;
            foreach (var item in Resources.FindObjectsOfTypeAll<InventoryItemBasic>())
            {
                if (item == null) continue;
                string label = item.DisplayName;
                if (string.Equals(label, display, StringComparison.OrdinalIgnoreCase) ||
                    ItemSet.GetCanonicalItemName("Skill: " + item.name) == name)
                {
                    string description = item.Description;
                    if (!string.IsNullOrWhiteSpace(description)) return new Entry { Description = description };
                }
            }
            string effect = Effect(name, SaveState.Instance?.GetItem(name)?.Type ?? ItemType.Unknown);
            return string.IsNullOrEmpty(effect) ? null : new Entry { Description = effect };
        }

        private static Entry Tool(ToolItem item) => new Entry { Description = item.Description, Icon = item.InventorySpriteBase, Scale = item.GetUIMsgIconScale() };
        private static Entry Relic(CollectableRelic item) => new Entry { Description = item.Description, Icon = item.GetCollectionIcon(), Scale = item.GetUIMsgIconScale() };
        private static Entry Collectable(CollectableItem item) => new Entry { Description = item.GetDescription(CollectableItem.ReadSource.Shop),
            Icon = item.GetIcon(CollectableItem.ReadSource.Shop), Scale = item.GetUIMsgIconScale() };

        private static string Effect(string name, ItemType type)
        {
            var currency = Regex.Match(name, @"^(Rosaries|Shell Shards) \((\d+)\)$");
            if (currency.Success) return "Grants " + currency.Groups[2].Value + " " + currency.Groups[1].Value.ToLowerInvariant() + ".";
            var split = Regex.Match(name, @"^(Cling Grip|Clawline|Swift Step|Dash|Ledge Grab) \((Left|Right)\)$");
            if (split.Success)
            {
                string direction = split.Groups[2].Value.ToLowerInvariant();
                switch (split.Groups[1].Value)
                {
                    case "Cling Grip": return "Cling to walls on your " + direction + " and jump off them.";
                    case "Clawline": return "Use Clawline toward the " + direction + ".";
                    case "Swift Step": return "Dash and sprint toward the " + direction + ".";
                    case "Dash": return "Dash toward the " + direction + ".";
                    case "Ledge Grab": return "Grab ledges on your " + direction + ".";
                }
            }
            if (type == ItemType.InnateAbility)
            {
                if (name == "Swim") return "Swim through water.";
                if (name == "Ledge Grab") return "Grab ledges and pull yourself up.";
                if (name == "Bind") return "Use Silk to Bind and restore health.";
                if (name.EndsWith(" Bind", StringComparison.Ordinal)) return "Use Bind with the " + name.Substring(0, name.Length - 5) + " Crest.";
            }
            if (name.StartsWith("Letter: ", StringComparison.Ordinal)) return "Reveals the letter " + name.Substring(8) + " in game text.";
            if (name == "Hunter's Journal") return Language.Get("GET_JOURNAL_1", "UI") + "\n\n" + Language.Get("GET_JOURNAL_2", "UI");
            if (name == "Needle Strike") return "Charge the needle to unleash a powerful strike.";
            if (name == "Sprint") return "Run at full speed.";
            if (name == "Key of Heretic") return "Opens the Heretic's cells and passages in the Slab.";
            if (name == "Yellow Vesticrest") return "Unlocks the extra yellow tool slot.";
            if (name == "Blue Vesticrest") return "Unlocks the extra blue tool slot.";
            switch (type)
            {
                case ItemType.Map: return "A map of " + name.Substring("Map: ".Length) + ".";
                case ItemType.CrestSlot: return "Unlocks " + name.Substring("Crest Slot: ".Length) + " for that crest.";
                case ItemType.BossSoul: case ItemType.NpcSoul: case ItemType.EnemySoul:
                    return "Allows " + name.Replace("Soul of ", "") + " to appear.";
                case ItemType.Boss: return "Grants defeat credit for " + name.Substring(name.IndexOf(':') + 1).Trim() + ".";
                case ItemType.Bellway: return "Unlocks the Bellway in " + name.Substring("Bellway: ".Length) + ".";
                case ItemType.Ventrica: return "Unlocks the Ventrica station in " + name.Substring("Ventrica: ".Length) + ".";
                case ItemType.BellShrine: return "Grants bell-ringing credit for " + name.Substring(name.IndexOf(':') + 1).Trim() + ".";
                case ItemType.Flea: return "Adds a rescued flea to the caravan.";
                case ItemType.SimpleKey:
                    return name.StartsWith("Simple Key (", StringComparison.Ordinal) ? "Opens the " + name.Substring(12).Trim('(', ')') + " Simple Key lock." : null;
                case ItemType.Melody: return "Teaches " + name + ".";
                case ItemType.Quest: return "Unlocks " + name + ".";
                case ItemType.Trap: return "Applies the " + name + ".";
                case ItemType.Bellhome: return "Adds " + name + " to Bellhome.";
                case ItemType.LoreTablet: return "Reveals the text of " + name.Substring("Lore: ".Length) + ".";
                case ItemType.MaskShard: return "A fragment of a mask. Collect enough fragments to increase maximum health.";
                case ItemType.SpoolFragment: return "A fragment of a silk spool. Collect enough fragments to increase silk capacity.";
            }
            if (name == "Progressive Needle Upgrade") return "Strengthens the needle by one upgrade.";
            if (name == "Progressive Crafting Kit") return "Upgrades the crafting kit by one level.";
            if (name == "Progressive Tool Pouch") return "Increases the amount of red tools you can carry.";
            if (name == "Progressive Silkheart") return "Adds one Silk Heart.";
            return null;
        }
    }
}
