using System;
using GlobalEnums;
using HarmonyLib;
using UnityEngine;

namespace SilksongRandomizer.Patches
{
    internal static class SeaOfSorrowPatches
    {
        private static float nextNotice;

        [HarmonyPatch(typeof(ShopItem), "get_IsAvailable")]
        private static class GramophoneMelody
        {
            [HarmonyPriority(Priority.First)]
            private static void Prefix(ShopItem __instance, out bool __state)
            {
                __state = __instance?.name == "Bellhart Furnishing Gramaphone" &&
                    SaveState.Instance?.IsRoomBound == true && SaveState.Instance.IsRandomized(ItemType.Melody) &&
                    PlayerData.instance != null && !PlayerData.instance.HasMelodyLibrarian;
                // what the fuck team cherry
                if (__state) PlayerData.instance.HasMelodyLibrarian = true;
            }

            [HarmonyFinalizer]
            [HarmonyPriority(Priority.Last)]
            private static void Finalizer(bool __state)
            {
                if (__state) PlayerData.instance.HasMelodyLibrarian = false;
            }
        }

        internal static bool IsBlocked(string scene)
        {
            return SaveState.Instance?.IsRoomBound == true &&
                scene != null && scene.StartsWith("Bay_", StringComparison.OrdinalIgnoreCase);
        }

        private static void ShowNotice()
        {
            if (Time.unscaledTime < nextNotice) return;
            nextNotice = Time.unscaledTime + 10f;
            CollectableUIMsg.Spawn(new UIMsgDisplay
            {
                Name = "Sea of Sorrow isn't available in randomizer runs yet.",
                IconScale = 1f,
            });
        }

        [HarmonyPatch(typeof(TransitionPoint), "TryDoTransition")]
        private static class BlockPassage
        {
            [HarmonyPriority(Priority.Last)]
            private static bool Prefix(TransitionPoint __instance, Collider2D heroCollider)
            {
                if (!IsBlocked(__instance.targetScene)) return true;
                Collider2D boundary = __instance.GetComponent<Collider2D>();
                if (boundary == null || heroCollider == null) return false;
                Bounds gateBounds = boundary.bounds;
                Bounds heroBounds = heroCollider.bounds;
                GatePosition side = __instance.GetGatePosition();
                Rigidbody2D body = heroCollider.attachedRigidbody;
                if (side == GatePosition.left || side == GatePosition.right)
                {
                    if (body != null) body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
                    float x = side == GatePosition.right
                        ? gateBounds.min.x - heroBounds.max.x
                        : gateBounds.max.x - heroBounds.min.x;
                    heroCollider.transform.Translate(new Vector3(x, 0f), Space.World);
                }
                else if (side == GatePosition.top || side == GatePosition.bottom)
                {
                    if (body != null) body.linearVelocity = new Vector2(body.linearVelocity.x, 0f);
                    float y = side == GatePosition.top
                        ? gateBounds.min.y - heroBounds.max.y - .2f
                        : gateBounds.max.y - heroBounds.min.y + .2f;
                    heroCollider.transform.Translate(new Vector3(0f, y), Space.World);
                }
                ShowNotice();
                return false;
            }
        }

        [HarmonyPatch(typeof(TransitionPoint), nameof(TransitionPoint.Interact))]
        private static class BlockDoor
        {
            [HarmonyPriority(Priority.Last)]
            private static bool Prefix(TransitionPoint __instance)
            {
                if (!IsBlocked(__instance.targetScene)) return true;
                ShowNotice();
                return false;
            }
        }
    }
}
