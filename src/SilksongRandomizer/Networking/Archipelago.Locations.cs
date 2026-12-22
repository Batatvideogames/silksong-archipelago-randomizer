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
        public bool ProcessCheckedLocations()
        {
            if (Volatile.Read(ref checkedLocationsRefreshRequested) == 0)
            {
                return false;
            }

            SaveState saveState = SaveState.Instance;
            if (saveState == null || !Connected ||
                (saveState.IsRoomBound && !saveState.MatchesRoom(this)))
            {
                return false;
            }

            if (Interlocked.Exchange(
                    ref checkedLocationsRefreshRequested,
                    0
                ) == 0)
            {
                return false;
            }

            string[] serverChecks;
            lock (stateLock)
            {
                serverChecks = unlockedLocationNames.ToArray();
            }

            bool changed = false;
            foreach (string locationName in serverChecks)
            {
                string canonicalName =
                    LocationSet.GetCanonicalLocationName(locationName);
                if (!string.IsNullOrWhiteSpace(canonicalName))
                {
                    changed |= saveState.checkedLocations.Add(canonicalName);
                }
            }

            return changed;
        }

        public void UnlockLocation(string locationName)
        {
            if (string.IsNullOrWhiteSpace(locationName))
            {
                return;
            }

            if (string.Equals(
                    locationName,
                    GoalLocationName,
                    StringComparison.OrdinalIgnoreCase))
            {
                goalStatusPending = true;
                SendGoalStatus();
                return;
            }

            lock (stateLock)
            {
                if (unlockedLocationNames.Contains(locationName))
                {
                    return;
                }
            }

            if (!Connected)
            {
                lock (stateLock)
                {
                    pendingLocationNames.Add(locationName);
                }

                return;
            }

            long locationId = GetLocationId(locationName);
            if (locationId < 0)
            {
                return;
            }

            try
            {
                session.Locations.CompleteLocationChecks(locationId);
                MarkLocationUnlocked(locationName, locationId);
            }
            catch (Exception ex)
            {
                lock (stateLock)
                {
                    pendingLocationNames.Add(locationName);
                }

                LastError = "Could not send location '" + locationName + "': " + ex.Message;
            }
        }

        public bool IsLocationUnlocked(string locationName)
        {
            if (string.IsNullOrWhiteSpace(locationName))
            {
                return false;
            }

            if (string.Equals(
                    locationName,
                    GoalLocationName,
                    StringComparison.OrdinalIgnoreCase))
            {
                return SaveState.Instance != null &&
                       SaveState.Instance.goalCompleted;
            }

            lock (stateLock)
            {
                if (unlockedLocationNames.Contains(locationName))
                {
                    return true;
                }
            }

            if (!Connected)
            {
                return false;
            }

            long locationId = GetLocationId(locationName);
            if (locationId < 0)
            {
                return false;
            }

            bool checkedOnServer = session.Locations.AllLocationsChecked.Contains(locationId);
            if (checkedOnServer)
            {
                MarkLocationUnlocked(locationName, locationId);
            }

            return checkedOnServer;
        }

        public bool IsLocationInRoom(string locationName)
        {
            if (string.IsNullOrWhiteSpace(locationName))
            {
                return false;
            }

            string canonicalName =
                LocationSet.GetCanonicalLocationName(locationName);
            lock (stateLock)
            {
                return roomLocationNames.Contains(canonicalName);
            }
        }

        public IReadOnlyList<string> GetRoomLocationNames()
        {
            lock (stateLock)
            {
                return roomLocationNames.ToArray();
            }
        }

        private void RequestCheckedLocationsRefresh()
        {
            Interlocked.Exchange(ref checkedLocationsRefreshRequested, 1);
        }

        private void OnCheckedLocationsUpdated(
            ArchipelagoSession sourceSession,
            ReadOnlyCollection<long> newCheckedLocations
        )
        {
            if (newCheckedLocations == null ||
                !IsCurrentSession(sourceSession))
            {
                return;
            }

            foreach (long locationId in newCheckedLocations)
            {
                string locationName = GetLocationName(
                    sourceSession,
                    locationId
                );
                MarkLocationUnlocked(locationName, locationId);
            }

            RequestCheckedLocationsRefresh();
        }

        private void CaptureRoomLocations(
            ArchipelagoSession sourceSession
        )
        {
            if (!IsCurrentSession(sourceSession))
            {
                return;
            }

            HashSet<string> captured =
                new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (long locationId in sourceSession.Locations.AllLocations)
            {
                string locationName = GetLocationName(
                    sourceSession,
                    locationId
                );
                if (!string.IsNullOrWhiteSpace(locationName))
                {
                    captured.Add(locationName);
                }
            }

            lock (stateLock)
            {
                roomLocationNames.Clear();
                roomLocationNames.UnionWith(captured);
            }
        }

        private void RefreshCheckedLocations(
            ArchipelagoSession sourceSession
        )
        {
            if (!IsCurrentSession(sourceSession))
            {
                return;
            }

            foreach (long locationId in
                sourceSession.Locations.AllLocationsChecked)
            {
                string locationName = GetLocationName(
                    sourceSession,
                    locationId
                );
                MarkLocationUnlocked(locationName, locationId);
            }
        }

        private void FlushPendingLocations()
        {
            if (!Connected)
            {
                return;
            }

            string[] pending;

            lock (stateLock)
            {
                pending = pendingLocationNames.ToArray();
            }

            List<KeyValuePair<string, long>> resolved =
                new List<KeyValuePair<string, long>>();

            foreach (string locationName in pending)
            {
                long locationId = GetLocationId(locationName);
                if (locationId >= 0)
                {
                    resolved.Add(new KeyValuePair<string, long>(locationName, locationId));
                }
            }

            if (resolved.Count > 0)
            {
                try
                {
                    session.Locations.CompleteLocationChecks(
                        resolved.Select(entry => entry.Value).ToArray()
                    );

                    foreach (KeyValuePair<string, long> entry in resolved)
                    {
                        MarkLocationUnlocked(entry.Key, entry.Value);
                    }
                }
                catch (Exception ex)
                {
                    LastError = "Offline checks remain queued: " + ex.Message;
                    ReportStatus(LastError);
                }
            }

            if (goalStatusPending || (SaveState.Instance != null && SaveState.Instance.goalCompleted))
            {
                SendGoalStatus();
            }
        }

        private void SendGoalStatus()
        {
            if (!Connected)
            {
                goalStatusPending = true;
                return;
            }

            try
            {
                session.SetGoalAchieved();
                goalStatusPending = false;
            }
            catch (Exception ex)
            {
                goalStatusPending = true;
                LastError = "Goal completion is queued for reconnect: " + ex.Message;
                ReportStatus(LastError);
            }
        }

        private void MarkLocationUnlocked(string locationName, long locationId)
        {
            lock (stateLock)
            {
                if (!string.IsNullOrWhiteSpace(locationName))
                {
                    unlockedLocationNames.Add(locationName);
                    pendingLocationNames.Remove(locationName);
                }

                if (locationId >= 0)
                {
                    unlockedLocationIds.Add(locationId);
                }
            }
        }

        private long GetLocationId(string locationName)
        {
            if (!Connected || string.IsNullOrWhiteSpace(locationName))
            {
                return -1;
            }

            foreach (
                string roomLocationName
                in LocationSet.GetRoomLocationNameCandidates(
                    locationName
                ))
            {
                try
                {
                    long locationId =
                        session.Locations.GetLocationIdFromName(
                            GetGameName(),
                            roomLocationName
                        );
                    if (locationId >= 0)
                    {
                        return locationId;
                    }
                }
                catch
                {
                    // A missing name is treated as an unavailable location.
                }
            }

            return -1;
        }

        private string GetLocationName(
            ArchipelagoSession sourceSession,
            long locationId
        )
        {
            if (sourceSession == null || locationId < 0)
            {
                return null;
            }

            string gameName = sourceSession.ConnectionInfo != null &&
                !string.IsNullOrWhiteSpace(
                    sourceSession.ConnectionInfo.Game
                )
                    ? sourceSession.ConnectionInfo.Game
                    : configuredGameName;
            try
            {
                return LocationSet.GetCanonicalLocationName(
                    sourceSession.Locations.GetLocationNameFromId(
                        locationId,
                        gameName
                    )
                );
            }
            catch
            {
                return null;
            }
        }

        private string GetLocationName(long locationId)
        {
            if (!IsConnected() || locationId < 0)
            {
                return null;
            }

            try
            {
                return LocationSet.GetCanonicalLocationName(
                    session.Locations.GetLocationNameFromId(
                        locationId,
                        GetGameName()
                    )
                );
            }
            catch
            {
                return null;
            }
        }
    }
}
