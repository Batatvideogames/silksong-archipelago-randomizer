using HarmonyLib;
using HutongGames.PlayMaker.Actions;
using System.Collections.Generic;
using TMProOld;
using UnityEngine;

namespace SilksongRandomizer.Patches
{
    internal static class CraftingPreviewPatches
    {
        [HarmonyPatch(typeof(DialogueYesNoItemV3), "DoOpen")]
        private static class BenchPreview
        {
            private static void Postfix(DialogueYesNoItemV3 __instance)
            {
                var state = SaveState.Instance;
                var owner = __instance.Fsm.GameObject;
                string location = owner.scene.name switch
                {
                    "Wisp_06" when owner.name == "Craft Pickup" => "Pimpillo",
                    "Hang_09" when owner.name == "Craft Pickup" => "Cogfly",
                    "Peak_12" when owner.name == "Webshot Scene" => "Silkshot (Original)",
                    _ => null
                };
                if (location == null || state?.IsRoomBound != true || !state.IsRandomized(ItemType.Tool) ||
                    !state.IsLocationEnabled(location) || !state.IsLocationInSeed(location)) return;
                var box = (DialogueYesNoBox)AccessTools.Field(typeof(DialogueYesNoBox), "_instance").GetValue(null);
                if (box == null) return;
                var displays = (List<SavedItemDisplay>)AccessTools.Field(typeof(DialogueYesNoBox), "instantiatedItems").GetValue(box);
                if (displays.Count == 0) return;
                var display = displays[0];
                var preview = display.GetComponent<CraftRewardPreview>() ?? display.gameObject.AddComponent<CraftRewardPreview>();
                preview.Bind(location);
            }
        }

        [HarmonyPatch(typeof(SavedItemDisplay), nameof(SavedItemDisplay.Setup))]
        private static class RestoreCostDisplay
        {
            private static void Prefix(SavedItemDisplay __instance) => __instance.GetComponent<CraftRewardPreview>()?.Restore();
        }

        private sealed class CraftRewardPreview : MonoBehaviour
        {
            private SpriteRenderer icon;
            private SpriteRenderer reward;
            private TMP_Text amountText;
            private TMP_Text arrow;
            private Vector3 originalScale;
            private Vector3 originalIconPosition;
            private Vector3 originalTextPosition;
            private float nextUpdate;
            private bool bound;
            private string locationName;

            internal void Bind(string location)
            {
                Restore();
                locationName = location;
                var display = GetComponent<SavedItemDisplay>();
                icon = (SpriteRenderer)AccessTools.Field(typeof(SavedItemDisplay), "icon").GetValue(display);
                amountText = (TMP_Text)AccessTools.Field(typeof(SavedItemDisplay), "amountText").GetValue(display);
                originalScale = icon.transform.localScale;
                originalIconPosition = icon.transform.localPosition;
                originalTextPosition = amountText.transform.localPosition;
                if (reward == null)
                {
                    reward = Instantiate(icon, icon.transform.parent);
                    arrow = Instantiate(amountText, amountText.transform.parent);
                    arrow.rectTransform.pivot = new Vector2(.5f, .5f);
                    arrow.rectTransform.sizeDelta = new Vector2(1f, 1f);
                    arrow.alignment = TextAlignmentOptions.Center;
                    arrow.text = "->";
                }
                icon.transform.localPosition = originalIconPosition + Vector3.left * 1.8f;
                amountText.transform.localPosition = originalTextPosition + Vector3.left * 1.8f;
                reward.transform.localPosition = originalIconPosition + Vector3.right * 1.8f;
                arrow.transform.localPosition = originalIconPosition;
                reward.gameObject.SetActive(true);
                arrow.gameObject.SetActive(true);
                bound = true;
                nextUpdate = 0;
                Update();
            }

            internal void Restore()
            {
                if (bound)
                {
                    icon.transform.localPosition = originalIconPosition;
                    amountText.transform.localPosition = originalTextPosition;
                    reward.gameObject.SetActive(false);
                    arrow.gameObject.SetActive(false);
                }
                bound = false;
            }

            private void Update()
            {
                if (!bound || Time.unscaledTime < nextUpdate) return;
                nextUpdate = Time.unscaledTime + .25f;
                var preview = ItemPreview.Get(locationName, true, true);
                reward.sprite = preview?.Icon ?? RandomizerPlugin.Instance?.ArchipelagoIcon;
                reward.transform.localScale = originalScale * (preview?.Scale ?? 1f);
            }
        }
    }
}
