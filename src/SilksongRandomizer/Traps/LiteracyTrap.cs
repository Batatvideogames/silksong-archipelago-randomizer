using HarmonyLib;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TeamCherry.Localization;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SilksongRandomizer
{
    internal static class LiteracyTrap
    {
        private static readonly FieldInfo DialogueInstance = AccessTools.Field(typeof(DialogueBox), "_instance");
        private static readonly FieldInfo DialogueRunning = AccessTools.Field(typeof(DialogueBox), "isDialogueRunning");
        private static readonly List<string[]> Dialogues = LoadDialogues();
        private static int pending;
        private static HeroController owner;
        private static SaveState saveOwner;
        private static int controlVersion;
        private static int sceneHandle;
        private static List<string> pages;
        private static int page;
        private static float openedAt;
        private static float pageOpenedAt;
        private static float nextStart;
        private static bool revealed;
        private static bool recoveringFromHit;
        private static GameObject displayRoot;
        private static TMProOld.TextMeshPro displayText;

        internal static void Trigger()
        {
            if (pending < int.MaxValue) pending++;
        }

        private static bool HasConversation()
        {
            if (DialogueInstance == null || DialogueRunning == null) return true;
            var box = DialogueInstance.GetValue(null) as DialogueBox;
            return box == null || (bool)DialogueRunning.GetValue(box);
        }

        private static bool IsGameplayReady(HeroController hero)
        {
            GameManager manager = GameManager.SilentInstance;
            PlayerData data = PlayerData.instance;
            return hero != null && hero.cState != null && manager != null && data != null &&
                manager.GameState == GlobalEnums.GameState.PLAYING && manager.IsGameplayScene() &&
                !manager.IsMemoryScene() && !manager.isPaused && !manager.RespawningHero &&
                !manager.IsLoadingSceneTransition && !manager.IsInSceneTransition &&
                !TransitionPoint.IsTransitionBlocked && !BossSceneController.IsTransitioning &&
                !data.HasStoredMemoryState && !data.isInventoryOpen && !data.atBench &&
                !data.disablePause && !hero.cState.transitioning && !hero.cState.dead &&
                !hero.cState.hazardDeath && !hero.cState.hazardRespawning &&
                !RandomizerPlugin.IsConnectionGuiOpen && !GenericMessageCanvas.IsActive &&
                InteractManager.BlockingInteractable == null && !HasConversation();
        }

        internal static bool CanProcessReceivedItems(HeroController hero)
        {
            return pages != null && hero == owner && HeroController.ControlVersion == controlVersion &&
                hero.controlReqlinquished && saveOwner == SaveState.Instance && IsGameplayReady(hero);
        }

        internal static List<string[]> ParseDialogues(string text)
        {
            var result = new List<string[]>();
            var passage = new List<string>();
            using (var reader = new StringReader(text ?? string.Empty))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (!string.IsNullOrWhiteSpace(line))
                        passage.Add(line);
                    else if (passage.Count > 0)
                    {
                        result.Add(passage.ToArray());
                        passage.Clear();
                    }
                }
            }
            if (passage.Count > 0) result.Add(passage.ToArray());
            return result;
        }

        internal static void Update()
        {
            try
            {
                HeroController hero = HeroController.SilentInstance;
                if (pages != null)
                {
                    if (owner == null || hero != owner || saveOwner != SaveState.Instance ||
                        SceneManager.GetActiveScene().handle != sceneHandle ||
                        HeroController.ControlVersion != controlVersion ||
                        (!owner.controlReqlinquished && !recoveringFromHit) ||
                        !IsGameplayReady(owner) || Time.unscaledTime - openedAt >= 60f)
                    {
                        Close();
                        return;
                    }
                    if (recoveringFromHit && owner.CanTakeControl())
                    {
                        owner.RelinquishControl();
                        controlVersion = HeroController.ControlVersion;
                        recoveringFromHit = false;
                    }
                    InputHandler input = GameManager.SilentInstance.inputHandler;
                    if (Time.unscaledTime - pageOpenedAt >= 0.2f && input.WasSkipButtonPressed)
                    {
                        if (!revealed && (Time.unscaledTime - pageOpenedAt) * RevealSpeed < pages[page].Length)
                            revealed = true;
                        else if (++page >= pages.Count)
                            Close();
                        else
                        {
                            pageOpenedAt = Time.unscaledTime;
                            revealed = false;
                        }
                    }
                    return;
                }
                if (pending <= 0 || Time.unscaledTime < nextStart || !IsGameplayReady(hero) ||
                    !hero.CanTakeControl() || !hero.cState.onGround || hero.cState.isSprinting ||
                    hero.cState.isToolThrowing || hero.cState.swimming || hero.cState.superDashing ||
                    hero.sprintFSM?.FsmVariables.FindFsmBool("Is Sprinting")?.Value == true)
                    return;

                pending--;
                if (Dialogues.Count == 0) return;
                var dialogue = new List<string>(Dialogues[UnityEngine.Random.Range(0, Dialogues.Count)]);
                owner = hero;
                saveOwner = SaveState.Instance;
                sceneHandle = SceneManager.GetActiveScene().handle;
                pages = dialogue;
                CreateDisplay();
                try { hero.RelinquishControl(); }
                finally { controlVersion = HeroController.ControlVersion; }
                recoveringFromHit = false;
                page = 0;
                openedAt = pageOpenedAt = Time.unscaledTime;
                revealed = false;
            }
            catch (Exception ex)
            {
                pending = 0;
                Close();
                RandomizerPlugin.Log?.LogWarning("[RANDOMIZER] Literacy Trap ended: " + ex.Message);
            }
        }

        private const float RevealSpeed = 65f;

        internal static void Close()
        {
            HeroController hero = owner;
            bool hadPages = pages != null;
            owner = null;
            saveOwner = null;
            pages = null;
            if (displayRoot != null)
            {
                displayRoot.SetActive(false);
                UnityEngine.Object.Destroy(displayRoot);
            }
            displayRoot = null;
            displayText = null;
            recoveringFromHit = false;
            if (!hadPages) return;
            nextStart = Time.unscaledTime + 3f;
            try
            {
                if (hero != null && hero == HeroController.SilentInstance &&
                    HeroController.ControlVersion == controlVersion && hero.controlReqlinquished &&
                    hero.cState != null && !hero.cState.dead && !hero.cState.hazardDeath &&
                    !hero.cState.hazardRespawning && !hero.cState.transitioning &&
                    SceneManager.GetActiveScene().handle == sceneHandle &&
                    GameManager.SilentInstance != null && !GameManager.SilentInstance.RespawningHero &&
                    !GameManager.SilentInstance.IsInSceneTransition &&
                    !GameManager.SilentInstance.IsLoadingSceneTransition && !BossSceneController.IsTransitioning)
                    hero.RegainControl();
            }
            catch (Exception ex)
            {
                RandomizerPlugin.Log?.LogWarning("[RANDOMIZER] Literacy Trap control cleanup failed: " + ex.Message);
            }
        }

        internal static void Reset()
        {
            pending = 0;
            Close();
        }

        private static List<string[]> LoadDialogues()
        {
            using (Stream stream = typeof(LiteracyTrap).Assembly.GetManifestResourceStream(
                "SilksongRandomizer.LiteracyTrap.txt"))
            {
                if (stream == null) return new List<string[]>();
                using (var reader = new StreamReader(stream))
                    return ParseDialogues(reader.ReadToEnd());
            }
        }

        private static void CreateDisplay()
        {
            var box = DialogueInstance.GetValue(null) as DialogueBox;
            var template = AccessTools.Field(typeof(DialogueBox), "textMesh").GetValue(box) as TMProOld.TextMeshPro;
            var playerAppearance = AccessTools.Field(typeof(DialogueBox), "playerAppearance").GetValue(box) as GameObject;
            var stop = AccessTools.Field(typeof(DialogueBox), "stopAnimator").GetValue(box) as Animator;
            if (box == null || template == null) throw new InvalidOperationException("Dialogue visuals are unavailable.");
            displayRoot = new GameObject("Literacy Trap Dialogue");
            displayRoot.SetActive(false);
            displayRoot.layer = box.gameObject.layer;
            displayRoot.transform.SetParent(box.transform.parent, false);
            displayRoot.transform.localPosition = (Vector3)AccessTools.Field(typeof(DialogueBox), "initialPos").GetValue(box);
            displayRoot.transform.localRotation = box.transform.localRotation;
            displayRoot.transform.localScale = box.transform.localScale;
            var sourceSorting = box.GetComponent<UnityEngine.Rendering.SortingGroup>();
            if (sourceSorting != null)
            {
                var sorting = displayRoot.AddComponent<UnityEngine.Rendering.SortingGroup>();
                sorting.sortingLayerID = sourceSorting.sortingLayerID;
                sorting.sortingOrder = sourceSorting.sortingOrder + 1;
            }
            foreach (var source in box.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if ((playerAppearance != null && source.transform.IsChildOf(playerAppearance.transform)) ||
                    (stop != null && source.transform.IsChildOf(stop.transform))) continue;
                var visual = new GameObject(source.name);
                visual.layer = source.gameObject.layer;
                visual.transform.SetParent(displayRoot.transform, false);
                visual.transform.localPosition = box.transform.InverseTransformPoint(source.transform.position);
                visual.transform.localRotation = Quaternion.Inverse(box.transform.rotation) * source.transform.rotation;
                Vector3 scale = source.transform.lossyScale;
                Vector3 parentScale = box.transform.lossyScale;
                visual.transform.localScale = new Vector3(scale.x / parentScale.x, scale.y / parentScale.y, scale.z / parentScale.z);
                var sprite = visual.AddComponent<SpriteRenderer>();
                sprite.sprite = source.sprite;
                sprite.sharedMaterial = source.sharedMaterial;
                sprite.color = new Color(source.color.r, source.color.g, source.color.b, 1f);
                sprite.sortingLayerID = source.sortingLayerID;
                sprite.sortingOrder = source.sortingOrder;
                sprite.drawMode = source.drawMode;
                sprite.size = source.size;
                sprite.flipX = source.flipX;
                sprite.flipY = source.flipY;
            }
            var textObject = UnityEngine.Object.Instantiate(template.gameObject, displayRoot.transform, false);
            foreach (var behaviour in textObject.GetComponentsInChildren<MonoBehaviour>(true))
                if (!(behaviour is TMProOld.TMP_Text) && !(behaviour is TMProOld.TextContainer))
                    UnityEngine.Object.DestroyImmediate(behaviour);
            displayText = textObject.GetComponent<TMProOld.TextMeshPro>();
            textObject.SetActive(true);
            displayRoot.SetActive(true);
            displayText.color = Color.white;
            displayText.richText = false;
            displayText.text = string.Empty;
            displayText.maxVisibleCharacters = 0;
            displayText.pageToDisplay = 1;
            displayText.enabled = true;
            displayText.renderer.enabled = true;
        }

        internal static void Draw()
        {
            if (pages == null || owner == null) return;
            try
            {
                if (displayRoot == null || displayText == null)
                {
                    Close();
                    return;
                }
                string text = pages[page];
                if (displayText.text != text) displayText.text = text;
                displayText.maxVisibleCharacters = revealed ? int.MaxValue :
                    (int)((Time.unscaledTime - pageOpenedAt) * RevealSpeed);
            }
            catch (Exception ex)
            {
                Close();
                RandomizerPlugin.Log?.LogWarning("[RANDOMIZER] Literacy Trap display closed: " + ex.Message);
            }
        }

        [HarmonyPatch(typeof(HeroController), nameof(HeroController.TakeDamage))]
        private static class DamageRecovery
        {
            private static void Postfix(HeroController __instance)
            {
                if (pages == null || __instance != owner) return;
                if (__instance.cState.dead || __instance.cState.hazardDeath ||
                    __instance.cState.hazardRespawning || PlayerData.instance.health <= 0)
                    Close();
                else if (HeroController.ControlVersion == controlVersion && !__instance.controlReqlinquished)
                    recoveringFromHit = true;
            }
        }

        [HarmonyPatch(typeof(DialogueBox), nameof(DialogueBox.StartConversation),
            new Type[] { typeof(string), typeof(NPCControlBase), typeof(bool),
                typeof(DialogueBox.DisplayOptions), typeof(Action), typeof(Action) })]
        private static class ConversationCleanup
        {
            private static void Prefix() => Close();
        }

        [HarmonyPatch(typeof(HeroController), nameof(HeroController.CanOpenInventory))]
        private static class InventoryGuard
        {
            private static void Postfix(HeroController __instance, ref bool __result)
            {
                if (__instance == owner && pages != null) __result = false;
            }
        }
    }

}
