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
        internal void SynchronizeCurrentRoom()
        {
            if (UnityEngine.Time.unscaledTime < nextRoomSync) return;
            nextRoomSync = UnityEngine.Time.unscaledTime + 1f;
            var state = SaveState.Instance;
            var manager = GameManager.SilentInstance;
            if (state == null || !state.IsRoomBound || manager == null ||
                HeroController.instance == null || !manager.IsGameplayScene() ||
                !manager.HasFinishedEnteringScene || manager.IsLoadingSceneTransition ||
                manager.IsInSceneTransition) return;
            string scene = manager.GetSceneNameString();
            if (string.IsNullOrWhiteSpace(scene)) return;
            bool actThree = MapLogicEvaluator.IsActThreeActive;
            lock (connectionLock)
            {
                var activeSession = session;
                if (!Connected || state.roomSeed != RoomSeed || state.team != Team ||
                    state.slot != Slot) return;
                if (ReferenceEquals(activeSession, roomSyncSession) &&
                    ReferenceEquals(state, roomSyncSave) && scene == roomSyncValue &&
                    actThree == roomSyncActThree) return;
                try
                {
                    activeSession.Socket.SendPacket(new SetPacket {
                        Key = $"Silksong:CurrentRoom:{Team}:{Slot}", DefaultValue = "", WantReply = false,
                        Operations = new[] { new OperationSpecification { OperationType = OperationType.Replace, Value = scene } }
                    });
                    activeSession.Socket.SendPacket(new SetPacket {
                        Key = $"Silksong:Act3:{Team}:{Slot}", DefaultValue = false, WantReply = false,
                        Operations = new[] { new OperationSpecification { OperationType = OperationType.Replace, Value = actThree } }
                    });
                    roomSyncSession = activeSession;
                    roomSyncSave = state;
                    roomSyncValue = scene;
                    roomSyncActThree = actThree;
                }
                catch (Exception ex)
                {
                    RandomizerPlugin.Log?.LogWarning("Current room will retry: " + ex.Message);
                }
            }
        }

        internal void SynchronizeUnlockedWarps()
        {
            var manager = GameManager.SilentInstance;
            if (manager == null || !manager.IsGameplayScene() || HeroController.instance == null ||
                !manager.HasFinishedEnteringScene || manager.IsLoadingSceneTransition ||
                manager.IsInSceneTransition) return;
            var state = SaveState.Instance;
            var activeSession = session;
            if (!Connected || state == null || !state.IsRoomBound || PlayerData.instance == null ||
                state.roomSeed != RoomSeed || state.team != Team || state.slot != Slot) return;
            var unlocked = new JObject();
            foreach (string key in FastTravelUtil.GetTrackerHubKeys()) unlocked[key] = true;
            string value = unlocked.ToString(Formatting.None);
            if (ReferenceEquals(activeSession, warpSyncSession) && ReferenceEquals(state, warpSyncSave) &&
                value == warpSyncValue) return;
            try
            {
                activeSession.Socket.SendPacket(new SetPacket {
                    Key = $"Silksong:Warps:{Team}:{Slot}", DefaultValue = new JObject(), WantReply = false,
                    Operations = new[] { new OperationSpecification { OperationType = OperationType.Replace, Value = unlocked } }
                });
                warpSyncSession = activeSession;
                warpSyncSave = state;
                warpSyncValue = value;
            }
            catch (Exception ex)
            {
                RandomizerPlugin.Log?.LogWarning("Warp unlocks will retry: " + ex.Message);
            }
        }

        internal void SynchronizeExploredEntrances()
        {
            var state = SaveState.Instance;
            var activeSession = session;
            if (!Connected || state == null || !state.IsRoomBound || state.entranceLayoutJson == "{}" ||
                state.roomSeed != RoomSeed || state.team != Team || state.slot != Slot ||
                state.entranceLayoutJson != EntranceLayoutJson) return;
            int count = state.exploredEntrances?.Count ?? 0;
            if (ReferenceEquals(activeSession, entranceSyncSession) && ReferenceEquals(state, entranceSyncSave) && count == entranceSyncCount) return;
            var layout = JObject.Parse(EntranceLayoutJson);
            var found = new JObject();
            foreach (string id in state.exploredEntrances ?? new HashSet<string>())
                if (layout[id] is JObject row) found[id] = row["target"].DeepClone();
            try
            {
                activeSession.Socket.SendPacket(new SetPacket {
                    Key = $"Silksong:Entrances:{Team}:{Slot}", DefaultValue = new JObject(), WantReply = false,
                    Operations = new[] { new OperationSpecification { OperationType = OperationType.Update, Value = found } }
                });
                entranceSyncSession = activeSession;
                entranceSyncSave = state;
                entranceSyncCount = count;
            }
            catch (Exception ex)
            {
                RandomizerPlugin.Log?.LogWarning("Entrance discoveries will retry: " + ex.Message);
            }
        }
    }
}
