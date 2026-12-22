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
        public bool ValidateLoadedSave(SaveState saveState, out string error)
        {
            error = string.Empty;

            if (saveState == null || !IsConnected())
            {
                return true;
            }

            if (saveState.IsRoomBound && !saveState.MatchesRoom(this))
            {
                error = saveState.GetRoomMismatchMessage(this);
                return false;
            }

            List<ReceivedItemReceipt> serverItems = ReceivedItemReceipt.FromServer(
                session.Items.AllItemsReceived.ToArray(), GetItemName);
            if (saveState.TrySynchronizeReceivedReceipts(serverItems))
            {
                RandomizerPlugin.Instance?.ClearPendingReceivedItems();
                ResetReceivedItemQueueCursor();
                return true;
            }

            error =
                "This randomizer game save does not match the AP " +
                "server's received-item history. Load the server's " +
                "matching .apsave, or load the matching randomizer " +
                "game save.";
            return false;
        }

        public void SynchronizeSaveState()
        {
            SaveState saveState = SaveState.Instance;
            if (saveState == null || !Connected)
            {
                return;
            }

            if (saveState.IsRoomBound && !saveState.MatchesRoom(this))
            {
                LastError = saveState.GetRoomMismatchMessage(this);
                ReportStatus(LastError);
                return;
            }

            if (!saveState.IsRoomBound)
            {
                saveState.BindToRoom(this);
            }
            else if (!saveState.vogHintSettingsBound)
            {
                saveState.BindVogHintSettings(this);
            }

            if (!string.IsNullOrEmpty(ContentScope)) saveState.contentScope = ContentScope;
            saveState.fasterSilkheartAnimation = FasterSilkheartAnimation;
            RandomizerPlugin.Instance?.RestoreDeathLinkSetting(saveState, DeathLink);
            RandomizerPlugin.Instance?.RestoreKnockbackLinkSetting(saveState, KnockbackLink);

            foreach (HintData hint in GetOfficialHintsForCurrentSlot())
            {
                saveState.CacheHint(hint);
            }

            saveState.SetRoomLocationNames(GetRoomLocationNames());
            saveState.mapLogicPayloadJson =
                MapLogicPayloadJson ?? string.Empty;
            saveState.PrimeMapLogicPayloadCompression();
            MapLogicEvaluator.PreparePayload(saveState);
            saveState.TryCompleteFleaHuntGoal();

            string[] serverChecks;
            lock (stateLock)
            {
                serverChecks = unlockedLocationNames.ToArray();
            }

            foreach (string locationName in serverChecks)
            {
                saveState.checkedLocations.Add(locationName);
            }

            lock (stateLock)
            {
                foreach (string locationName in saveState.checkedLocations)
                {
                    if (!string.Equals(
                            locationName,
                            GoalLocationName,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        pendingLocationNames.Add(locationName);
                    }
                }
            }

            RequestReceivedItemsRefresh();
            ProcessReceivedItems();

            if (saveState.goalCompleted)
            {
                goalStatusPending = true;
            }
        }

        public void Resynchronize()
        {
            SynchronizeSaveState();
            FlushPendingLocations();
        }

        internal bool ApplyDeathLinkSettings()
        {
            ArchipelagoSession currentSession = session;
            if (!IsCurrentReadySession(currentSession)) return true;
            RandomizerPlugin plugin = RandomizerPlugin.Instance;
            return DeathLinkManager.Configure(currentSession, SlotName,
                plugin?.DeathLinkEnabled == true,
                plugin?.DeathLinkCocoon ?? DeathLinkCocoonProtected);
        }

        internal void ApplyKnockbackLinkSettings()
        {
            ArchipelagoSession currentSession = session;
            if (!IsCurrentReadySession(currentSession)) return;
            KnockbackLinkManager.Configure(currentSession, SlotName,
                RandomizerPlugin.Instance?.KnockbackLinkEnabled == true);
        }

        public bool CompleteConnectionSync()
        {
            ProcessPendingLinkReset();
            if (!IsConnected())
            {
                LastError = "The Archipelago socket closed during login.";
                LastConnectionFailureRetryable = true;
                return false;
            }

            ArchipelagoSession connectedSession = session;
            SaveState saveState = SaveState.Instance;
            if (saveState != null &&
                !ValidateLoadedSave(saveState, out string mismatch))
            {
                Disconnect();
                LastError = mismatch;
                LastConnectionFailureRetryable = false;
                ReportStatus(mismatch);
                return false;
            }

            lock (connectionLock)
            {
                if (!ReferenceEquals(session, connectedSession) ||
                    connectedSession.Socket == null ||
                    !connectedSession.Socket.Connected)
                {
                    LastError =
                        "The Archipelago socket closed during login.";
                    LastConnectionFailureRetryable = true;
                    return false;
                }
                sessionReady = true;
            }
            try
            {
                TrackOfficialHints();
                connectedSession.SetClientState(
                    ArchipelagoClientState.ClientPlaying
                );
                Resynchronize();
                if (SaveState.Instance == null)
                {
                    RandomizerPlugin.Instance?.RestoreDeathLinkSetting(null, DeathLink);
                    RandomizerPlugin.Instance?.RestoreKnockbackLinkSetting(null, KnockbackLink);
                }
                if (!ApplyDeathLinkSettings())
                {
                    throw new InvalidOperationException(
                        "DeathLink could not be initialized."
                    );
                }
                ApplyKnockbackLinkSettings();
                if (!SilkLinkManager.Configure(
                        connectedSession,
                        SilkLink
                    ))
                {
                    throw new InvalidOperationException(
                        "Silk Link could not be initialized."
                    );
                }
                if (!CurrencyLinkManager.Configure(
                        connectedSession,
                        RosaryLink,
                        ShellShardLink
                    ))
                {
                    throw new InvalidOperationException(
                        "Rosary/Shell Shard links could not be initialized."
                    );
                }
                if (!IsCurrentReadySession(connectedSession))
                {
                    throw new IOException(
                        "The Archipelago socket closed during synchronization."
                    );
                }
                ReportStatus("Connected to " + SlotName + " on seed " + RoomSeed + ".");
                return true;
            }
            catch (Exception ex)
            {
                string failure = "Connection synchronization failed: " + ex.Message;
                bool retryable = !Connected;
                Disconnect();
                LastError = failure;
                LastConnectionFailureRetryable = retryable;
                ReportStatus(failure);
                return false;
            }
        }
    }
}
