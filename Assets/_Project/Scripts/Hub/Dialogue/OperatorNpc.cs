using System;
using System.Collections.Generic;
using DG.Tweening;
using Elevator.Core.Interaction;
using Elevator.Core.Localization;
using Elevator.Core.Save;
using Elevator.Items;
using UnityEngine;

namespace Elevator.Hub
{
    /// <summary>
    /// The elevator operator. Greets the player when the hub opens (first visit, after a death,
    /// after an escape...) and, when clicked, asks where to go: picking a floor presses that
    /// button on the panel, so the normal ride plays. Also answers a few questions.
    /// </summary>
    public sealed class OperatorNpc : MonoBehaviour, IWorldClickable
    {
        [SerializeField] private OperatorScriptSO script;
        [SerializeField] private DialogueBox dialogue;
        [SerializeField] private ElevatorPanel panel;
        [SerializeField] private Sprite portrait;
        [SerializeField] private Transform body;
        [SerializeField] private WorldHoverOutline outline;
        [SerializeField] private MetaUpgradeDatabaseSO upgrades;

        [Header("Patch-up (heal for scrap, during a run)")]
        [SerializeField] private RunStateSO runState;
        [SerializeField, Min(0)] private int healCost = 15;
        [Tooltip("Share of max health restored per purchase.")]
        [SerializeField, Range(0.05f, 1f)] private float healFraction = 0.5f;
        [SerializeField, Min(0f)] private float greetDelay = 1.1f;

        private bool _riding;
        private Elevator.Core.Puppets.OperatorPuppet _puppet;
        private int _tipIndex;

        public bool IsInteractable => !_riding && dialogue != null && !dialogue.IsOpen;

        private string Speaker => Loc.Get(script.SpeakerKey, "Operator");

        private void Awake()
        {
            if (body == null) body = transform;
            _puppet = GetComponentInChildren<Elevator.Core.Puppets.OperatorPuppet>();
            _tipIndex = UnityEngine.Random.Range(0, 100);
        }

        private void OnEnable()
        {
            if (dialogue != null) dialogue.LineStarted += Bob;
            if (panel != null) panel.FloorSelected += OnFloorSelected;
        }

        private void OnDisable()
        {
            if (dialogue != null) dialogue.LineStarted -= Bob;
            if (panel != null) panel.FloorSelected -= OnFloorSelected;
        }

        private async void Start()
        {
            TripOutcome outcome = RunHistory.TakeOutcome();
            bool firstVisit = RunHistory.HubVisits <= 1 && outcome == TripOutcome.None;
            string[] lines = firstVisit ? script.FirstVisit
                : outcome == TripOutcome.Died ? PickDeathLine()
                : outcome == TripOutcome.Escaped ? script.AfterEscape
                : outcome == TripOutcome.Returned ? script.AfterReturn
                : outcome == TripOutcome.Trained ? script.AfterTutorial
                : null;
            if (lines == null || lines.Length == 0) return;

            await Awaitable.WaitForSecondsAsync(greetDelay);
            if (this == null || _riding) return;
            if (_puppet != null) _puppet.Wave();
            if (firstVisit || outcome == TripOutcome.Escaped || outcome == TripOutcome.Trained) SayAll(lines, 0, null);
            else SayAll(new[] { lines[UnityEngine.Random.Range(0, lines.Length)] }, 0, null);
        }

        /// <summary>One line per death, in order (the list loops once exhausted).</summary>
        private string[] PickDeathLine()
        {
            if (script.AfterDeath.Length == 0) return null;
            int i = Mathf.Max(0, RunHistory.Deaths - 1) % script.AfterDeath.Length;
            return new[] { script.AfterDeath[i] };
        }

        // ------------------------------------------------------------------ clicking

        public void OnPointerEnter()
        {
            if (outline != null) outline.Show(true);
        }

        public void OnPointerExit()
        {
            if (outline != null) outline.Show(false);
        }

        public void OnPointerClick()
        {
            if (!IsInteractable) return;
            if (outline != null) outline.Show(false);
            AskWhere();
        }

        private void AskWhere()
        {
            var floors = new List<ElevatorButton>();
            if (panel != null)
            {
                foreach (ElevatorButton b in panel.Buttons)
                {
                    if (b != null && b.Floor != null && b.State == FloorButtonState.Available) floors.Add(b);
                }
            }
            floors.Sort((a, b) => b.Floor.FloorNumber.CompareTo(a.Floor.FloorNumber));

            var options = new List<string>();
            var actions = new List<Action>();
            foreach (ElevatorButton b in floors)
            {
                ElevatorButton button = b;
                options.Add(string.Format(Loc.Get(script.OptionFloorFormat, "{0}"), FloorName(button.Floor)));
                actions.Add(() => GoTo(button));
            }
            if (CanHeal)
            {
                options.Add(string.Format(Loc.Get("op.heal.option", "Patch me up (+{0}% health) - {1} scrap"),
                                          Mathf.RoundToInt(healFraction * 100f), healCost));
                actions.Add(Heal);
            }
            if (upgrades != null && upgrades.Upgrades.Count > 0)
            {
                options.Add(string.Format(Loc.Get(script.OptionRepair, "Repair the cabin ({0} scrap)"), MetaProgress.Scrap));
                actions.Add(() => AskRepair(true));
            }
            options.Add(Loc.Get(script.OptionAsk, "I have a question."));
            actions.Add(AskQuestions);
            options.Add(Loc.Get(script.OptionTip, "Any advice?"));
            actions.Add(() => SayAll(new[] { NextTip() }, 0, AskWhere));
            options.Add(Loc.Get(script.OptionLeave, "Nowhere for now."));
            actions.Add(() => SayAll(script.Leave, 0, null));

            string question = floors.Count == 0 && script.NoFloor.Length > 0 ? Pick(script.NoFloor) : Pick(script.Question);
            dialogue.Ask(Speaker, portrait, Loc.Get(question, question), options, i => actions[i]());
        }

        private void AskQuestions()
        {
            var options = new List<string>
            {
                Loc.Get(script.OptionWhere, "Where are we?"),
                Loc.Get(script.OptionWho, "Who are you?"),
                Loc.Get(script.OptionBack, "Never mind.")
            };
            var actions = new List<Action>
            {
                () => SayAll(script.AnswerWhere, 0, AskWhere),
                () => SayAll(script.AnswerWho, 0, AskWhere),
                AskWhere
            };
            string intro = script.AskIntro.Length > 0 ? Pick(script.AskIntro) : "...";
            dialogue.Ask(Speaker, portrait, Loc.Get(intro, intro), options, i => actions[i]());
        }

        /// <summary>Permanent cabin upgrades: pick one to pay for it with scrap.</summary>
        private void AskRepair(bool firstTime, string lineKeyOverride = null)
        {
            var options = new List<string>();
            var actions = new List<Action>();
            foreach (MetaUpgradeSO u in upgrades.Upgrades)
            {
                if (u == null) continue;
                MetaUpgradeSO up = u;
                string name = Loc.Get(up.NameKey, up.Id);
                options.Add(up.IsMaxed
                    ? string.Format(Loc.Get(script.RepairMaxedFormat, "{0} (done)"), name)
                    : string.Format(Loc.Get(script.RepairUpgradeFormat, "{0} {1}/{2} - {3} scrap"), name, up.Level + 1, up.MaxLevel, up.NextCost));
                actions.Add(() => Buy(up));
            }
            options.Add(Loc.Get(script.OptionBack, "Never mind."));
            actions.Add(AskWhere);

            string key = lineKeyOverride ?? (script.RepairIntro.Length > 0 ? Pick(script.RepairIntro) : "...");
            string text = string.Format(Loc.Get(key, key), MetaProgress.Scrap);
            dialogue.Ask(Speaker, portrait, text, options, i => actions[i]());
        }

        // Only mid-run and only when hurt: the next floor spawns the player with this health.
        private bool CanHeal => runState != null && runState.HasActiveRun && runState.Data.MaxHealth > 0f
                                && runState.Data.CurrentHealth < runState.Data.MaxHealth;

        private void Heal()
        {
            if (!MetaProgress.TrySpend(healCost))
            {
                dialogue.Say(Speaker, portrait, Loc.Get("op.heal.poor", "No scrap, no bandages. Come back with more."), AskWhere);
                return;
            }
            RunSaveData d = runState.Data;
            d.CurrentHealth = Mathf.Min(d.MaxHealth, d.CurrentHealth + d.MaxHealth * healFraction);
            Bob();
            string line = string.Format(Loc.Get("op.heal.done", "There. Good as new. Mostly. ({0}/{1})"),
                                        Mathf.RoundToInt(d.CurrentHealth), Mathf.RoundToInt(d.MaxHealth));
            dialogue.Say(Speaker, portrait, line, AskWhere);
        }

        private void Buy(MetaUpgradeSO upgrade)
        {
            if (upgrade.IsMaxed)
            {
                AskRepair(false);
                return;
            }
            if (!upgrade.TryBuy())
            {
                AskRepair(false, script.RepairTooPoor.Length > 0 ? Pick(script.RepairTooPoor) : null);
                return;
            }
            Bob();
            string line = script.RepairBought.Length > 0 ? Pick(script.RepairBought) : "...";
            dialogue.Say(Speaker, portrait,
                string.Format(Loc.Get(line, line), Loc.Get(upgrade.NameKey, upgrade.Id), Loc.Get(upgrade.DescKey, "")),
                () => AskRepair(false));
        }

        private void GoTo(ElevatorButton button)
        {
            string line = string.Format(Loc.Get(Pick(script.FloorConfirm), "{0}."), FloorName(button.Floor));
            dialogue.Say(Speaker, portrait, line, () =>
            {
                dialogue.Close();
                button.OnPointerClick(); // lights the button and starts the normal ride
            });
        }

        private void OnFloorSelected(ElevatorFloorSO floor)
        {
            _riding = true;
            if (dialogue != null) dialogue.Close();
        }

        // ------------------------------------------------------------------ helpers

        private void SayAll(string[] keys, int index, Action then)
        {
            if (keys == null || index >= keys.Length)
            {
                if (then != null) then();
                else dialogue.Close();
                return;
            }
            dialogue.Say(Speaker, portrait, Loc.Get(keys[index], keys[index]), () => SayAll(keys, index + 1, then));
        }

        private string NextTip()
        {
            if (script.Tips.Length == 0) return "...";
            _tipIndex = (_tipIndex + 1) % script.Tips.Length;
            return script.Tips[_tipIndex];
        }

        private static string Pick(string[] keys) => keys.Length == 0 ? "..." : keys[UnityEngine.Random.Range(0, keys.Length)];

        private static string FloorName(ElevatorFloorSO floor) =>
            Loc.Get($"floor.{floor.FloorNumber}.name", floor.DisplayName);

        private void Bob()
        {
            if (_puppet != null) _puppet.TalkFor(1.8f);
            if (body == null) return;
            DOTween.Kill(this, complete: true); // only our talk bob; the idle breathing keeps running
            body.DOPunchPosition(new Vector3(0f, 0.035f, 0f), 0.28f, 4, 0.5f).SetId(this).SetLink(gameObject);
        }
    }
}
