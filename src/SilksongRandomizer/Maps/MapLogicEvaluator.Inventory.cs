using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SilksongRandomizer
{
    internal static partial class MapLogicEvaluator
    {
        private static Dictionary<string, int> BuildInventoryCounts(
            SaveState state
        )
        {
            Dictionary<string, int> counts =
                new Dictionary<string, int>(
                    StringComparer.OrdinalIgnoreCase
                );

            if (state != null && !state.divingBellKeyRandomization)
                SetMinimumCount(counts, "Diving Bell Key", 1);

            Archipelago archipelago = Archipelago.Instance;
            IReadOnlyDictionary<string, int> receivedCounts =
                archipelago?.GetReceivedItemCounts();
            if (receivedCounts != null)
            {
                foreach (KeyValuePair<string, int> entry in receivedCounts)
                {
                    AddCount(counts, entry.Key, entry.Value);
                }
            }

            if (state?.receivedItems != null)
            {
                foreach (string itemName in state.receivedItems)
                {
                    SetMinimumCount(counts, itemName, 1);
                }
            }

            if (state != null)
            {
                if (state.splitDashAndSprint && state.directionalSwiftStep)
                {
                    if (state.swiftStepLevel >= 1) SetMinimumCount(counts, "Sprint", 1);
                    if (state.swiftStepLevel >= 2)
                        SetMinimumCount(counts, state.swiftStepFirstRight ? "Dash (Right)" : "Dash (Left)", 1);
                    if (state.swiftStepLevel >= 3)
                        SetMinimumCount(counts, state.swiftStepFirstRight ? "Dash (Left)" : "Dash (Right)", 1);
                }
                SetMinimumCount(
                    counts,
                    "Progressive Swift Step",
                    state.swiftStepLevel
                );
                SetMinimumCount(
                    counts,
                    "Progressive Druid's Eyes",
                    state.druidsEyeLevel
                );
                SetMinimumCount(
                    counts,
                    "Progressive Needle Upgrade",
                    state.needleUpgradeLevel
                );
                SetMinimumCount(
                    counts,
                    "Progressive Silkheart",
                    state.silkHeartLevel
                );
                SetMinimumCount(counts, "Evolved Hunter Crest", state.hunterEvolutionCount);
                SetMinimumCount(counts, BossSoulState.SethSoul, Math.Min(2, state.GetReceivedItemCount(BossSoulState.SethSoul)));
                SetMinimumCount(counts, "Flea", Math.Min(27, state.GetReceivedItemCount("Flea")));
                SetMinimumCount(counts, "Mask Shard", Math.Min(20, state.GetReceivedItemCount("Mask Shard")));
                SetMinimumCount(counts, "Spool Fragment", Math.Min(18, state.GetReceivedItemCount("Spool Fragment")));
                GameManager gameManager = GameManager.UnsafeInstance;
                PlayerData playerData = gameManager == null
                    ? null
                    : gameManager.playerData;
                if (playerData != null)
                {
                    if (!state.IsRandomized(ItemType.Eva))
                    {
                        SetIfTrue(counts, "Yellow Vesticrest", playerData.UnlockedExtraYellowSlot);
                        SetIfTrue(counts, "Blue Vesticrest", playerData.UnlockedExtraBlueSlot);
                        SetIfTrue(counts, "Sylphsong", playerData.HasBoundCrestUpgrader);
                    }
                    if (
                        state.GetRandomizationMode(ItemType.NeedleUpgrade) ==
                        RandomizationMode.Vanilla
                    )
                    {
                        SetMinimumCount(
                            counts,
                            "Progressive Needle Upgrade",
                            Math.Max(0, playerData.nailUpgrades)
                        );
                    }

                    AddNativeMajorKeys(counts, state, playerData);

                    SetMinimumCount(
                        counts,
                        "Progressive Crafting Kit",
                        playerData.ToolKitUpgrades
                    );
                    SetMinimumCount(
                        counts,
                        "Progressive Tool Pouch",
                        playerData.ToolPouchUpgrades
                    );
                    SetMinimumCount(
                        counts,
                        "Mossberry",
                        GetPersistedMossberryCount(playerData)
                    );
                    SetMinimumCount(
                        counts,
                        "Pollip Heart",
                        GetPersistedPollipHeartCount(playerData)
                    );
                    SetMinimumCount(
                        counts,
                        "Pale Oil",
                        GetPersistedPaleOilCount(playerData, state)
                    );
                }
                AddNativeSkillState(counts, state);
                AddNativeEquipmentState(counts, state);
                AddNativeWorldState(counts, state);
            }
            return counts;
        }

        private static void AddNativeMajorKeys(
            Dictionary<string, int> counts,
            SaveState state,
            PlayerData playerData
        )
        {
            if (state.IsRandomized(ItemType.MajorKey)) return;
            SetIfTrue(counts, "Key of Indolent", playerData.HasSlabKeyA);
            SetIfTrue(counts, "Key of Heretic", playerData.HasSlabKeyB);
            SetIfTrue(counts, "White Key", playerData.collectedWardKey);
            SetIfTrue(counts, "Surgeon's Key", playerData.collectedWardBossKey);
        }

        private static int GetPersistedCollectableCount(
            PlayerData playerData,
            string assetName,
            int maximum
        )
        {
            if (playerData?.Collectables == null || maximum <= 0)
            {
                return 0;
            }

            CollectableItemsData.Data data =
                playerData.Collectables.GetData(assetName);
            long count =
                (long)Math.Max(0, data.Amount) +
                Math.Max(0, data.AmountWhileHidden);
            return (int)Math.Min(maximum, count);
        }

        private static int GetPersistedMossberryCount(
            PlayerData playerData
        )
        {
            int count = GetPersistedCollectableCount(
                playerData,
                "Mossberry",
                MaxMossberryCount
            );

            count += Math.Max(0, Math.Min(3, playerData.druidMossBerriesSold));
            bool firstTrade = playerData.Tools?.GetData("Mosscreep Tool 1").IsUnlocked == true;
            bool finalTrade = playerData.Tools?.GetData("Mosscreep Tool 2").IsUnlocked == true;
            if (firstTrade || finalTrade) count += 3;
            if (finalTrade) count += 1;

            return Math.Min(MaxMossberryCount, count);
        }

        private static int GetPersistedPaleOilCount(
            PlayerData playerData,
            SaveState state
        )
        {
            int count = GetPersistedCollectableCount(
                playerData,
                "Pale_Oil",
                MaxPaleOilCount
            );

            bool vanillaNeedleUpgrades =
                state.GetRandomizationMode(ItemType.NeedleUpgrade) ==
                RandomizationMode.Vanilla;
            int spentPaleOil = vanillaNeedleUpgrades
                ? Math.Max(
                    0,
                    Math.Min(MaxPaleOilCount, playerData.nailUpgrades - 1)
                )
                : Math.Max(0, Math.Min(MaxPaleOilCount, state.plinneyPaleOilSpent));

            return Math.Min(MaxPaleOilCount, count + spentPaleOil);
        }

        private static int GetPersistedPollipHeartCount(
            PlayerData playerData
        )
        {
            int count = GetPersistedCollectableCount(
                playerData,
                "Shell Flower",
                MaxPollipHeartCount
            );

            bool questCompleted = false;
            if (playerData?.QuestCompletionData != null)
            {
                QuestCompletionData.Completion completion =
                    playerData.QuestCompletionData.GetData(
                        "Shell Flowers"
                    );
                questCompleted = completion.IsCompleted ||
                                 completion.WasEverCompleted;
            }
            if (questCompleted)
            {
                count += MaxPollipHeartCount;
            }

            return Math.Min(MaxPollipHeartCount, count);
        }

        private static void AddNativeSkillState(
            Dictionary<string, int> counts,
            SaveState state
        )
        {
            PlayerData playerData = PlayerData.instance;
            if (!state.IsRandomized(ItemType.Quill) &&
                (state.canUseQuill || (playerData != null && playerData.hasQuill)))
            {
                SetMinimumCount(counts, "Quill", 1);
            }
            if (state.IsRandomized(ItemType.Skill))
            {
                return;
            }

            if (state.canDoubleJump ||
                (playerData != null && playerData.hasDoubleJump))
            {
                SetMinimumCount(counts, "Faydown Cloak", 1);
            }
            if (state.canChargeSlash ||
                (playerData != null && playerData.hasChargeSlash))
            {
                SetMinimumCount(counts, "Needle Strike", 1);
            }
            if (state.canSilkSoar ||
                (playerData != null && playerData.hasSuperJump))
            {
                SetMinimumCount(counts, "Silk Soar", 1);
            }
            if (state.canWallJump ||
                (playerData != null && playerData.hasWalljump))
            {
                SetMinimumCount(counts, "Cling Grip", 1);
            }
            if (state.canBrolly ||
                (playerData != null && playerData.hasBrolly))
            {
                SetMinimumCount(counts, "Drifter's Cloak", 1);
            }
            if (state.splitDashAndSprint)
            {
                SetMinimumCount(
                    counts,
                    "Progressive Swift Step",
                    state.swiftStepLevel
                );
            }
            else if (state.canDash ||
                (playerData != null && playerData.hasDash))
            {
                SetMinimumCount(counts, "Swift Step", 1);
            }
            if (state.canUseHarpoon ||
                (playerData != null && playerData.hasHarpoonDash))
            {
                SetMinimumCount(counts, "Clawline", 1);
            }
            if (state.canUseNeedolin ||
                (playerData != null && playerData.hasNeedolin))
            {
                SetMinimumCount(counts, "Needolin", 1);
            }
        }

        private static void AddNativeEquipmentState(
            Dictionary<string, int> counts,
            SaveState state
        )
        {
            bool needsTools = !state.IsRandomized(ItemType.Tool);
            bool needsCompass = !state.IsRandomized(ItemType.Compass);
            bool needsSpells = !state.IsRandomized(ItemType.Spell);
            bool needsCrests = !state.IsRandomized(ItemType.Crest);
            if (!needsTools && !needsCompass && !needsSpells && !needsCrests)
            {
                return;
            }

            try
            {
                if (needsTools || needsCompass || needsSpells)
                {
                    foreach (ToolItem tool in
                        Resources.FindObjectsOfTypeAll<ToolItem>())
                    {
                        if (tool == null || !tool.IsUnlocked)
                        {
                            continue;
                        }

                        ItemType itemType = Patches.ToolPatches.GetRandomizedItemType(tool);
                        if (state.IsRandomized(itemType))
                        {
                            continue;
                        }

                        SetMinimumCount(
                            counts,
                            (
                                itemType == ItemType.Spell
                                    ? "Spell: "
                                    : "Tool: "
                            ) + tool.name,
                            1
                        );
                    }
                }

                if (needsCrests)
                {
                    foreach (ToolCrest crest in
                        ToolItemManager.GetAllCrests())
                    {
                        if (crest != null &&
                            crest.IsBaseVersion &&
                            crest.IsUnlocked)
                        {
                            SetMinimumCount(
                                counts,
                                CrestNames.GetItemNameFromInternal(
                                    crest.name
                                ),
                                1
                            );
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                RandomizerPlugin.Log?.LogDebug(
                    "[RANDOMIZER] Native equipment was not ready for " +
                    "check-map logic: " + ex.Message
                );
            }
        }

        private static void AddNativeWorldState(
            Dictionary<string, int> counts,
            SaveState state
        )
        {
            bool needsNativeWorldState =
                !state.IsRandomized(ItemType.MaskShard) ||
                !state.IsRandomized(ItemType.SpoolFragment) ||
                !state.IsRandomized(ItemType.SilkHeart) ||
                !state.IsRandomized(ItemType.Map) ||
                !state.IsRandomized(ItemType.Flea) ||
                !state.IsRandomized(ItemType.Bellway) ||
                !state.IsRandomized(ItemType.Ventrica) ||
                !state.IsRandomized(ItemType.BellShrine);
            if (!needsNativeWorldState)
            {
                return;
            }

            PlayerData playerData = PlayerData.instance;
            if (playerData == null)
            {
                return;
            }

            if (!state.IsRandomized(ItemType.MaskShard))
            {
                int shards = Math.Max(0, Math.Min(20,
                    (playerData.maxHealthBase - 5) * 4 + playerData.heartPieces));
                counts["Mask Shard"] = shards;
            }

            if (!state.IsRandomized(ItemType.SpoolFragment))
                counts["Spool Fragment"] = Math.Max(0, Math.Min(18,
                    (playerData.silkMax - 9) * 2 + playerData.silkSpoolParts));

            if (!state.IsRandomized(ItemType.SilkHeart))
            {
                int silkHeartCount = Math.Max(
                    0,
                    Math.Min(3, playerData.silkRegenMax)
                );
                SetMinimumCount(
                    counts,
                    "Progressive Silkheart",
                    silkHeartCount
                );
            }

            if (!state.IsRandomized(ItemType.Map))
            {
                AddNativeMaps(counts, playerData);
            }
            if (!state.IsRandomized(ItemType.Flea))
            {
                AddNativeFleas(counts, playerData);
            }
            if (!state.IsRandomized(ItemType.Bellway))
            {
                AddNativeBellways(counts, playerData);
            }
            if (!state.IsRandomized(ItemType.Ventrica))
            {
                AddNativeVentrica(counts, playerData);
            }
            if (!state.IsRandomized(ItemType.BellShrine))
            {
                AddNativeBellShrines(counts, playerData);
            }
        }

        private static void AddNativeBellShrines(
            Dictionary<string, int> counts,
            PlayerData playerData
        )
        {
            SetIfTrue(
                counts,
                "Bell: The Marrow",
                playerData.bellShrineBoneForest
            );
            SetIfTrue(
                counts,
                "Bell: Deep Docks",
                playerData.bellShrineWilds
            );
            SetIfTrue(
                counts,
                "Bell: Greymoor",
                playerData.bellShrineGreymoor
            );
            SetIfTrue(
                counts,
                "Bell: Shellwood",
                playerData.bellShrineShellwood
            );
            SetIfTrue(
                counts,
                "Bell: Bellhart",
                playerData.bellShrineBellhart
            );
        }

        private static void AddNativeMaps(
            Dictionary<string, int> counts,
            PlayerData playerData
        )
        {
            SetIfTrue(counts, "Map: Mosslands", playerData.HasMossGrottoMap);
            SetIfTrue(counts, "Map: The Marrow", playerData.HasBoneforestMap);
            SetIfTrue(counts, "Map: Deep Docks", playerData.HasDocksMap);
            SetIfTrue(counts, "Map: Far Fields", playerData.HasWildsMap);
            SetIfTrue(counts, "Map: Wormways", playerData.HasCrawlMap);
            SetIfTrue(
                counts,
                "Map: Hunter's March",
                playerData.HasHuntersNestMap
            );
            SetIfTrue(counts, "Map: Greymoor", playerData.HasGreymoorMap);
            SetIfTrue(counts, "Map: Bellhart", playerData.HasBellhartMap);
            SetIfTrue(counts, "Map: Shellwood", playerData.HasShellwoodMap);
            SetIfTrue(
                counts,
                "Map: Blasted Steps",
                playerData.HasJudgeStepsMap
            );
            SetIfTrue(
                counts,
                "Map: Sinner's Road",
                playerData.HasDustpensMap
            );
            SetIfTrue(counts, "Map: Mount Fay", playerData.HasPeakMap);
            SetIfTrue(
                counts,
                "Map: Sands of Karak",
                playerData.HasCoralMap
            );
            SetIfTrue(counts, "Map: Bilewater", playerData.HasSwampMap);
        }

        private static void AddNativeFleas(
            Dictionary<string, int> counts,
            PlayerData playerData
        )
        {
            SetMinimumCount(counts, "Flea", Math.Max(0, Math.Min(27, playerData.SavedFleasCount)));
            SetIfTrue(
                counts,
                "Flea (Kratt)",
                playerData.CaravanLechSaved
            );
            SetIfTrue(
                counts,
                "Flea (Vog)",
                playerData.MetTroupeHunterWild
            );
            SetIfTrue(
                counts,
                "Flea (Huge Flea)",
                playerData.tamedGiantFlea
            );
        }

        private static void AddNativeBellways(
            Dictionary<string, int> counts,
            PlayerData playerData
        )
        {
            SetIfTrue(
                counts,
                "Bellway: Deep Docks",
                playerData.UnlockedDocksStation
            );
            SetIfTrue(
                counts,
                "Bellway: Far Fields",
                playerData.UnlockedBoneforestEastStation
            );
            SetIfTrue(
                counts,
                "Bellway: Greymoor",
                playerData.UnlockedGreymoorStation
            );
            SetIfTrue(
                counts,
                "Bellway: Bellhart",
                playerData.UnlockedBelltownStation
            );
            SetIfTrue(
                counts,
                "Bellway: Blasted Steps",
                playerData.UnlockedCoralTowerStation
            );
            SetIfTrue(
                counts,
                "Bellway: Grand Bellway",
                playerData.UnlockedCityStation
            );
            SetIfTrue(
                counts,
                "Bellway: The Slab",
                playerData.UnlockedPeakStation
            );
            SetIfTrue(
                counts,
                "Bellway: Shellwood",
                playerData.UnlockedShellwoodStation
            );
            SetIfTrue(
                counts,
                "Bellway: Bilewater",
                playerData.UnlockedShadowStation
            );
            SetIfTrue(
                counts,
                "Bellway: Putrified Ducts",
                playerData.UnlockedAqueductStation
            );
        }

        private static void AddNativeVentrica(
            Dictionary<string, int> counts,
            PlayerData playerData
        )
        {
            SetIfTrue(
                counts,
                "Ventrica: Choral Chambers",
                playerData.UnlockedSongTube
            );
            SetIfTrue(
                counts,
                "Ventrica: Underworks",
                playerData.UnlockedUnderTube
            );
            SetIfTrue(
                counts,
                "Ventrica: Grand Bellway",
                playerData.UnlockedCityBellwayTube
            );
            SetIfTrue(
                counts,
                "Ventrica: High Halls",
                playerData.UnlockedHangTube
            );
            SetIfTrue(
                counts,
                "Ventrica: Songclave",
                playerData.UnlockedEnclaveTube
            );
            SetIfTrue(
                counts,
                "Ventrica: Memorium",
                playerData.UnlockedArboriumTube
            );
        }

        private static int CountItem(
            IReadOnlyDictionary<string, int> counts,
            string itemName
        )
        {
            if (counts == null || string.IsNullOrWhiteSpace(itemName))
            {
                return 0;
            }
            string canonicalName =
                ItemSet.GetCanonicalItemName(itemName);
            return counts.TryGetValue(canonicalName, out int count)
                ? count
                : 0;
        }

        private static void AddCount(
            Dictionary<string, int> counts,
            string itemName,
            int count
        )
        {
            if (counts == null || string.IsNullOrWhiteSpace(itemName) ||
                count <= 0)
            {
                return;
            }
            string canonicalName =
                ItemSet.GetCanonicalItemName(itemName);
            counts.TryGetValue(canonicalName, out int previousCount);
            counts[canonicalName] = previousCount + count;
        }

        private static void SetMinimumCount(
            Dictionary<string, int> counts,
            string itemName,
            int count
        )
        {
            if (counts == null || string.IsNullOrWhiteSpace(itemName) ||
                count <= 0)
            {
                return;
            }
            string canonicalName =
                ItemSet.GetCanonicalItemName(itemName);
            counts.TryGetValue(canonicalName, out int previousCount);
            counts[canonicalName] = Math.Max(previousCount, count);
        }

        private static void SetIfTrue(
            Dictionary<string, int> counts,
            string itemName,
            bool isAvailable
        )
        {
            if (isAvailable)
            {
                SetMinimumCount(counts, itemName, 1);
            }
        }
    }
}
