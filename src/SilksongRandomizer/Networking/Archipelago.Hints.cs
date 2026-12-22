using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.Enums;
using Archipelago.MultiClient.Net.Helpers;
using Archipelago.MultiClient.Net.MessageLog.Messages;
using Archipelago.MultiClient.Net.Models;
using Archipelago.MultiClient.Net.Packets;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using static SilksongRandomizer.SaveState;

namespace SilksongRandomizer
{
    public sealed partial class Archipelago
    {
        private sealed class HintScoutChannel
        {
            internal readonly SemaphoreSlim Gate =
                new SemaphoreSlim(1, 1);
            internal volatile bool Poisoned;
        }

        public HintData GetHint(string locationName)
        {
            if (!Connected || string.IsNullOrWhiteSpace(locationName))
            {
                return null;
            }
            locationName =
                LocationSet.GetCanonicalLocationName(locationName);

            Task<HintData> request = RequestHintAsync(locationName);

            if (request == null || !request.IsCompleted)
            {
                return null;
            }

            ReleaseHintRequest(locationName, request);

            if (request.IsCanceled || request.IsFaulted)
            {
                return null;
            }

            return request.GetAwaiter().GetResult();
        }

        internal Task<HintData> RequestHintAsync(string locationName)
        {
            if (!Connected || string.IsNullOrWhiteSpace(locationName))
            {
                return null;
            }

            locationName =
                LocationSet.GetCanonicalLocationName(locationName);
            lock (stateLock)
            {
                if (!pendingHints.TryGetValue(
                        locationName,
                        out Task<HintData> request))
                {
                    request = FetchHintAsync(
                        locationName,
                        HintCreationPolicy.CreateAndAnnounceOnce
                    );
                    pendingHints[locationName] = request;
                }

                return request;
            }
        }

        internal Task<Dictionary<string, HintData>> RequestHintsAsync(
            IEnumerable<string> locationNames,
            HintCreationPolicy hintCreationPolicy,
            string requestPurpose)
        {
            return FetchHintsAsync(
                locationNames,
                hintCreationPolicy,
                requestPurpose
            );
        }

        internal void ReleaseHintRequest(
            string locationName,
            Task<HintData> request)
        {
            if (request == null ||
                !request.IsCompleted ||
                string.IsNullOrWhiteSpace(locationName))
            {
                return;
            }

            locationName =
                LocationSet.GetCanonicalLocationName(locationName);
            lock (stateLock)
            {
                if (pendingHints.TryGetValue(
                        locationName,
                        out Task<HintData> currentRequest) &&
                    ReferenceEquals(currentRequest, request))
                {
                    pendingHints.Remove(locationName);
                }
            }
        }

        private async Task<HintData> FetchHintAsync(
            string locationName,
            HintCreationPolicy hintCreationPolicy
        )
        {
            Dictionary<string, HintData> hints = await FetchHintsAsync(
                new[] { locationName },
                hintCreationPolicy,
                "hint for " + locationName
            ).ConfigureAwait(false);
            string canonicalLocationName =
                LocationSet.GetCanonicalLocationName(locationName);
            return hints.TryGetValue(
                    canonicalLocationName,
                    out HintData hint
                )
                ? hint
                : null;
        }

        private async Task<Dictionary<string, HintData>> FetchHintsAsync(
            IEnumerable<string> locationNames,
            HintCreationPolicy hintCreationPolicy,
            string requestPurpose
        )
        {
            Dictionary<string, HintData> hints =
                new Dictionary<string, HintData>(
                    StringComparer.OrdinalIgnoreCase
                );
            if (!Connected || locationNames == null)
            {
                return hints;
            }

            HintScoutChannel scoutChannel = hintScoutChannel;
            if (scoutChannel.Poisoned)
            {
                RandomizerPlugin.Log?.LogWarning(
                    "[RANDOMIZER] Cannot scout " + requestPurpose +
                    " because a previous scout is still awaiting a response."
                );
                return hints;
            }

            bool gateAcquired = false;
            try
            {
                gateAcquired = await scoutChannel.Gate.WaitAsync(
                    HintScoutTimeoutMilliseconds
                ).ConfigureAwait(false);
                if (!gateAcquired)
                {
                    RandomizerPlugin.Log?.LogWarning(
                        "[RANDOMIZER] Timed out waiting to scout " +
                        requestPurpose + "."
                    );
                    return hints;
                }

                if (!ReferenceEquals(
                        scoutChannel,
                        hintScoutChannel
                    ) ||
                    scoutChannel.Poisoned ||
                    !Connected)
                {
                    return hints;
                }

                Dictionary<string, long> locations =
                    new Dictionary<string, long>(
                        StringComparer.OrdinalIgnoreCase
                    );
                foreach (string locationName in locationNames)
                {
                    string canonicalLocationName =
                        LocationSet.GetCanonicalLocationName(locationName);
                    if (string.IsNullOrWhiteSpace(
                            canonicalLocationName
                        ) ||
                        locations.ContainsKey(canonicalLocationName))
                    {
                        continue;
                    }

                    long locationId = GetLocationId(
                        canonicalLocationName
                    );
                    if (locationId >= 0)
                    {
                        locations.Add(
                            canonicalLocationName,
                            locationId
                        );
                    }
                    else
                    {
                        RandomizerPlugin.Log?.LogWarning(
                            "[RANDOMIZER] Could not resolve shop/hint " +
                            "location '" + canonicalLocationName +
                            "' while scouting " + requestPurpose + "."
                        );
                    }
                }

                if (locations.Count == 0)
                {
                    return hints;
                }

                Dictionary<long, ScoutedItemInfo> result;
                ArchipelagoSession requestSession;
                string requestSeed;
                int requestTeam;
                int requestSlot;
                requestSession = session;
                requestSeed = RoomSeed;
                requestTeam = Team;
                requestSlot = Slot;
                Task<Dictionary<long, ScoutedItemInfo>> scoutTask =
                    ScoutAfterCallbackAsync(
                        requestSession,
                        hintCreationPolicy,
                        locations.Values.Distinct().ToArray()
                    );
                Task completedTask = await Task.WhenAny(
                    scoutTask,
                    Task.Delay(HintScoutTimeoutMilliseconds)
                ).ConfigureAwait(false);
                if (!ReferenceEquals(completedTask, scoutTask))
                {
                    scoutChannel.Poisoned = true;
                    gateAcquired = false;
                    _ = ObservePoisonedScoutAsync(
                        scoutChannel,
                        scoutTask
                    );
                    RandomizerPlugin.Log?.LogWarning(
                        "[RANDOMIZER] Timed out scouting " +
                        requestPurpose + ". Waiting for the outstanding " +
                        "response before allowing another request."
                    );
                    return hints;
                }

                result = await scoutTask.ConfigureAwait(false);
                if (!IsSameHintSession(
                    requestSession,
                    requestSeed,
                    requestTeam,
                    requestSlot
                ))
                {
                    return hints;
                }

                if (result == null)
                {
                    return hints;
                }

                foreach (KeyValuePair<string, long> location in locations)
                {
                    if (result.TryGetValue(
                            location.Value,
                            out ScoutedItemInfo info
                        ) &&
                        info != null)
                    {
                        hints[location.Key] = CreateHintData(
                            location.Key,
                            info
                        );
                    }
                }
            }
            catch (Exception ex)
            {
                RandomizerPlugin.Log?.LogWarning(
                    "[RANDOMIZER] Failed to scout " + requestPurpose +
                    ": " + ex.Message
                );
            }
            finally
            {
                if (gateAcquired)
                {
                    scoutChannel.Gate.Release();
                }
            }

            return hints;
        }

        private static async Task<Dictionary<long, ScoutedItemInfo>> ScoutAfterCallbackAsync(
            ArchipelagoSession requestSession,
            HintCreationPolicy policy,
            long[] locationIds)
        {
            long[] availableIds = locationIds.Where(
                requestSession.Locations.AllLocations.Contains).ToArray();
            if (availableIds.Length == 0)
                return new Dictionary<long, ScoutedItemInfo>();

            var callbackFinished = new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            void OnPacket(ArchipelagoPacketBase packet)
            {
                if (packet is LocationInfoPacket ||
                    (packet is InvalidPacketPacket invalid &&
                     invalid.OriginalCmd == ArchipelagoPacketType.LocationScouts))
                    callbackFinished.TrySetResult(true);
            }

            requestSession.Socket.PacketReceived += OnPacket;
            try
            {
                Task<Dictionary<long, ScoutedItemInfo>> request =
                    requestSession.Locations.ScoutLocationsAsync(policy, availableIds);
                // This observer runs after the library clears its scout callback.
                await callbackFinished.Task.ConfigureAwait(false);
                return await request.ConfigureAwait(false);
            }
            finally
            {
                requestSession.Socket.PacketReceived -= OnPacket;
            }
        }

        private static async Task ObservePoisonedScoutAsync(
            HintScoutChannel scoutChannel,
            Task<Dictionary<long, ScoutedItemInfo>> scoutTask
        )
        {
            try
            {
                await scoutTask.ConfigureAwait(false);
            }
            catch
            {
                // Observe any later failure from the timed-out request
            }
            finally
            {
                scoutChannel.Poisoned = false;
                scoutChannel.Gate.Release();
            }
        }

        private bool IsSameHintSession(
            ArchipelagoSession requestSession,
            string requestSeed,
            int requestTeam,
            int requestSlot
        )
        {
            return Connected &&
                   ReferenceEquals(requestSession, session) &&
                   string.Equals(
                       requestSeed,
                       RoomSeed,
                       StringComparison.Ordinal
                   ) &&
                   requestTeam == Team &&
                   requestSlot == Slot;
        }

        private HintData CreateHintData(
            string locationName,
            ScoutedItemInfo info
        )
        {
            string itemName = string.IsNullOrWhiteSpace(info.ItemName)
                ? info.ItemDisplayName
                : info.ItemName;
            if (info.Player != null &&
                string.Equals(
                    info.Player.Game,
                    configuredGameName,
                    StringComparison.Ordinal))
            {
                itemName = ItemSet.GetCanonicalItemName(itemName);
            }

            string userName = null;
            if (info.Player != null)
            {
                userName = string.IsNullOrWhiteSpace(info.Player.Alias)
                    ? info.Player.Name
                    : info.Player.Alias;
            }

            return new HintData
            {
                locationName = locationName,
                user = userName,
                receivingPlayer = info.Player?.Slot ?? 0,
                item = itemName,
                game = info.Player?.Game,
                flags = info.Flags
            };
        }

        private void TrackOfficialHints()
        {
            ArchipelagoSession trackedSession = session;
            string trackedSeed = RoomSeed;
            int trackedTeam = Team;
            int trackedSlot = Slot;
            trackedSession.DataStorage.TrackHints(
                hints =>
                {
                    if (hints == null || !IsSameHintSession(
                            trackedSession,
                            trackedSeed,
                            trackedTeam,
                            trackedSlot
                        ))
                    {
                        return;
                    }

                    try
                    {
                        HintData[] update = hints
                            .Where(hint => hint != null &&
                                hint.FindingPlayer == trackedSlot)
                            .Select(hint => ConvertOfficialHint(
                                trackedSession,
                                hint
                            ))
                            .Where(hint => hint != null)
                            .ToArray();
                        if (update.Length == 0)
                        {
                            return;
                        }

                        lock (stateLock)
                        {
                            if (IsSameHintSession(
                                    trackedSession,
                                    trackedSeed,
                                    trackedTeam,
                                    trackedSlot
                                ))
                            {
                                trackedHintUpdates.Enqueue(update);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        RandomizerPlugin.Log?.LogWarning(
                            "[RANDOMIZER] Could not queue server hints: " +
                            ex.Message
                        );
                    }
                },
                true,
                trackedSlot,
                trackedTeam
            );
        }

        internal void ImportTrackedHints()
        {
            lock (stateLock)
            {
                if (trackedHintUpdates.Count == 0)
                {
                    return;
                }
            }

            if (!Connected)
            {
                return;
            }

            SaveState saveState = SaveState.Instance;
            if (saveState == null ||
                (saveState.IsRoomBound && !saveState.MatchesRoom(this)))
            {
                return;
            }

            List<HintData> updates;
            lock (stateLock)
            {
                if (trackedHintUpdates.Count == 0)
                {
                    return;
                }

                updates = new List<HintData>();
                while (trackedHintUpdates.Count > 0)
                {
                    updates.AddRange(trackedHintUpdates.Dequeue());
                }
            }

            foreach (HintData hint in updates)
            {
                saveState.CacheHint(hint);
            }
        }

        private HintData ConvertOfficialHint(
            ArchipelagoSession sourceSession,
            Hint hint
        )
        {
            if (sourceSession == null || hint == null)
            {
                return null;
            }

            PlayerInfo receivingPlayer =
                sourceSession.Players.GetPlayerInfo(
                    hint.ReceivingPlayer
                );
            string receivingGame = receivingPlayer == null
                ? configuredGameName
                : receivingPlayer.Game;
            string locationName =
                sourceSession.Locations.GetLocationNameFromId(
                    hint.LocationId,
                    configuredGameName
                );
            if (string.IsNullOrWhiteSpace(locationName))
            {
                return null;
            }

            string userName = sourceSession.Players.GetPlayerAlias(
                hint.ReceivingPlayer
            );
            string itemName = sourceSession.Items.GetItemName(
                hint.ItemId,
                receivingGame
            );
            if (string.Equals(
                    receivingGame,
                    configuredGameName,
                    StringComparison.Ordinal
                ))
            {
                itemName = ItemSet.GetCanonicalItemName(itemName);
            }

            return new HintData
            {
                locationName = locationName,
                user = userName,
                receivingPlayer = hint.ReceivingPlayer,
                item = itemName,
                game = receivingGame,
                flags = hint.ItemFlags,
                official = true,
                found = hint.Found,
            };
        }

        internal IEnumerable<HintData> GetOfficialHintsForCurrentSlot()
        {
            if (!Connected || session == null ||
                session.DataStorage == null)
            {
                return Array.Empty<HintData>();
            }

            try
            {
                return session.DataStorage.GetHints()
                    .Where(hint => hint != null &&
                        hint.FindingPlayer == Slot)
                    .Select(hint => ConvertOfficialHint(session, hint))
                    .Where(hint => hint != null)
                    .ToArray();
            }
            catch (Exception ex)
            {
                RandomizerPlugin.Log?.LogWarning(
                    "[RANDOMIZER] Could not import server hints: " +
                    ex.Message
                );
                return Array.Empty<HintData>();
            }
        }
    }
}
