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
        public bool IsItemUnlocked(string itemName)
        {
            if (string.IsNullOrWhiteSpace(itemName))
            {
                return false;
            }

            string canonicalItemName =
                ItemSet.GetCanonicalItemName(itemName);
            lock (stateLock)
            {
                return unlockedItems.Contains(canonicalItemName);
            }
        }

        public void UnlockItem(string itemName)
        {
            AddReceivedItem(itemName, true);
        }

        public IReadOnlyList<string> GetAllReceivedItems()
        {
            lock (stateLock)
            {
                return receivedItems.ToArray();
            }
        }

        public IReadOnlyList<string> GetRecentReceivedItemNames(int maximum)
        {
            if (maximum <= 0)
            {
                return Array.Empty<string>();
            }
            List<string> history = SaveState.Instance?.receivedItemHistory;
            if (history != null && history.Count > 0)
            {
                return history.Take(Math.Max(0, SaveState.Instance.receivedItemIndex)).Reverse().Where(name =>
                    !string.IsNullOrWhiteSpace(name)).Take(maximum).ToArray();
            }
            lock (stateLock)
            {
                return receivedItems.AsEnumerable().Reverse().Take(maximum).ToArray();
            }
        }

        internal string GetReceivedItemSender(SaveState state, int player)
        {
            var current = session;
            if (state == null || !state.IsRoomBound || !Connected || current == null ||
                state.roomSeed != RoomSeed || state.team != Team || state.slot != Slot)
                return player == 0 ? "Server" : "Player " + player;
            return current.Players.GetPlayerAlias(player) ?? ("Player " + player);
        }

        public IReadOnlyDictionary<string, int> GetReceivedItemCounts()
        {
            Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            SaveState state = SaveState.Instance;
            if (state == null)
            {
                return counts;
            }
            foreach (string entry in (state.receivedItemHistory ?? new List<string>())
                .Take(Math.Max(0, state.receivedItemIndex)))
            {
                string name = ItemSet.GetCanonicalItemName(entry);
                if (!string.IsNullOrWhiteSpace(name))
                {
                    counts.TryGetValue(name, out int previous);
                    counts[name] = previous + 1;
                }
            }
            return counts;
        }

        public void ProcessReceivedItems()
        {
            if (Interlocked.Exchange(
                    ref receivedItemsRefreshRequested,
                    0
                ) == 0)
            {
                return;
            }

            ArchipelagoSession sourceSession;
            lock (connectionLock)
            {
                sourceSession = sessionReady ? session : null;
            }
            if (sourceSession == null)
            {
                return;
            }

            try
            {
                ItemInfo[] allItems =
                    sourceSession.Items.AllItemsReceived.ToArray();
                if (!IsCurrentReadySession(sourceSession))
                {
                    return;
                }

                foreach (ItemInfo item in allItems)
                {
                    MarkItemUnlocked(item, false);
                }
                QueueUnprocessedReceivedItems(sourceSession, allItems);
            }
            catch (Exception ex)
            {
                if (IsCurrentReadySession(sourceSession))
                {
                    Interlocked.Exchange(
                        ref receivedItemsRefreshRequested,
                        1
                    );
                }
                RandomizerPlugin.Log?.LogError(
                    "[RANDOMIZER] Received-item reconciliation failed: " + ex
                );
            }
        }

        public void ResetReceivedItemQueueCursor()
        {
            lock (stateLock)
            {
                queuedForSaveState = null;
                lastQueuedItemIndex = 0;
            }
            RequestReceivedItemsRefresh();
        }

        private void RequestReceivedItemsRefresh()
        {
            Interlocked.Exchange(ref receivedItemsRefreshRequested, 1);
        }

        private void HandleItemReceived(
            ArchipelagoSession sourceSession,
            ReceivedItemsHelper helper
        )
        {
            if (helper == null || !IsCurrentSession(sourceSession))
            {
                return;
            }

            try
            {
                while (helper.Any())
                {
                    helper.DequeueItem();
                }
                RequestReceivedItemsRefresh();
            }
            catch (Exception ex)
            {
                RequestReceivedItemsRefresh();
                RandomizerPlugin.Log?.LogError(
                    "[RANDOMIZER] Received-item callback failed: " + ex
                );
            }
        }

        private void QueueUnprocessedReceivedItems(
            ArchipelagoSession sourceSession,
            IReadOnlyList<ItemInfo> allItems
        )
        {
            if (!IsCurrentReadySession(sourceSession) ||
                SaveState.Instance == null ||
                RandomizerPlugin.Instance == null ||
                allItems == null)
            {
                return;
            }

            if (SaveState.Instance.IsRoomBound &&
                !SaveState.Instance.MatchesRoom(this))
            {
                return;
            }

            List<ReceivedItemReceipt> receipts = ReceivedItemReceipt.FromServer(allItems, GetItemName);
            List<Tuple<int, string, ItemFlags, ReceivedItemReceipt>> itemsToQueue =
                new List<Tuple<int, string, ItemFlags, ReceivedItemReceipt>>();

            lock (stateLock)
            {
                SaveState activeState = SaveState.Instance;
                if (activeState == null)
                {
                    return;
                }

                if (!ReferenceEquals(queuedForSaveState, activeState))
                {
                    queuedForSaveState = activeState;
                    lastQueuedItemIndex = activeState.NextReceivedItemIndex;
                }

                if (!activeState.receivedItemReceiptsInitialized &&
                    !activeState.TrySynchronizeReceivedReceipts(receipts))
                {
                    RandomizerPlugin.Instance.ReportBlockingError("Could not reconcile received AP items.");
                    return;
                }
                int firstIndex = Math.Max(activeState.NextReceivedItemIndex, lastQueuedItemIndex);
                for (int index = firstIndex; index < allItems.Count; index++)
                {
                    itemsToQueue.Add(Tuple.Create(
                        index,
                        GetItemName(allItems[index]),
                        allItems[index].Flags,
                        receipts[index]
                    ));
                }

                lastQueuedItemIndex = Math.Max(lastQueuedItemIndex, allItems.Count);
            }

            foreach (Tuple<int, string, ItemFlags, ReceivedItemReceipt> queuedItem in itemsToQueue)
            {
                RandomizerPlugin.Instance.QueueReceivedItem(
                    queuedItem.Item1,
                    queuedItem.Item2,
                    queuedItem.Item3,
                    queuedItem.Item4
                );
            }
        }

        private void MarkItemUnlocked(ItemInfo item, bool raiseEvent)
        {
            AddReceivedItem(GetItemName(item), raiseEvent);
        }

        public string GetItemName(ItemInfo item)
        {
            if (item == null)
            {
                return null;
            }

            string itemName = item.ItemName;
            if (string.IsNullOrWhiteSpace(itemName))
            {
                itemName = item.ItemDisplayName;
            }

            if (string.IsNullOrWhiteSpace(itemName))
            {
                itemName = "Item " + item.ItemId;
            }

            return ItemSet.GetCanonicalItemName(itemName);
        }

        private void AddReceivedItem(string itemName, bool raiseEvent)
        {
            if (string.IsNullOrWhiteSpace(itemName))
            {
                return;
            }

            Action<string> handler = null;
            string canonicalItemName =
                ItemSet.GetCanonicalItemName(itemName);

            lock (stateLock)
            {
                if (!unlockedItems.Add(canonicalItemName))
                {
                    return;
                }

                receivedItems.Add(canonicalItemName);

                if (raiseEvent)
                {
                    handler = OnItemReceived;
                }
            }

            if (handler == null)
            {
                return;
            }

            try
            {
                handler(canonicalItemName);
            }
            catch
            {
            }
        }
    }
}
