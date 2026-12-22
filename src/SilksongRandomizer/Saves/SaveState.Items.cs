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
        public Item GetItem(string itemName)
        {
            if (string.IsNullOrWhiteSpace(itemName))
            {
                return null;
            }

            string canonicalName = ItemSet.GetCanonicalItemName(itemName);
            return items.items.FirstOrDefault(x =>
                string.Equals(x.Name, canonicalName, StringComparison.OrdinalIgnoreCase)
            );
        }

        public RandomizationMode GetRandomizationMode(ItemType type)
        {
            switch (type)
            {
                case ItemType.Quill:
                    return quillRandomization;
                case ItemType.Compass:
                    return compassRandomization;
                case ItemType.Skill:
                    return skillRandomization;
                case ItemType.Tool:
                    return toolRandomization;
                case ItemType.Spell:
                    return silkSkillRandomization;
                case ItemType.Crest:
                    return crestRandomization;
                case ItemType.Flea:
                    return fleaRandomization;
                case ItemType.Eva:
                    return evaRandomization;
                case ItemType.Soul:
                    return soulRandomization;
                case ItemType.OldHeart:
                    return oldHeartRandomization;
                case ItemType.Everbloom:
                    return everbloomRandomization;
                case ItemType.Memento:
                    return mementoRandomization;
                case ItemType.Farsight:
                    return farsightRandomization;
                case ItemType.Bellhome:
                    return bellhomeRandomization;
                case ItemType.Cogheart:
                    return cogheartPieceRandomization;
                case ItemType.QuestCollectible:
                    return questCollectibleRandomization;
                case ItemType.Materium:
                    return materiumRandomization;
                case ItemType.TwistedBud:
                    return twistedBudRandomization;
                case ItemType.CrestSlot:
                    return crestSlotRandomization;
                case ItemType.MaskShard:
                    return maskShardRandomization;
                case ItemType.SpoolFragment:
                    return spoolFragmentRandomization;
                case ItemType.SilkHeart:
                    return silkHeartRandomization;
                case ItemType.Bellway:
                    return bellwayRandomization;
                case ItemType.Ventrica:
                    return ventricaRandomization;
                case ItemType.Map:
                    return mapRandomization;
                case ItemType.Melody:
                    return melodyRandomization;
                case ItemType.Pin:
                    return pinRandomization;
                case ItemType.Relic:
                    return relicRandomization;
                case ItemType.Upgrade:
                    return craftingKitRandomization;
                case ItemType.Resource:
                    return minorPickupRandomization;
                case ItemType.LoreTablet:
                    return loreTabletRandomization;
                case ItemType.SimpleKey:
                    return simpleKeyRandomization;
                case ItemType.MemoryLocket:
                    return memoryLocketRandomization;
                case ItemType.Craftmetal:
                    return craftmetalRandomization;
                case ItemType.Mossberry:
                    return mossberryRandomization;
                case ItemType.PollipHeart:
                    return pollipHeartRandomization;
                case ItemType.Silkeater:
                    return silkeaterRandomization;
                case ItemType.MajorKey:
                    return majorKeyRandomization;
                case ItemType.ToolPouch:
                    return toolPouchRandomization;
                case ItemType.Boss:
                    return bossSanity;
                case ItemType.Journal:
                    return journalRandomization;
                case ItemType.Fish:
                    return fishSanity ? RandomizationMode.Anywhere : RandomizationMode.Vanilla;
                case ItemType.BellShrine:
                    return bellShrineSanity;
                case ItemType.Quest:
                    return questSanityMode;
                case ItemType.NeedleUpgrade:
                    return needleUpgradeRandomization;
                case ItemType.PaleOil:
                    return paleOilRandomization;
                case ItemType.InnateAbility:
                    return ledgegrabAbilityRando || swimAbilityRando || bindRandomization != "vanilla"
                        ? RandomizationMode.Anywhere
                        : RandomizationMode.Vanilla;
                default:
                    return RandomizationMode.Anywhere;
            }
        }

        public bool IsRandomized(ItemType type)
        {
            if ((type == ItemType.Quill && startFullyMapped) ||
                (type == ItemType.Compass && automaticCompass))
            {
                return true;
            }

            // Starting maps leave filler at their checks, even with vanilla map settings
            if (type == ItemType.Map && startWithMaps)
            {
                return true;
            }

            if (type == ItemType.Flea &&
                string.Equals(
                    goal,
                    Archipelago.FleaHuntGoal,
                    StringComparison.Ordinal
                ))
            {
                return true;
            }

            return GetRandomizationMode(type) != RandomizationMode.Vanilla;
        }

        internal bool NeedsStartWithMapsBootstrap()
        {
            if (!startWithMaps)
            {
                return false;
            }

            if (receivedItems == null)
            {
                return true;
            }

            return StartingMapItemNames.Any(
                itemName => !receivedItems.Contains(itemName)
            );
        }

        internal bool RecordStartWithMapsBootstrapItems()
        {
            if (!startWithMaps)
            {
                return false;
            }

            if (receivedItems == null)
            {
                receivedItems = new HashSet<string>(
                    StringComparer.OrdinalIgnoreCase
                );
            }

            bool changed = false;
            foreach (string itemName in StartingMapItemNames)
            {
                changed |= receivedItems.Add(itemName);
            }
            return changed;
        }

        internal bool IsStartWithMapsBootstrapItem(string itemName)
        {
            if (!startWithMaps || string.IsNullOrWhiteSpace(itemName))
            {
                return false;
            }

            string canonical = ItemSet.GetCanonicalItemName(itemName);
            return StartWithMapsItemNameSet.Contains(canonical) &&
                (canonical != "Map: Verdania" || goal == Archipelago.ActThreeGoal);
        }

        public bool CommitReceivedItemAtIndex(
            int itemIndex,
            string itemName,
            bool repeatable = false
        )
        {
            if (itemIndex < receivedItemIndex)
            {
                return false;
            }

            if (itemIndex > receivedItemIndex)
            {
                throw new InvalidOperationException(
                    "Received AP item out of order. Expected index " +
                    receivedItemIndex + ", got " + itemIndex + "."
                );
            }

            string canonicalItemName =
                ItemSet.GetCanonicalItemName(itemName);
            if (receivedItemHistory == null)
            {
                receivedItemHistory = new List<string>();
            }

            if (receivedItemHistory.Count > itemIndex)
            {
                throw new InvalidOperationException(
                    "Received AP item history is ahead of index " +
                    itemIndex + "."
                );
            }

            while (receivedItemHistory.Count < itemIndex)
            {
                receivedItemHistory.Add(string.Empty);
            }
            receivedItemHistory.Add(canonicalItemName);
            bool newlyReceived = receivedItems.Add(canonicalItemName);
            receivedItemIndex++;
            TryCompleteFleaHuntGoal();
            return repeatable || newlyReceived;
        }

        internal bool TrySynchronizeReceivedItemHistory(
            IReadOnlyList<string> serverItems
        )
        {
            if (serverItems == null ||
                receivedItemIndex < 0 ||
                serverItems.Count < receivedItemIndex ||
                receivedItemHistory == null ||
                receivedItemHistory.Count > receivedItemIndex)
            {
                return false;
            }

            List<string> synchronizedHistory =
                new List<string>(receivedItemIndex);
            for (int index = 0; index < receivedItemIndex; index++)
            {
                string serverItem = ItemSet.GetCanonicalItemName(
                    serverItems[index]
                );
                synchronizedHistory.Add(serverItem);
                if (receivedItems == null ||
                    !receivedItems.Contains(serverItem))
                {
                    return false;
                }

                string savedItem = index < receivedItemHistory.Count
                    ? receivedItemHistory[index]
                    : string.Empty;
                if (!string.IsNullOrWhiteSpace(savedItem))
                {
                    if (!string.Equals(
                            savedItem,
                            serverItem,
                            StringComparison.OrdinalIgnoreCase
                        ))
                    {
                        return false;
                    }
                }
            }

            receivedItemHistory = synchronizedHistory;
            return true;
        }

        internal int GetReceivedItemCount(string itemName)
        {
            int count = 0;
            if (receivedItemHistory == null) return count;
            int limit = Math.Min(receivedItemIndex, receivedItemHistory.Count);
            for (int i = 0; i < limit; i++)
                if (receivedItemHistory[i] == itemName) count++;
            return count;
        }

        public int GetReceivedFleaCount()
        {
            int count = Math.Min(27, GetReceivedItemCount("Flea"));
            if (receivedItems?.Contains(Patches.FleaPatches.KrattItemName) == true) count++;
            if (receivedItems?.Contains(Patches.FleaPatches.VogItemName) == true) count++;
            if (receivedItems?.Contains(Patches.FleaPatches.HugeFleaItemName) == true) count++;
            return count;
        }

        public int GetFleaHuntProgressCount()
        {
            if (IsRandomized(ItemType.Flea))
            {
                return GetReceivedFleaCount();
            }

            PlayerData playerData = PlayerData.instance;
            if (playerData == null)
            {
                return 0;
            }

            int count = Math.Max(0, Math.Min(27, playerData.SavedFleasCount));
            count += HasReceivedItemOrNativeFlea(
                Patches.FleaPatches.KrattItemName,
                playerData.CaravanLechSaved
            ) ? 1 : 0;
            count += HasReceivedItemOrNativeFlea(
                Patches.FleaPatches.VogItemName,
                playerData.MetTroupeHunterWild
            ) ? 1 : 0;
            count += HasReceivedItemOrNativeFlea(
                Patches.FleaPatches.HugeFleaItemName,
                playerData.tamedGiantFlea
            ) ? 1 : 0;
            return Math.Min(30, count);
        }

        private bool HasReceivedItemOrNativeFlea(
            string itemName,
            bool nativeFlag
        )
        {
            return nativeFlag || (
                receivedItems != null &&
                receivedItems.Contains(ItemSet.GetCanonicalItemName(itemName))
            );
        }

        public bool TryCompleteFleaHuntGoal()
        {
            if (goalCompleted ||
                !string.Equals(
                    goal,
                    Archipelago.FleaHuntGoal,
                    StringComparison.Ordinal
                ) ||
                !Archipelago.IsSupportedFleaHuntGoalCount(
                    fleaHuntGoalCount
                ) ||
                GetFleaHuntProgressCount() < fleaHuntGoalCount)
            {
                return false;
            }

            CheckLocation(Archipelago.GoalLocationName);
            return goalCompleted;
        }
    }
}
