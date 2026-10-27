using System;
using System.Collections.Generic;
using DG.Tweening;
using Elevator.Core.Audio;
using Elevator.Core.Events;
using Elevator.Core.GameFlow;
using Elevator.Core.Localization;
using Elevator.Core.Save;
using Elevator.Items;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Elevator.UI
{
    /// <summary>
    /// Curse-of-the-Dead-Gods style DEFEAT screen: blood-red backdrop, the nemesis card on the
    /// left (what killed you and how much it hurt you), the run in the middle (progress, time,
    /// scrap, kills with "New record!" tags and the items) and the fine print on the right.
    /// Numbers count up. NEXT tells GameFlow to move on (or reloads the scene when standalone).
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class RunSummaryPanel : MonoBehaviour
    {
        [Serializable]
        public sealed class Portrait
        {
            public string Id;
            public Sprite Sprite;
        }

        [Serializable]
        public sealed class StatRow
        {
            public RectTransform Root;
            public TMP_Text Label;
            public TMP_Text Value;
            public GameObject RecordTag;
            public Image Bar;
        }

        [SerializeField] private RunSummaryChannelSO summaryChannel;
        [SerializeField] private VoidEventChannelSO continueChannel;
        [SerializeField] private ItemDatabaseSO itemDatabase;
        [SerializeField] private SoundChannelSO musicChannel;
        [SerializeField] private SoundId deathMusic = SoundId.MusicDeath;

        [Header("Header")]
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text runName;
        [SerializeField] private RectTransform headerOrnament;

        [Header("Nemesis")]
        [SerializeField] private RectTransform nemesisCard;
        [SerializeField] private Image nemesisPortrait;
        [SerializeField] private TMP_Text nemesisName;
        [SerializeField] private TMP_Text nemesisDamage;
        [SerializeField] private Portrait[] portraits = new Portrait[0];
        [SerializeField] private Sprite escapePortrait;

        [Header("Run")]
        [SerializeField] private RectTransform centerCard;
        [SerializeField] private StatRow progressRow;
        [SerializeField] private StatRow timeRow;
        [SerializeField] private StatRow scrapRow;
        [SerializeField] private StatRow killsRow;
        [SerializeField] private RectTransform itemRow;
        [SerializeField] private Vector2 itemIconSize = new Vector2(44f, 44f);

        [Header("Details")]
        [SerializeField] private RectTransform detailCard;
        [SerializeField] private TMP_Text detailLabels;
        [SerializeField] private TMP_Text detailValues;

        [SerializeField] private Button continueButton;
        [SerializeField, Min(0f)] private float showDelay = 1.1f;
        [SerializeField] private SoundCue stampSound;
        [SerializeField] private SoundCue tickSound;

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

        private void Update()
        {
            if (!_group.interactable) return;
            var k = UnityEngine.InputSystem.Keyboard.current;
            if (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame)) Continue();
        }

        // ------------------------------------------------------------------ show

        private void Show(RunSummary s)
        {
            if (_shown) return;
            _shown = true;
            if (musicChannel != null && deathMusic != SoundId.None) musicChannel.Raise(deathMusic);

            if (title != null) title.text = Loc.Get(s.Victory ? "ui.summary.victory" : "ui.summary.defeat", s.Victory ? "ESCAPED" : "DEFEAT");
            if (runName != null) runName.text = Loc.Get($"floor.{s.Floor}.name", string.Format(Loc.Get("ui.slots.floor", "Floor {0}"), s.Floor));

            // Nemesis
            bool escape = s.Cause == "escape";
            if (nemesisName != null) nemesisName.text = CauseText(s.Cause);
            if (nemesisPortrait != null)
            {
                Sprite p = escape ? escapePortrait : FindPortrait(s.Cause);
                nemesisPortrait.sprite = p;
                nemesisPortrait.enabled = p != null;
                nemesisPortrait.preserveAspect = true;
            }
            if (nemesisDamage != null)
                nemesisDamage.text = escape ? "" : $"{Loc.Get("ui.summary.nemesis.damage", "Damage dealt")}  <color=#FF5A4A>{Mathf.RoundToInt(s.NemesisDamage)}</color>";

            // Run rows (records are per save slot)
            float progress = s.RoomsTotal > 0 ? Mathf.Clamp01((float)s.RoomsCleared / s.RoomsTotal) : 0f;
            bool recProgress = RunRecords.Submit($"progress.f{s.Floor}", progress);
            bool recScrap = RunRecords.Submit("scrap", s.ScrapCollected);
            bool recKills = RunRecords.Submit("kills", s.Kills);

            Sequence seq = DOTween.Sequence().SetUpdate(true).SetLink(gameObject).SetDelay(showDelay);
            seq.Append(DOTween.To(() => _group.alpha, a => _group.alpha = a, 1f, 0.5f));
            if (headerOrnament != null)
            {
                headerOrnament.localScale = new Vector3(0.6f, 1f, 1f);
                seq.Join(headerOrnament.DOScaleX(1f, 0.6f).SetEase(Ease.OutCubic));
            }
            if (title != null)
            {
                title.transform.localScale = Vector3.one * 1.6f;
                seq.Join(title.transform.DOScale(1f, 0.35f).SetEase(Ease.OutBack));
                seq.InsertCallback(0.3f, stampSound.Play);
            }
            Slide(seq, nemesisCard, new Vector2(-80f, 0f), 0.25f);
            Slide(seq, centerCard, new Vector2(0f, -60f), 0.35f);
            Slide(seq, detailCard, new Vector2(80f, 0f), 0.45f);

            float t = 0.9f;
            Fill(seq, progressRow, "ui.summary.progress", "Progress", progress * 100f, v => $"{Mathf.RoundToInt(v)}%", recProgress, ref t, progress);
            Fill(seq, timeRow, "ui.summary.time", "Play time", s.Seconds, v => $"{Mathf.FloorToInt(v / 60f):00}:{Mathf.FloorToInt(v % 60f):00}", false, ref t);
            Fill(seq, scrapRow, "ui.summary.scrap", "Scrap collected", s.ScrapCollected, v => Mathf.RoundToInt(v).ToString(), recScrap, ref t);
            Fill(seq, killsRow, "ui.summary.kills", "Kills", s.Kills, v => Mathf.RoundToInt(v).ToString(), recKills, ref t);

            // Fine print
            var labels = new System.Text.StringBuilder();
            var values = new System.Text.StringBuilder();
            void Line(string key, string fallback, string value)
            {
                labels.AppendLine(Loc.Get(key, fallback));
                values.AppendLine(value);
            }
            Line("ui.summary.taken", "Damage taken", Mathf.RoundToInt(s.DamageTaken).ToString());
            Line("ui.summary.healed", "Health restored", Mathf.RoundToInt(s.Healed).ToString());
            Line("ui.summary.highest", "Highest hit", Mathf.RoundToInt(s.HighestHit).ToString());
            Line("ui.summary.rooms", "Rooms cleared", $"{s.RoomsCleared}/{Mathf.Max(s.RoomsTotal, s.RoomsCleared)}");
            Line("ui.summary.items_count", "Items found", s.ItemIds.Count.ToString());
            if (!string.IsNullOrEmpty(s.WeaponId)) Line("ui.summary.weapon", "Weapon", Loc.Get($"weapon.{s.WeaponId}.name", s.WeaponId));
            Line("ui.summary.deaths", "Total deaths", RunHistory.Deaths.ToString());
            if (detailLabels != null) detailLabels.text = labels.ToString();
            if (detailValues != null) detailValues.text = values.ToString();

            BuildItems(s.ItemIds);
            seq.InsertCallback(t, () => _group.interactable = _group.blocksRaycasts = true);
        }

        private static void Slide(Sequence seq, RectTransform rt, Vector2 from, float at)
        {
            if (rt == null) return;
            Vector2 home = rt.anchoredPosition;
            rt.anchoredPosition = home + from;
            seq.Insert(at, DOTween.To(() => rt.anchoredPosition, v => rt.anchoredPosition = v, home, 0.45f).SetEase(Ease.OutCubic));
        }

        private void Fill(Sequence seq, StatRow row, string key, string fallback, float value, Func<float, string> format,
                          bool record, ref float at, float bar = -1f)
        {
            if (row == null) return;
            if (row.Label != null) row.Label.text = Loc.Get(key, fallback);
            if (row.Value != null) row.Value.text = format(0f);
            if (row.RecordTag != null) row.RecordTag.SetActive(false);
            if (row.Bar != null)
            {
                row.Bar.transform.parent.gameObject.SetActive(bar >= 0f);
                row.Bar.fillAmount = 0f;
            }
            float start = at;
            float v = 0f;
            seq.Insert(start, DOTween.To(() => v, x =>
            {
                v = x;
                if (row.Value != null) row.Value.text = format(x);
                if (row.Bar != null && bar >= 0f) row.Bar.fillAmount = value > 0f ? bar * (x / value) : 0f;
            }, value, 0.6f).SetEase(Ease.OutCubic));
            seq.InsertCallback(start, tickSound.Play);
            if (record && row.RecordTag != null)
            {
                GameObject tag = row.RecordTag;
                seq.InsertCallback(start + 0.6f, () =>
                {
                    tag.SetActive(true);
                    tag.transform.localScale = Vector3.one * 1.8f;
                    tag.transform.DOScale(1f, 0.25f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
                    stampSound.Play();
                });
            }
            at += 0.35f;
        }

        private Sprite FindPortrait(string id)
        {
            foreach (Portrait p in portraits) if (p != null && p.Id == id) return p.Sprite;
            return null;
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
            if (!_group.interactable) return;
            _group.interactable = false;
            if (continueButton != null) continueButton.interactable = false;
            if (continueChannel != null && continueChannel.HasListeners) continueChannel.Raise();
            else SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
}
