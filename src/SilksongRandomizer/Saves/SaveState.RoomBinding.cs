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
        public void BindToRoom(Archipelago archipelago)
        {
            if (archipelago == null || !archipelago.Connected)
            {
                return;
            }

            roomSeed = archipelago.RoomSeed ?? string.Empty;
            slotName = archipelago.SlotName ?? string.Empty;
            team = archipelago.Team;
            slot = archipelago.Slot;
            worldVersion = archipelago.WorldVersion ?? string.Empty;
            goal = archipelago.Goal ?? string.Empty;
            contentScope = archipelago.ContentScope ?? string.Empty;
            spellingBeePhrase =
                archipelago.SpellingBeePhrase ?? string.Empty;
            fleaHuntGoalCount = archipelago.FleaHuntGoalCount;
            startingLocation = archipelago.StartingLocation ?? string.Empty;
            startingCrest = archipelago.StartingCrest ?? string.Empty;
            gameMode = archipelago.GameMode;
            steelSoulSites = (string[])archipelago.SteelSoulSites.Clone();
            progressionShuffle = progressionShuffle ?? new ProgressionShuffleState();
            progressionShuffle.BindConfiguration(archipelago.ProgressionShuffleJson,
                roomSeed + ":" + team + ":" + slot);
            entranceLayoutJson = archipelago.EntranceLayoutJson;
            splitDashAndSprint = archipelago.SplitDashAndSprint;
            directionalClingGrip = archipelago.DirectionalClingGrip;
            directionalClawline = archipelago.DirectionalClawline;
            directionalSwiftStep = archipelago.DirectionalSwiftStep;
            swiftStepFirstRight = archipelago.SwiftStepFirstRight;
            directionalLedgeGrab = archipelago.DirectionalLedgeGrab;

            ledgegrabAbilityRando = archipelago.LedgegrabAbilityRando;
            swimAbilityRando = archipelago.SwimAbilityRando;
            bindRandomization = archipelago.BindRandomization;
            randomizeNeedleUpgrades =
                archipelago.NeedleUpgradeRandomization != RandomizationMode.Vanilla;
            startWithMaps = archipelago.StartWithMaps;
            startFullyMapped = archipelago.StartFullyMapped;
            automaticCompass = archipelago.AutomaticCompass;
            randomizedBellMarkers =
                archipelago.RandomizedBellMarkers;
            randomizedMelodyMarkers =
                archipelago.RandomizedMelodyMarkers;
            SetRandomizedItemMarkerLocations(
                archipelago.RandomizedItemMarkerLocations
            );
            SetCrestSlotItemFlags(archipelago.CrestSlotItemFlags);
            BindVogHintSettings(archipelago);
            bellwayAccess = archipelago.BellwayAccess;
            silkAndSoulPoints = archipelago.SilkAndSoulPoints;
            trailsEndRequirement = archipelago.TrailsEndRequirement;
            enemyRosaryMultiplier =
                archipelago.EnemyRosaryMultiplier;
            enemyShardMultiplier =
                archipelago.EnemyShardMultiplier;
            normalShopPrices = archipelago.NormalShopPrices;
            bellwayPrices = archipelago.BellwayPrices;
            ventricaPrices = archipelago.VentricaPrices;
            benchPrices = archipelago.BenchPrices;
            miscellaneousPrices = archipelago.MiscellaneousPrices;
            mapPrices = archipelago.MapPrices;
            pinPrices = archipelago.PinPrices;
            upgradePrices = archipelago.UpgradePrices;
            donationPrices = archipelago.DonationPrices;
            vogHintPrices = archipelago.VogHintPrices;
            SetPurchasePrices(archipelago.PurchasePrices);
            trapDisguises = archipelago.TrapDisguises;
            divingBellKeyRandomization = archipelago.DivingBellKeyRandomization;
            fasterDialogue = archipelago.FasterDialogue;
            fasterSilkheartAnimation = archipelago.FasterSilkheartAnimation;
            bossSoulsJson = archipelago.BossSoulsJson;
            npcSoulsJson = archipelago.NpcSoulsJson;
            enemySoulsJson = archipelago.EnemySoulsJson;
            alphabetMode = archipelago.AlphabetMode;
            deathLinkEnabled ??= archipelago.DeathLink;
            knockbackLink = archipelago.KnockbackLink;
            knockbackLinkEnabled ??= archipelago.KnockbackLink;
            silkLink = archipelago.SilkLink;
            rosaryLink = archipelago.RosaryLink;
            shellShardLink = archipelago.ShellShardLink;
            individualRelicTurnIns =
                archipelago.IndividualRelicTurnIns;
            mapLogicPayloadJson =
                archipelago.MapLogicPayloadJson ?? string.Empty;
            PrimeMapLogicPayloadCompression();
            MapLogicEvaluator.PreparePayload(this);
            quillRandomization = archipelago.QuillRandomization;
            compassRandomization = archipelago.CompassRandomization;
            skillRandomization = archipelago.SkillRandomization;
            toolRandomization = archipelago.ToolRandomization;
            silkSkillRandomization = archipelago.SilkSkillRandomization;
            crestRandomization = archipelago.CrestRandomization;
            evaRandomization = archipelago.EvaRandomization;
            soulRandomization = archipelago.SoulRandomization;
            oldHeartRandomization = archipelago.OldHeartRandomization;
            everbloomRandomization = archipelago.EverbloomRandomization;
            mementoRandomization = archipelago.MementoRandomization;
            farsightRandomization = archipelago.FarsightRandomization;
            bellhomeRandomization = archipelago.BellhomeRandomization;
            cogheartPieceRandomization = archipelago.CogheartPieceRandomization;
            questCollectibleRandomization = archipelago.QuestCollectibleRandomization;
            materiumRandomization = archipelago.MateriumRandomization;
            twistedBudRandomization = archipelago.TwistedBudRandomization;
            fleaRandomization = archipelago.FleaRandomization;
            crestSlotRandomization = archipelago.CrestSlotRandomization;
            maskShardRandomization = archipelago.MaskShardRandomization;
            spoolFragmentRandomization = archipelago.SpoolFragmentRandomization;
            silkHeartRandomization = archipelago.SilkHeartRandomization;
            bellwayRandomization = archipelago.BellwayRandomization;
            ventricaRandomization = archipelago.VentricaRandomization;
            mapRandomization = archipelago.MapRandomization;
            needleUpgradeRandomization = archipelago.NeedleUpgradeRandomization;
            paleOilRandomization = archipelago.PaleOilRandomization;
            melodyRandomization = archipelago.MelodyRandomization;
            pinRandomization = archipelago.PinRandomization;
            relicRandomization = archipelago.RelicRandomization;
            craftingKitRandomization = archipelago.CraftingKitRandomization;
            minorPickupRandomization = archipelago.MinorPickupRandomization;
            loreTabletRandomization = archipelago.LoreTabletRandomization;
            simpleKeyRandomization = archipelago.SimpleKeyRandomization;
            memoryLocketRandomization = archipelago.MemoryLocketRandomization;
            craftmetalRandomization = archipelago.CraftmetalRandomization;
            mossberryRandomization = archipelago.MossberryRandomization;
            pollipHeartRandomization = archipelago.PollipHeartRandomization;
            silkeaterRandomization = archipelago.SilkeaterRandomization;
            majorKeyRandomization = archipelago.MajorKeyRandomization;
            toolPouchRandomization = archipelago.ToolPouchRandomization;
            bossSanity = archipelago.BossSanity;
            journalRandomization = archipelago.JournalRandomization;
            fishSanity = archipelago.FishSanity;
            bellShrineSanity = archipelago.BellShrineSanity;
            questSanityMode = archipelago.QuestSanity;
            SetRoomLocationNames(archipelago.GetRoomLocationNames());
            schemaVersion = CurrentSchemaVersion;
        }

        public bool MatchesRoom(Archipelago archipelago)
        {
            if (!IsRoomBound || archipelago == null)
            {
                return true;
            }

            return string.Equals(roomSeed, archipelago.RoomSeed, StringComparison.Ordinal) &&
                   team == archipelago.Team &&
                   slot == archipelago.Slot &&
                   string.Equals(
                       worldVersion,
                       archipelago.WorldVersion,
                       StringComparison.Ordinal
                   ) &&
                   string.Equals(goal, archipelago.Goal, StringComparison.Ordinal) &&
                   string.Equals(
                       spellingBeePhrase,
                       archipelago.SpellingBeePhrase,
                       StringComparison.Ordinal
                   ) &&
                   (
                       !string.Equals(
                           goal,
                           Archipelago.FleaHuntGoal,
                           StringComparison.Ordinal
                       ) ||
                       fleaHuntGoalCount == archipelago.FleaHuntGoalCount
                   ) &&
                   string.Equals(
                       startingLocation,
                       archipelago.StartingLocation,
                       StringComparison.Ordinal
                   ) &&
                   string.Equals(
                       startingCrest,
                       archipelago.StartingCrest,
                       StringComparison.Ordinal
                   ) &&
                   (progressionShuffle ?? new ProgressionShuffleState()).MatchesConfiguration(archipelago.ProgressionShuffleJson) &&
                   string.Equals(entranceLayoutJson, archipelago.EntranceLayoutJson, StringComparison.Ordinal) &&
                   splitDashAndSprint == archipelago.SplitDashAndSprint &&
                   directionalClingGrip == archipelago.DirectionalClingGrip &&
                   directionalClawline == archipelago.DirectionalClawline &&
                   directionalSwiftStep == archipelago.DirectionalSwiftStep &&
                   swiftStepFirstRight == archipelago.SwiftStepFirstRight &&
                   directionalLedgeGrab == archipelago.DirectionalLedgeGrab &&

                   ledgegrabAbilityRando ==
                       archipelago.LedgegrabAbilityRando &&
                   swimAbilityRando == archipelago.SwimAbilityRando &&
                   bindRandomization == archipelago.BindRandomization &&
                   startWithMaps == archipelago.StartWithMaps &&
                   startFullyMapped == archipelago.StartFullyMapped &&
                   automaticCompass == archipelago.AutomaticCompass &&
                   randomizedBellMarkers ==
                       archipelago.RandomizedBellMarkers &&
                   randomizedMelodyMarkers ==
                       archipelago.RandomizedMelodyMarkers &&
                   (!vogHintSettingsBound ||
                    VogHintSettingsMatch(archipelago)) &&
                   string.Equals(
                       bellwayAccess,
                       archipelago.BellwayAccess,
                       StringComparison.Ordinal
                   ) &&
                   string.Equals(
                       trailsEndRequirement,
                       archipelago.TrailsEndRequirement,
                       StringComparison.Ordinal
                   ) &&
                   string.Equals(
                       enemyRosaryMultiplier,
                       archipelago.EnemyRosaryMultiplier,
                       StringComparison.Ordinal
                   ) &&
                   string.Equals(
                       enemyShardMultiplier,
                       archipelago.EnemyShardMultiplier,
                       StringComparison.Ordinal
                   ) &&
                   PurchasePriceSettingsMatch(archipelago) &&
                   trapDisguises == archipelago.TrapDisguises &&
                   divingBellKeyRandomization == archipelago.DivingBellKeyRandomization &&
                   fasterDialogue == archipelago.FasterDialogue &&
                   BossSoulState.NormalizeConfiguration(bossSoulsJson) == archipelago.BossSoulsJson &&
                   NpcSoulState.NormalizeConfiguration(npcSoulsJson) == archipelago.NpcSoulsJson &&
                   EnemySoulState.NormalizeConfiguration(enemySoulsJson) == archipelago.EnemySoulsJson &&
                   alphabetMode == archipelago.AlphabetMode &&
                    knockbackLink == archipelago.KnockbackLink &&
                    silkLink == archipelago.SilkLink &&
                    rosaryLink == archipelago.RosaryLink &&
                    shellShardLink == archipelago.ShellShardLink &&
                    individualRelicTurnIns ==
                        archipelago.IndividualRelicTurnIns &&
                   gameMode == archipelago.GameMode &&
                   steelSoulSites.SequenceEqual(archipelago.SteelSoulSites) &&
                   RandomizationModesMatch(archipelago);
        }

        internal void BindVogHintSettings(Archipelago archipelago)
        {
            if (archipelago == null)
            {
                return;
            }

            BindVogAreaHints(archipelago);
            vogHintSettingsBound = true;
        }

        private bool VogHintSettingsMatch(Archipelago archipelago)
        {
            return archipelago != null && VogAreaHintsMatch(archipelago);
        }

        private bool RandomizationModesMatch(Archipelago archipelago)
        {
            return !TryGetRandomizationModeMismatch(
                archipelago,
                out _,
                out _,
                out _
            );
        }
    }
}
