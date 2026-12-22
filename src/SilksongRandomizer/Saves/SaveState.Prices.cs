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
        private static string NormalizePurchasePriceMode(string mode)
        {
            return Archipelago.IsSupportedPurchasePriceMode(mode)
                ? mode
                : Archipelago.PriceModeVanilla;
        }

        private void SetPurchasePrices(
            IEnumerable<KeyValuePair<string, int>> prices)
        {
            Dictionary<string, int> normalized =
                new Dictionary<string, int>(StringComparer.Ordinal);
            if (prices != null)
            {
                foreach (KeyValuePair<string, int> entry in prices)
                {
                    if (!string.IsNullOrWhiteSpace(entry.Key) &&
                        entry.Value >= 0)
                    {
                        normalized[entry.Key] = entry.Value;
                    }
                }
            }

            purchasePrices = normalized
                .OrderBy(entry => entry.Key, StringComparer.Ordinal)
                .Select(entry => new PurchasePriceData(
                    entry.Key,
                    entry.Value
                ))
                .ToList();
            purchasePriceLookup = normalized;
        }

        private Dictionary<string, int> GetPurchasePriceLookup()
        {
            if (purchasePriceLookup != null)
            {
                return purchasePriceLookup;
            }

            purchasePriceLookup =
                new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (PurchasePriceData entry in
                     purchasePrices ?? new List<PurchasePriceData>())
            {
                if (entry != null &&
                    !string.IsNullOrWhiteSpace(entry.key) &&
                    entry.price >= 0)
                {
                    purchasePriceLookup[entry.key] = entry.price;
                }
            }
            return purchasePriceLookup;
        }

        public bool TryGetPurchasePrice(string key, out int price)
        {
            price = 0;
            return !string.IsNullOrWhiteSpace(key) &&
                   GetPurchasePriceLookup().TryGetValue(key, out price);
        }

        private bool PurchasePriceSettingsMatch(
            Archipelago archipelago)
        {
            if (archipelago == null ||
                !string.Equals(
                    normalShopPrices,
                    archipelago.NormalShopPrices,
                    StringComparison.Ordinal
                ) ||
                !string.Equals(
                    bellwayPrices,
                    archipelago.BellwayPrices,
                    StringComparison.Ordinal
                ) ||
                !string.Equals(
                    ventricaPrices,
                    archipelago.VentricaPrices,
                    StringComparison.Ordinal
                ) ||
                !string.Equals(
                    benchPrices,
                    archipelago.BenchPrices,
                    StringComparison.Ordinal
                ) ||
                !string.Equals(
                    miscellaneousPrices,
                    archipelago.MiscellaneousPrices,
                    StringComparison.Ordinal
                ) ||
                !string.Equals(
                    mapPrices,
                    archipelago.MapPrices,
                    StringComparison.Ordinal
                ) ||
                !string.Equals(
                    pinPrices,
                    archipelago.PinPrices,
                    StringComparison.Ordinal
                ) ||
                !string.Equals(
                    upgradePrices,
                    archipelago.UpgradePrices,
                    StringComparison.Ordinal
                ) ||
                !string.Equals(
                    donationPrices,
                    archipelago.DonationPrices,
                    StringComparison.Ordinal
                ) ||
                !string.Equals(
                    vogHintPrices,
                    archipelago.VogHintPrices,
                    StringComparison.Ordinal
                ))
            {
                return false;
            }

            Dictionary<string, int> savedPrices =
                GetPurchasePriceLookup();
            IReadOnlyDictionary<string, int> roomPrices =
                archipelago.PurchasePrices;
            return roomPrices != null &&
                   savedPrices.Count == roomPrices.Count &&
                   savedPrices.All(entry =>
                       roomPrices.TryGetValue(
                           entry.Key,
                           out int roomPrice
                       ) &&
                       roomPrice == entry.Value);
        }
    }
}
