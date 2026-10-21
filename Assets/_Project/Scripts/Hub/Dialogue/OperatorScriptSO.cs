using UnityEngine;

namespace Elevator.Hub
{
    /// <summary>
    /// What the elevator operator says, as localization keys. Greeting lists are picked by
    /// context (first visit, after a death, after an escape, back from the menu); the death
    /// list is walked in order with the death count so repeat deaths get new lines.
    /// </summary>
    [CreateAssetMenu(menuName = "Elevator/Hub/Operator Script", fileName = "OperatorScript")]
    public sealed class OperatorScriptSO : ScriptableObject
    {
        public string SpeakerKey = "operator.name";

        [Header("Greetings (auto, when entering the hub)")]
        public string[] FirstVisit = new string[0];
        public string[] AfterDeath = new string[0];
        public string[] AfterEscape = new string[0];
        public string[] AfterReturn = new string[0];
        public string[] AfterTutorial = new string[0];

        [Header("Conversation (click the operator)")]
        public string[] Question = new string[0];
        public string OptionFloorFormat = "operator.opt.floor";
        public string OptionWhere = "operator.opt.where";
        public string OptionWho = "operator.opt.who";
        public string OptionTip = "operator.opt.tip";
        public string OptionLeave = "operator.opt.leave";
        public string[] AnswerWhere = new string[0];
        public string[] AnswerWho = new string[0];
        public string[] Tips = new string[0];
        public string[] FloorConfirm = new string[0];
        public string[] NoFloor = new string[0];
        public string[] Leave = new string[0];

        [Header("Cabin repairs (permanent upgrades bought with scrap)")]
        public string OptionAsk = "operator.opt.ask";
        public string OptionRepair = "operator.opt.repair";
        public string OptionBack = "operator.opt.back";
        public string RepairUpgradeFormat = "operator.repair.option";
        public string RepairMaxedFormat = "operator.repair.maxed";
        public string[] RepairIntro = new string[0];
        public string[] RepairBought = new string[0];
        public string[] RepairTooPoor = new string[0];
        public string[] AskIntro = new string[0];
    }
}
