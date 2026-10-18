using System.Collections.Generic;
using System.Text;
using DG.Tweening;
using Elevator.Core.Events;
using Elevator.Core.GameFlow;
using Elevator.Core.Localization;
using Elevator.Items;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Elevator.UI
{
    /// <summary>
    /// End-of-run screen: floor, time, kills, weapon, cause of death and the items collected.
    /// CONTINUE tells GameFlow to move on (or reloads the scene when played standalone).
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class RunSummaryPanel : MonoBehaviour
    {
        [SerializeField] private RunSummaryChannelSO summaryChannel;
        [SerializeField] private VoidEventChannelSO continueChannel;
        [SerializeField] private ItemDatabaseSO itemDatabase;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text statsLabel;
        [SerializeField] private TMP_Text statsValues;
        [SerializeField] private RectTransform itemRow;
        [SerializeField] private Button continueButton;
        [SerializeField, Min(0f)] private float showDelay = 1.1f;
        [SerializeField] private Vector2 itemIconSize = new Vector2(40f, 40f);

        private CanvasGroup _group;
        private bool _shown;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.interactable = _group.blocksRaycasts = false;
            if (continueButton != null) continueButton.onClick.AddListener(Continue);
        }

        private void OnEnable()
        {
            if (summaryChannel != null) summaryChannel.Raised += Show;
        }

        private void OnDisable()
        {
            if (summaryChannel != null) summaryChannel.Raised -= Show;
        }

        private void Show(RunSummary s)
        {
            if (_shown) return;
            _shown = true;

            if (title != null) title.text = Loc.Get(s.Victory ? "ui.summary.victory" : "ui.summary.dead", s.Victory ? "ESCAPED" : "YOU DIED");

            var labels = new StringBuilder();
            var values = new StringBuilder();
            void Row(string key, string fallback, string value)
            {
                labels.AppendLine(Loc.Get(key, fallback));
                values.AppendLine(value);
            }
            int minutes = Mathf.FloorToInt(s.Seconds / 60f);
            Row("ui.summary.floor", "Floor", s.Floor.ToString());
            Row("ui.summary.time", "Time", $"{minutes}:{Mathf.FloorToInt(s.Seconds % 60f):00}");
            Row("ui.summary.kills", "Kills", s.Kills.ToString());
            if (!string.IsNullOrEmpty(s.WeaponId)) Row("ui.summary.weapon", "Weapon", Loc.Get($"weapon.{s.WeaponId}.name", s.WeaponId));
            if (!s.Victory) Row("ui.summary.cause", "Killed by", CauseText(s.Cause));
            if (statsLabel != null) statsLabel.text = labels.ToString();
            if (statsValues != null) statsValues.text = values.ToString();

            BuildItems(s.ItemIds);

            _group.DOKill();
            DOTween.To(() => _group.alpha, a => _group.alpha = a, 1f, 0.5f).SetDelay(showDelay).SetUpdate(true)
                .SetTarget(_group).SetLink(gameObject)
                .OnComplete(() => _group.interactable = _group.blocksRaycasts = true);
        }

        private static string CauseText(string cause)
        {
            if (string.IsNullOrEmpty(cause)) return "?";
            if (cause == "escape") return Loc.Get("ui.summary.cause.escape", "The elevator left without you");
            return Loc.Get($"threat.{cause}.name", cause);
        }

        private void BuildItems(List<string> ids)
        {
            if (itemRow == null) return;
            for (int i = itemRow.childCount - 1; i >= 0; i--) Destroy(itemRow.GetChild(i).gameObject);
            foreach (string id in ids)
            {
                ItemData item = itemDatabase != null ? itemDatabase.Find(id) : null;
                if (item == null || item.Icon == null) continue;
                var go = new GameObject(id, typeof(RectTransform));
                go.transform.SetParent(itemRow, false);
                ((RectTransform)go.transform).sizeDelta = itemIconSize;
                var img = go.AddComponent<Image>();
                img.sprite = item.Icon;
                img.preserveAspect = true;
                img.raycastTarget = false;
            }
        }

        private void Continue()
        {
            if (continueButton != null) continueButton.interactable = false;
            if (continueChannel != null && continueChannel.HasListeners) continueChannel.Raise();
            else SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
}
