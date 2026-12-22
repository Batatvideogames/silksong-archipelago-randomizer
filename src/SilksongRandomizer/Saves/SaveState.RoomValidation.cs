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
        private bool TryGetRandomizationModeMismatch(
            Archipelago archipelago,
            out string optionName,
            out RandomizationMode savedMode,
            out RandomizationMode roomMode
        )
        {
            optionName = string.Empty;
            savedMode = RandomizationMode.Anywhere;
            roomMode = RandomizationMode.Anywhere;
            if (archipelago == null)
            {
                return false;
            }

            Tuple<string, RandomizationMode, RandomizationMode>[] modes =
            {
                Tuple.Create("quill_randomization", quillRandomization, archipelago.QuillRandomization),
                Tuple.Create("compass_randomization", compassRandomization, archipelago.CompassRandomization),
                Tuple.Create("skill_randomization", skillRandomization, archipelago.SkillRandomization),
                Tuple.Create("tool_randomization", toolRandomization, archipelago.ToolRandomization),
                Tuple.Create("silk_skill_randomization", silkSkillRandomization, archipelago.SilkSkillRandomization),
                Tuple.Create("crest_randomization", crestRandomization, archipelago.CrestRandomization),
                Tuple.Create("eva_randomization", evaRandomization, archipelago.EvaRandomization),
                Tuple.Create("soul_randomization", soulRandomization, archipelago.SoulRandomization),
                Tuple.Create("old_heart_randomization", oldHeartRandomization, archipelago.OldHeartRandomization),
                Tuple.Create("everbloom_randomization", everbloomRandomization, archipelago.EverbloomRandomization),
                Tuple.Create("memento_randomization", mementoRandomization, archipelago.MementoRandomization),
                Tuple.Create("farsight_randomization", farsightRandomization, archipelago.FarsightRandomization),
                Tuple.Create("bellhome_randomization", bellhomeRandomization, archipelago.BellhomeRandomization),
                Tuple.Create("cogheart_piece_randomization", cogheartPieceRandomization, archipelago.CogheartPieceRandomization),
                Tuple.Create("quest_collectible_randomization", questCollectibleRandomization, archipelago.QuestCollectibleRandomization),
                Tuple.Create("materium_randomization", materiumRandomization, archipelago.MateriumRandomization),
                Tuple.Create("twisted_bud_randomization", twistedBudRandomization, archipelago.TwistedBudRandomization),
                Tuple.Create("flea_randomization", fleaRandomization, archipelago.FleaRandomization),
                Tuple.Create("crest_slot_randomization", crestSlotRandomization, archipelago.CrestSlotRandomization),
                Tuple.Create("mask_shard_randomization", maskShardRandomization, archipelago.MaskShardRandomization),
                Tuple.Create("spool_fragment_randomization", spoolFragmentRandomization, archipelago.SpoolFragmentRandomization),
                Tuple.Create("silk_heart_randomization", silkHeartRandomization, archipelago.SilkHeartRandomization),
                Tuple.Create("bellway_randomization", bellwayRandomization, archipelago.BellwayRandomization),
                Tuple.Create("ventrica_randomization", ventricaRandomization, archipelago.VentricaRandomization),
                Tuple.Create("map_randomization", mapRandomization, archipelago.MapRandomization),
                Tuple.Create("needle_upgrade_randomization", needleUpgradeRandomization, archipelago.NeedleUpgradeRandomization),
                Tuple.Create("pale_oil_randomization", paleOilRandomization, archipelago.PaleOilRandomization),
                Tuple.Create("melody_randomization", melodyRandomization, archipelago.MelodyRandomization),
                Tuple.Create("pin_randomization", pinRandomization, archipelago.PinRandomization),
                Tuple.Create("relic_randomization", relicRandomization, archipelago.RelicRandomization),
                Tuple.Create("crafting_kit_randomization", craftingKitRandomization, archipelago.CraftingKitRandomization),
                Tuple.Create("minor_pickup_randomization", minorPickupRandomization, archipelago.MinorPickupRandomization),
                Tuple.Create("lore_tablet_randomization", loreTabletRandomization, archipelago.LoreTabletRandomization),
                Tuple.Create("simple_key_randomization", simpleKeyRandomization, archipelago.SimpleKeyRandomization),
                Tuple.Create("memory_locket_randomization", memoryLocketRandomization, archipelago.MemoryLocketRandomization),
                Tuple.Create("craftmetal_randomization", craftmetalRandomization, archipelago.CraftmetalRandomization),
                Tuple.Create("mossberry_randomization", mossberryRandomization, archipelago.MossberryRandomization),
                Tuple.Create("pollip_heart_randomization", pollipHeartRandomization, archipelago.PollipHeartRandomization),
                Tuple.Create("silkeater_randomization", silkeaterRandomization, archipelago.SilkeaterRandomization),
                Tuple.Create("major_key_randomization", majorKeyRandomization, archipelago.MajorKeyRandomization),
                Tuple.Create("tool_pouch_randomization", toolPouchRandomization, archipelago.ToolPouchRandomization),
                Tuple.Create("boss_sanity", bossSanity, archipelago.BossSanity),
                Tuple.Create("journal_randomization", journalRandomization, archipelago.JournalRandomization),
                Tuple.Create("bell_shrine_sanity", bellShrineSanity, archipelago.BellShrineSanity),
                Tuple.Create("wish_sanity", questSanityMode, archipelago.QuestSanity),
            };

            foreach (Tuple<string, RandomizationMode, RandomizationMode> mode in modes)
            {
                if (mode.Item2 == mode.Item3)
                {
                    continue;
                }

                optionName = mode.Item1;
                savedMode = mode.Item2;
                roomMode = mode.Item3;
                return true;
            }

            return false;
        }

        private bool TryGetPurchasePriceModeMismatch(
            Archipelago archipelago,
            out string optionName,
            out string savedMode,
            out string roomMode
        )
        {
            optionName = string.Empty;
            savedMode = string.Empty;
            roomMode = string.Empty;
            if (archipelago == null)
            {
                return false;
            }

            Tuple<string, string, string>[] modes =
            {
                Tuple.Create("normal_shop_prices", normalShopPrices, archipelago.NormalShopPrices),
                Tuple.Create("bellway_prices", bellwayPrices, archipelago.BellwayPrices),
                Tuple.Create("ventrica_prices", ventricaPrices, archipelago.VentricaPrices),
                Tuple.Create("bench_prices", benchPrices, archipelago.BenchPrices),
                Tuple.Create("miscellaneous_prices", miscellaneousPrices, archipelago.MiscellaneousPrices),
                Tuple.Create("map_prices", mapPrices, archipelago.MapPrices),
                Tuple.Create("pin_prices", pinPrices, archipelago.PinPrices),
                Tuple.Create("upgrade_prices", upgradePrices, archipelago.UpgradePrices),
                Tuple.Create("donation_prices", donationPrices, archipelago.DonationPrices),
                Tuple.Create("vog_hint_prices", vogHintPrices, archipelago.VogHintPrices),
            };
            foreach (Tuple<string, string, string> mode in modes)
            {
                if (string.Equals(
                        mode.Item2,
                        mode.Item3,
                        StringComparison.Ordinal
                    ))
                {
                    continue;
                }

                optionName = mode.Item1;
                savedMode = mode.Item2;
                roomMode = mode.Item3;
                return true;
            }
            return false;
        }

        public string GetRoomMismatchMessage(Archipelago archipelago)
        {
            bool roomIdentityMatches = archipelago != null &&
                string.Equals(roomSeed, archipelago.RoomSeed, StringComparison.Ordinal) &&
                team == archipelago.Team &&
                slot == archipelago.Slot;

            if (roomIdentityMatches &&
                !string.Equals(
                    worldVersion,
                    archipelago.WorldVersion,
                    StringComparison.Ordinal
                ))
            {
                return "This randomizer save uses APWorld version '" +
                       (string.IsNullOrWhiteSpace(worldVersion)
                           ? "missing"
                           : worldVersion) +
                       "', but the current slot uses '" +
                       (string.IsNullOrWhiteSpace(archipelago.WorldVersion)
                           ? "missing"
                           : archipelago.WorldVersion) +
                       "'. Generate a new seed with the current APWorld and " +
                       "start a new randomizer save.";
            }

            if (roomIdentityMatches && (gameMode != archipelago.GameMode ||
                !steelSoulSites.SequenceEqual(archipelago.SteelSoulSites)))
                return "This save uses different game mode or resting site settings than the connected slot.";

            if (roomIdentityMatches &&
                !string.Equals(goal, archipelago.Goal, StringComparison.Ordinal))
            {
                return "This randomizer save uses AP goal '" +
                       (string.IsNullOrWhiteSpace(goal) ? "missing" : goal) +
                       "', but the current slot uses '" +
                       (string.IsNullOrWhiteSpace(archipelago.Goal)
                           ? "missing"
                           : archipelago.Goal) +
                       "'. Start or load the save created for this slot's goal.";
            }

            if (roomIdentityMatches &&
                !string.Equals(
                    spellingBeePhrase,
                    archipelago.SpellingBeePhrase,
                    StringComparison.Ordinal
                ))
            {
                return "This randomizer save uses spelling_bee_phrase '" +
                       spellingBeePhrase +
                       "', but the current slot uses '" +
                       archipelago.SpellingBeePhrase +
                       "'. Start or load the save created for this slot's settings.";
            }

            if (roomIdentityMatches &&
                string.Equals(
                    goal,
                    Archipelago.FleaHuntGoal,
                    StringComparison.Ordinal
                ) &&
                fleaHuntGoalCount != archipelago.FleaHuntGoalCount)
            {
                return "This randomizer save uses flea_hunt_count '" +
                       fleaHuntGoalCount +
                       "', but the current slot uses '" +
                       archipelago.FleaHuntGoalCount +
                       "'. Start or load the save created for this slot's settings.";
            }

            if (roomIdentityMatches &&
                !string.Equals(
                    startingLocation,
                    archipelago.StartingLocation,
                    StringComparison.Ordinal
                ))
            {
                return "This randomizer save uses starting location '" +
                       (string.IsNullOrWhiteSpace(startingLocation)
                           ? "missing"
                           : startingLocation) +
                       "', but the current slot uses '" +
                       (archipelago == null ||
                        string.IsNullOrWhiteSpace(archipelago.StartingLocation)
                           ? "missing"
                           : archipelago.StartingLocation) +
                       "'. Start or load the save created for this slot's settings.";
            }

            if (roomIdentityMatches &&
                !string.Equals(
                    startingCrest,
                    archipelago.StartingCrest,
                    StringComparison.Ordinal
                ))
            {
                return "This randomizer save uses starting crest '" +
                       (string.IsNullOrWhiteSpace(startingCrest)
                           ? "missing"
                           : startingCrest) +
                       "', but the current slot uses '" +
                       (archipelago == null ||
                        string.IsNullOrWhiteSpace(archipelago.StartingCrest)
                           ? "missing"
                           : archipelago.StartingCrest) +
                       "'. Start or load the save created for this slot's settings.";
            }

            if (roomIdentityMatches &&
                splitDashAndSprint != archipelago.SplitDashAndSprint)
            {
                return "This randomizer save uses split_dash_and_sprint '" +
                       splitDashAndSprint.ToString().ToLowerInvariant() +
                       "', but the current slot uses '" +
                       archipelago.SplitDashAndSprint
                           .ToString()
                           .ToLowerInvariant() +
                       "'. Start or load the save created for this slot's settings.";
            }

            if (roomIdentityMatches &&
                ledgegrabAbilityRando !=
                    archipelago.LedgegrabAbilityRando)
            {
                return GetBooleanSettingMismatchMessage(
                    "ledgegrab_ability_rando",
                    ledgegrabAbilityRando,
                    archipelago.LedgegrabAbilityRando
                );
            }

            if (roomIdentityMatches &&
                swimAbilityRando != archipelago.SwimAbilityRando)
            {
                return GetBooleanSettingMismatchMessage(
                    "swim_ability_rando",
                    swimAbilityRando,
                    archipelago.SwimAbilityRando
                );
            }

            if (roomIdentityMatches && bindRandomization != archipelago.BindRandomization)
                return "The save and room use different Bind Randomization settings.";

            if (roomIdentityMatches &&
                startWithMaps != archipelago.StartWithMaps)
            {
                return GetBooleanSettingMismatchMessage(
                    "start_with_maps",
                    startWithMaps,
                    archipelago.StartWithMaps
                );
            }

            if (roomIdentityMatches &&
                startFullyMapped != archipelago.StartFullyMapped)
            {
                return GetBooleanSettingMismatchMessage(
                    "start_fully_mapped",
                    startFullyMapped,
                    archipelago.StartFullyMapped
                );
            }

            if (roomIdentityMatches &&
                automaticCompass != archipelago.AutomaticCompass)
            {
                return GetBooleanSettingMismatchMessage(
                    "automatic_compass",
                    automaticCompass,
                    archipelago.AutomaticCompass
                );
            }

            if (roomIdentityMatches &&
                randomizedBellMarkers !=
                    archipelago.RandomizedBellMarkers)
            {
                return GetBooleanSettingMismatchMessage(
                    "randomized_bell_markers",
                    randomizedBellMarkers,
                    archipelago.RandomizedBellMarkers
                );
            }

            if (roomIdentityMatches &&
                randomizedMelodyMarkers !=
                    archipelago.RandomizedMelodyMarkers)
            {
                return GetBooleanSettingMismatchMessage(
                    "randomized_melody_markers",
                    randomizedMelodyMarkers,
                    archipelago.RandomizedMelodyMarkers
                );
            }

            if (roomIdentityMatches &&
                vogHintSettingsBound &&
                !VogHintSettingsMatch(archipelago))
            {
                return "This randomizer save uses a different Vog hint " +
                       "plan than the current slot. Start or load the save " +
                       "created for this slot's settings.";
            }

            if (roomIdentityMatches &&
                !string.Equals(
                    bellwayAccess,
                    archipelago.BellwayAccess,
                    StringComparison.Ordinal
                ))
            {
                return GetBooleanSettingMismatchMessage(
                    "bellways_require_bell_beast",
                    !AllowsBellwaysBeforeBellBeast,
                    archipelago.BellwayAccess == Archipelago.BellwayAccessBellBeastRequired
                );
            }

            if (roomIdentityMatches &&
                !string.Equals(
                    trailsEndRequirement,
                    archipelago.TrailsEndRequirement,
                    StringComparison.Ordinal
                ))
            {
                return "This randomizer save uses trails_end_requirement '" +
                       trailsEndRequirement +
                       "', but the current slot uses '" +
                       archipelago.TrailsEndRequirement +
                       "'. Start or load the save created for this slot's settings.";
            }

            if (roomIdentityMatches &&
                !string.Equals(
                    enemyRosaryMultiplier,
                    archipelago.EnemyRosaryMultiplier,
                    StringComparison.Ordinal
                ))
            {
                return "This randomizer save uses enemy_rosary_multiplier '" +
                       enemyRosaryMultiplier +
                       "', but the current slot uses '" +
                       archipelago.EnemyRosaryMultiplier +
                       "'. Start or load the save created for this slot's settings.";
            }

            if (roomIdentityMatches &&
                !string.Equals(
                    enemyShardMultiplier,
                    archipelago.EnemyShardMultiplier,
                    StringComparison.Ordinal
                ))
            {
                return "This randomizer save uses enemy_shard_multiplier '" +
                       enemyShardMultiplier +
                       "', but the current slot uses '" +
                       archipelago.EnemyShardMultiplier +
                       "'. Start or load the save created for this slot's settings.";
            }

            if (roomIdentityMatches &&
                TryGetPurchasePriceModeMismatch(
                    archipelago,
                    out string priceOption,
                    out string savedPriceMode,
                    out string roomPriceMode
                ))
            {
                return "This randomizer save uses " + priceOption +
                       " '" + savedPriceMode +
                       "', but the current slot uses '" +
                       roomPriceMode +
                       "'. Start or load the save created for this slot's settings.";
            }

            if (roomIdentityMatches &&
                !PurchasePriceSettingsMatch(archipelago))
            {
                return "This randomizer save's resolved purchase prices " +
                       "do not match the current slot. Start or load the " +
                       "save created for this slot's settings.";
            }

            if (roomIdentityMatches && NpcSoulState.NormalizeConfiguration(npcSoulsJson) != archipelago.NpcSoulsJson)
                return "This save uses different NPC Souls settings.";
            if (roomIdentityMatches && EnemySoulState.NormalizeConfiguration(enemySoulsJson) != archipelago.EnemySoulsJson)
                return "This save uses different Enemy Souls settings.";
            if (roomIdentityMatches && BossSoulState.NormalizeConfiguration(bossSoulsJson) != archipelago.BossSoulsJson)
                return "This save uses different Boss Souls settings.";
            if (roomIdentityMatches && divingBellKeyRandomization != archipelago.DivingBellKeyRandomization)
                return GetBooleanSettingMismatchMessage("diving_bell_key_randomization", divingBellKeyRandomization, archipelago.DivingBellKeyRandomization);
            if (roomIdentityMatches && fishSanity != archipelago.FishSanity)
                return GetBooleanSettingMismatchMessage("fish_sanity", fishSanity, archipelago.FishSanity);
            if (roomIdentityMatches && trapDisguises != archipelago.TrapDisguises)
            {
                return GetBooleanSettingMismatchMessage("trap_disguises", trapDisguises, archipelago.TrapDisguises);
            }

            if (roomIdentityMatches &&
                fasterDialogue != archipelago.FasterDialogue)
            {
                return GetBooleanSettingMismatchMessage(
                    "faster_dialogue",
                    fasterDialogue,
                    archipelago.FasterDialogue
                );
            }

            if (roomIdentityMatches &&
                alphabetMode != archipelago.AlphabetMode)
            {
                return GetBooleanSettingMismatchMessage(
                    "alphabet_mode",
                    alphabetMode,
                    archipelago.AlphabetMode
                );
            }

            if (roomIdentityMatches &&
                knockbackLink != archipelago.KnockbackLink)
            {
                return GetBooleanSettingMismatchMessage(
                    "knockback_link", knockbackLink, archipelago.KnockbackLink);
            }

            if (roomIdentityMatches &&
                silkLink != archipelago.SilkLink)
            {
                return GetBooleanSettingMismatchMessage(
                    "silk_link",
                    silkLink,
                    archipelago.SilkLink
                );
            }

            if (roomIdentityMatches &&
                rosaryLink != archipelago.RosaryLink)
            {
                return GetBooleanSettingMismatchMessage(
                    "rosary_link",
                    rosaryLink,
                    archipelago.RosaryLink
                );
            }

            if (roomIdentityMatches &&
                shellShardLink != archipelago.ShellShardLink)
            {
                return GetBooleanSettingMismatchMessage(
                    "shell_shard_link",
                    shellShardLink,
                    archipelago.ShellShardLink
                );
            }

            if (roomIdentityMatches &&
                individualRelicTurnIns !=
                    archipelago.IndividualRelicTurnIns)
            {
                return GetBooleanSettingMismatchMessage(
                    "individual_relic_turn_ins",
                    individualRelicTurnIns,
                    archipelago.IndividualRelicTurnIns
                );
            }

            if (roomIdentityMatches &&
                TryGetRandomizationModeMismatch(
                    archipelago,
                    out string optionName,
                    out RandomizationMode savedMode,
                    out RandomizationMode roomMode
                ))
            {
                return "This randomizer save uses " + optionName + " '" +
                       savedMode.ToString().ToLowerInvariant() +
                       "', but the current slot uses '" +
                       roomMode.ToString().ToLowerInvariant() +
                       "'. Start or load the save created for this slot's settings.";
            }

            string savedSlot = string.IsNullOrWhiteSpace(slotName) ? slot.ToString() : slotName;
            string currentSlot = archipelago == null || string.IsNullOrWhiteSpace(archipelago.SlotName)
                ? "unknown"
                : archipelago.SlotName;

            return "This randomizer save belongs to AP seed '" + roomSeed +
                   "', slot '" + savedSlot + "', but the current connection is seed '" +
                   (archipelago == null ? "unknown" : archipelago.RoomSeed) +
                   "', slot '" + currentSlot + "'.";
        }

        private static string GetBooleanSettingMismatchMessage(
            string optionName,
            bool savedValue,
            bool roomValue
        )
        {
            return "This randomizer save uses " + optionName + " '" +
                   savedValue.ToString().ToLowerInvariant() +
                   "', but the current slot uses '" +
                   roomValue.ToString().ToLowerInvariant() +
                   "'. Start or load the save created for this slot's settings.";
        }
    }
}
