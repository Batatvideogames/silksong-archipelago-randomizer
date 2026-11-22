using System.Linq;
using HutongGames.PlayMaker;
using UnityEngine;

namespace SilksongRandomizer.Patches
{
    internal sealed class RagingConchflyGate : MonoBehaviour
    {
        private BattleScene battle;
        private Collider2D trigger;
        private PlayMakerFSM[] gates;
        private SaveState owner;
        private bool closed;

        internal void Configure(BattleScene encounter)
        {
            battle = encounter;
            owner = SaveState.Instance;
            trigger = encounter.GetComponent<Collider2D>();
            string[] names = { "Battle Gate Conch (1)", "Battle Gate Conch (3)", "Battle Gate Conch (5)" };
            gates = new PlayMakerFSM[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                Transform gate = encounter.gates.transform.Find(names[i]);
                gates[i] = gate == null ? null : gate.GetComponent<PlayMakerFSM>();
                if (gates[i] == null) { enabled = false; return; }
            }
            foreach (PlayMakerFSM gate in gates)
                foreach (string name in new[] { "Close Pause", "Close 1" })
                {
                    FsmState state = gate.Fsm.GetState(name);
                    FsmState open = gate.Fsm.GetState("Open");
                    if (state == null || open == null) { enabled = false; return; }
                    state.Transitions = state.Transitions.Append(new FsmTransition {
                        FsmEvent = FsmEvent.GetFsmEvent("BG OPEN"), ToState = open.Name, ToFsmState = open
                    }).ToArray();
                }
        }

        private void Update()
        {
            if (owner != SaveState.Instance || battle == null || ArenaSoulGatePatches.Completed(battle) ||
                ArenaSoulGatePatches.Started(battle)) { enabled = false; return; }
            HeroController hero = HeroController.instance;
            if (!ArenaSoulGatePatches.PlayerReady(hero) || trigger == null || !trigger.enabled) return;
            if (!closed && hero.sceneEntryGate?.name != "left1")
            {
                foreach (PlayMakerFSM gate in gates)
                    if (gate.ActiveStateName != "Opened") return;
                foreach (PlayMakerFSM gate in gates) gate.SendEvent("BG CLOSE");
                closed = true;
            }
            if (trigger.OverlapPoint(hero.transform.position) &&
                EncounterAvailabilityPatches.CanStartRagingConchfly("Coral_27", "Battle Scene") &&
                ArenaSoulGatePatches.SoulsReady(battle)) battle.StartBattle();
        }
    }
}
