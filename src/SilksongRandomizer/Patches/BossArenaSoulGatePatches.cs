using System;
using System.Linq;
using HarmonyLib;
using HutongGames.PlayMaker.Actions;
using UnityEngine;

namespace SilksongRandomizer.Patches
{
    [HarmonyPatch(typeof(PlayMakerFSM), "Start")]
    internal static class BossArenaSoulGatePatches
    {
        private static void Postfix(PlayMakerFSM __instance)
        {
            if (SaveState.Instance == null) return;
            string scene = __instance.gameObject.scene.name.ToLowerInvariant();
            string path = Utils.GetHierarchyPath(__instance.transform);
            bool matches = scene == "cog_dancers" && path == "Boss Scene" && __instance.FsmName == "Sequence" ||
                scene == "shellwood_18" && path == "Boss Scene Parent/Boss Scene" && __instance.FsmName == "Battle Control" ||
                scene == "coral_11" && path == "Black Thread States Thread Only Variant/Normal World/Boss Scene" && __instance.FsmName == "Control" ||
                scene == "library_13" && path == "Grand Stage Scene" && __instance.FsmName == "Control";
            if (matches && __instance.GetComponent<BossArenaSoulGate>() == null)
                __instance.gameObject.AddComponent<BossArenaSoulGate>();
        }

        [HarmonyPatch(typeof(SendEventByName), nameof(SendEventByName.OnEnter))]
        private static class BattleStarting
        {
            private static void Prefix(SendEventByName __instance)
            {
                if (__instance.sendEvent.Value == "BG CLOSE")
                    __instance.Fsm.GameObject.GetComponentInParent<BossArenaSoulGate>()?.Release(false);
            }
        }
    }

    internal sealed class BossArenaSoulGate : MonoBehaviour
    {
        private SaveState owner;
        private PlayMakerFSM[] closed;
        private PlayMakerFSM[] entryGates;
        private string boss;
        private BoxCollider2D floor;
        private Vector2 floorSize, floorOffset;
        private Animator returnDoor;
        private bool doorEnabled;
        private int doorState;
        private float doorTime;
        private int startup = 2;
        private GameObject splinterVines;

        private void Awake() => owner = SaveState.Instance;

        private void Update()
        {
            if (owner != SaveState.Instance) { enabled = false; return; }
            HeroController hero = HeroController.instance;
            if (startup > 0) { startup--; return; }
            if (!ArenaSoulGatePatches.PlayerReady(hero)) return;
            if (closed != null)
            {
                if (BossSoulState.IsMissing(owner, boss))
                {
                    foreach (PlayMakerFSM gate in entryGates)
                        if (gate != null && (gate.ActiveStateName == "Closed" || gate.ActiveStateName == "Close 2"))
                            gate.SendEvent("BG OPEN");
                    return;
                }
                if (floor != null && hero.transform.position.y <= floor.bounds.max.y + 1f) return;
                Release(true);
                return;
            }
            string scene = gameObject.scene.name.ToLowerInvariant();
            Transform gates;
            bool dancers = scene == "cog_dancers";
            if (dancers)
            {
                boss = "Boss: Cogwork Dancers";
                if (PlayerData.instance.defeatedCogworkDancers) { enabled = false; return; }
                gates = transform.Find("Battle Gates");
            }
            else if (scene == "shellwood_18")
            {
                boss = "Boss: Sister Splinter";
                if (PlayerData.instance.defeatedSplinterQueen) { enabled = false; return; }
                gates = transform.Find("Battle Gates");
            }
            else if (scene == "coral_11")
            {
                boss = "Boss: Great Conchflies";
                if (PlayerData.instance.defeatedCoralDrillers) { enabled = false; return; }
                gates = transform.Find("Gates");
            }
            else
            {
                Transform stage = transform.Find("Boss Scene Trobbio");
                boss = "Boss: Trobbio";
                if (stage == null || !stage.gameObject.activeInHierarchy)
                {
                    stage = transform.Find("Boss Scene TormentedTrobbio");
                    boss = "Boss: Tormented Trobbio";
                }
                if (stage == null || !stage.gameObject.activeInHierarchy) return;
                if (boss == "Boss: Trobbio" ? PlayerData.instance.defeatedTrobbio : PlayerData.instance.defeatedTormentedTrobbio)
                { enabled = false; return; }
                gates = stage.Find("Gates");
            }
            if (!BossSoulState.IsMissing(owner, boss)) { enabled = false; return; }
            if (gates == null) return;
            if (!gates.gameObject.activeSelf) gates.gameObject.SetActive(true);
            if (!gates.gameObject.activeInHierarchy) return;
            var all = gates.GetComponentsInChildren<PlayMakerFSM>()
                .Where(gate => gate.FsmName == "BG Control").ToArray();
            if (all.Length == 0 || all.Any(gate => gate.ActiveStateName != "Opened" && gate.ActiveStateName != "Closed" &&
                gate.ActiveStateName != "Close 2" && gate.ActiveStateName != "Quick Open" && gate.ActiveStateName != "Open")) return;
            float middle = (all.Min(gate => gate.transform.position.x) + all.Max(gate => gate.transform.position.x)) / 2f;
            string entry = hero.sceneEntryGate?.name;
            bool below = dancers && (entry == "bot1" || entry == "bot2");
            bool fromLeft = entry == "left1" || dancers && entry == "top1" ||
                entry != "right1" && entry != "right2" && entry != "door1" && entry != "top1" && hero.transform.position.x < middle;
            if (scene == "shellwood_18")
            {
                if (!CloseSplinterPassage(fromLeft, all[0].gameObject.layer)) return;
                closed = Array.Empty<PlayMakerFSM>();
                entryGates = all;
                foreach (PlayMakerFSM gate in all) gate.SendEvent("BG OPEN");
                return;
            }
            if (below && !OpenReturnFloor(gates, entry)) return;
            closed = all.Where(gate => below || (gate.transform.position.x > middle) == fromLeft).ToArray();
            entryGates = all.Except(closed).ToArray();
            foreach (PlayMakerFSM gate in all)
                gate.SendEvent(closed.Contains(gate) ? "BG CLOSE" : "BG OPEN");
        }

        internal void Release(bool open)
        {
            if (!enabled || closed == null || owner != SaveState.Instance || BossSoulState.IsMissing(owner, boss)) return;
            RestoreFloor();
            if (splinterVines != null) Destroy(splinterVines);
            if (open)
                foreach (PlayMakerFSM gate in closed)
                    if (gate != null)
                    {
                        if (boss == "Boss: Great Conchflies" &&
                            (gate.ActiveStateName == "Close Pause" || gate.ActiveStateName == "Close 1"))
                            gate.SetState("Open");
                        else gate.SendEvent("BG OPEN");
                    }
            enabled = false;
        }

        private bool CloseSplinterPassage(bool fromLeft, int layer)
        {
            Transform source = transform.Find(fromLeft ? "Approaches/Approach L/Gate Trigger R" :
                "Approaches/Approach R/Gate Trigger L");
            if (source == null) return false;
            var spikes = source.GetComponentsInChildren<tk2dSprite>(true)
                .Where(sprite => sprite.GetComponent<PolygonCollider2D>() != null).ToArray();
            if (spikes.Length == 0 || spikes.Any(sprite =>
                sprite.GetComponent<tk2dSpriteAnimator>()?.GetClipByName("Spear Down") == null)) return false;
            splinterVines = new GameObject("Soul Gate Vines");
            splinterVines.transform.SetParent(transform, false);
            foreach (tk2dSprite original in spikes)
            {
                var vine = new GameObject(original.name) { layer = layer };
                vine.transform.SetParent(splinterVines.transform, false);
                vine.transform.SetPositionAndRotation(original.transform.position, original.transform.rotation);
                vine.transform.localScale = original.transform.lossyScale;
                var frame = original.GetComponent<tk2dSpriteAnimator>().GetClipByName("Spear Down").frames.Last();
                var sprite = vine.AddComponent<tk2dSprite>();
                sprite.SetSprite(frame.spriteCollection, frame.spriteId);
                sprite.color = original.color;
                sprite.scale = original.scale;
                var originalCollider = original.GetComponent<PolygonCollider2D>();
                var collider = vine.AddComponent<PolygonCollider2D>();
                collider.offset = originalCollider.offset;
                collider.pathCount = originalCollider.pathCount;
                for (int i = 0; i < collider.pathCount; i++) collider.SetPath(i, originalCollider.GetPath(i));
            }
            return true;
        }

        private bool OpenReturnFloor(Transform gates, string entry)
        {
            Transform ground = gates.Find("gate ground");
            if (ground == null) return false;
            var controller = ground.GetComponent<PlayMakerFSM>();
            if (controller == null || controller.ActiveStateName != "Closed") return false;
            var solid = ground.Find("ground consistency terrain collider")?.GetComponent<BoxCollider2D>();
            var middle = ground.Find("ground mid terrain collider")?.GetComponent<BoxCollider2D>();
            Transform door = ground.Find(entry == "bot1" ? "Cog Dancers Trapdoor" : "Cog Dancers Trapdoor (1)");
            Animator animator = door == null ? null : door.GetComponent<Animator>();
            if (solid == null || middle == null || animator == null) return false;
            floor = solid;
            floorSize = solid.size;
            floorOffset = solid.offset;
            returnDoor = animator;
            doorEnabled = animator.enabled;
            var state = animator.GetCurrentAnimatorStateInfo(0);
            doorState = state.fullPathHash;
            doorTime = state.normalizedTime;
            Vector2 min = floorOffset - floorSize / 2f, max = floorOffset + floorSize / 2f;
            float edge = ground.InverseTransformPoint(middle.transform.TransformPoint(
                middle.offset + new Vector2((entry == "bot1" ? -1 : 1) * middle.size.x / 2f, 0))).x;
            if (entry == "bot1") min.x = edge;
            else max.x = edge;
            solid.offset = (min + max) / 2f;
            solid.size = max - min;
            animator.enabled = true;
            animator.Play("Opened", 0, 0f);
            animator.Update(0f);
            return true;
        }

        private void RestoreFloor()
        {
            if (floor != null) { floor.size = floorSize; floor.offset = floorOffset; }
            if (returnDoor != null)
            {
                returnDoor.enabled = true;
                returnDoor.Play(doorState, 0, doorTime);
                returnDoor.Update(0f);
                returnDoor.enabled = doorEnabled;
            }
            floor = null;
            returnDoor = null;
        }
    }
}
