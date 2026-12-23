using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SilksongRandomizer
{
    internal static class RosarySpillTrap
    {
        // see [note: maximum rosary spilled] below
        internal const int RosarySpillMinAmount = 60;

        internal const int RosarySpillMaxAmount = 300;

        /// <summary>
        /// Spills rosaries. Duh.
        /// </summary>
        /// <param name="rosaryPrefab">Which rosary type to spill.</param>
        /// <param name="prefabName">Used for logging.</param>
        /// <returns>The *value* of the rosaries spilled.</returns>
        private static int SpillRosaries(
            GameObject rosaryPrefab,
            string prefabName,
            int maxAmount,
            ref int slots)
        {
            try
            {
                HeroController hero = HeroController.instance;

                if (hero == null || maxAmount <= 0 || slots <= 0)
                {
                    return 0;
                }

                var geocontrol =
                    rosaryPrefab?.GetComponent<GeoControl>();
                int rosaryValue = Traverse.Create(geocontrol)
                    .Field("valueReference")
                    .Property("Value")
                    .GetValue<int>();

                if (rosaryPrefab == null || rosaryValue == 0)
                {
                    TrapManager.Warn(
                        "Rosary Spill Trap skipped because the native Rosary " +
                        "pickup prefab '" + prefabName + "' is not ready or" +
                        "its value could not be determined."
                    );
                    return 0;
                }

                // By default, assume small rosaries and fling them all
                int flingAmount = maxAmount;

                if (rosaryValue > 1)
                {
                    // Larger rosaries should have some variation:
                    // 60 = 2 * (15) + 3 * (5) + 15 * (1) or
                    // 60 = 3 * (15) + 1 * (5) + 10 * (1)
                    int maxFlingAmount = maxAmount / rosaryValue;
                    flingAmount = UnityEngine.Random.Range(
                        Math.Max(0, maxFlingAmount - 3),
                        maxFlingAmount
                    );
                }

                var pooled = ObjectPool.GetPooled(rosaryPrefab, null, false);
                if (!pooled.Any(item => item != null) &&
                    ObjectPool.CountSpawned(rosaryPrefab) == 0)
                {
                    ObjectPool.CreatePool(rosaryPrefab, 3, runInitialisation: true);
                    pooled = ObjectPool.GetPooled(rosaryPrefab, pooled, false);
                }

                // Native currency spawning starts dropping old pickups with two slots left
                int free = Math.Max(0, pooled.Count(item => item != null) - 2);
                flingAmount = Math.Min(flingAmount, Math.Min(free, slots));
                if (flingAmount == 0)
                {
                    return 0;
                }

                // This is the game's own player-spill setup from the
                // Thief Charm damage path.
                FlingUtils.Config config = new FlingUtils.Config
                {
                    Prefab = rosaryPrefab,
                    AmountMin = flingAmount,
                    AmountMax = flingAmount,
                    SpeedMin = 10f,
                    SpeedMax = 40f,
                    AngleMin = 65f,
                    AngleMax = 115f
                };
                List<GameObject> spilledRosaries =
                    new List<GameObject>();
                FlingUtils.SpawnAndFling(
                    config,
                    hero.transform,
                    Vector3.zero,
                    spilledRosaries,
                    -1f
                );

                // [note: maximum rosary spilled]
                // FlingUtils normally spawns the requested amount
                // exactly. However, something (TM) behind the
                // currency logic prevents from more than X instances
                // to exist:
                //
                // - Rosary (15) (combined) <= 11
                // - Rosary  (5)            <= 22
                // - Rosary  (1)            <= 60
                //
                // SpawnAndFlings output parameter lies happily to use
                // and gives a list with more entries, which contain
                // *duplicate* pointers.
                //
                // We therefore ensure that we only count Distinct
                // ones, so if TC decides to change the logic we don't
                // need to touch this code.
                int spawned = spilledRosaries
                    .Where(item => item != null && item.activeInHierarchy)
                    .Distinct().Count();
                slots -= spawned;
                int spillValue = spawned * rosaryValue;

                // and now steal only what actualy got spilled
                if (spillValue > 0)
                {
                    hero.TakeGeo(spillValue);
                }
                return spillValue;
            }
            catch (Exception ex)
            {
                TrapManager.Warn("Rosary Spill Effect could not be applied", ex);
                return 0;
            }
        }

        internal static void TriggerRosarySpill()
        {
            try
            {
                PlayerData playerData = PlayerData.instance;
                if (playerData == null)
                {
                    return;
                }

                var queue = Traverse.Create(typeof(CurrencyManager))
                    .Field("currencyQueue").GetValue<IList>();
                int pending = Traverse.Create(queue[(int)CurrencyType.Money])
                    .Field("amount").GetValue<int>();
                int available = (int)Math.Max(0L,
                    (long)playerData.geo + Math.Min(0, pending));
                int amount = UnityEngine.Random.Range(
                    Math.Min(RosarySpillMinAmount, available),
                    Math.Min(RosarySpillMaxAmount, available) + 1
                );

                if (amount <= 0)
                {
                    return;
                }

                var hero = HeroController.instance;
                if (hero == null) return;
                int limit = CurrencyObjectLimitRegion.GetLimit(
                    hero.transform.position, CurrencyType.Money);
                int slots = limit > 0
                    ? Math.Max(0, limit - UnityEngine.Object.FindObjectsByType<GeoControl>(FindObjectsSortMode.None)
                        .Count(coin => coin.isActiveAndEnabled))
                    : int.MaxValue;

                amount = amount - SpillRosaries(
                    GlobalSettings.Gameplay.LargeGeoPrefab,
                    "LargeGeoPrefab",
                    amount / 2,
                    ref slots
                );

                amount = amount - SpillRosaries(
                    GlobalSettings.Gameplay.LargeSmoothGeoPrefab,
                    "LargeSmoothGeoPrefab",
                    amount,
                    ref slots
                );

                amount = amount - SpillRosaries(
                    GlobalSettings.Gameplay.MediumGeoPrefab,
                    "MediumGeoPrefab",
                    amount,
                    ref slots
                );

                SpillRosaries(
                    GlobalSettings.Gameplay.SmallGeoPrefab,
                    "SmallGeoPrefab",
                    amount,
                    ref slots
                );
            }
            catch (Exception ex)
            {
                TrapManager.Warn("Rosary Spill Trap could not be applied", ex);
            }
        }
    }
}
