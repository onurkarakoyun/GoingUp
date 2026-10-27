using Elevator.Combat;
using TMPro;
using UnityEngine;
using UnityEngine.Pool;

namespace Elevator.UI
{
    /// <summary>
    /// Spawns world-space damage/heal numbers from a channel. Builds its own pooled
    /// TextMeshPro objects, so no prefab is required.
    /// </summary>
    public sealed class DamageNumberSpawner : MonoBehaviour
    {
        [SerializeField] private DamageNumberChannelSO channel;

        [Header("Look")]
        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private float fontSize = 5f;
        [SerializeField] private string sortingLayer = "Default";
        [SerializeField] private int sortingOrder = 100;
        [SerializeField] private Color playerDamageColor = new Color(1f, 0.25f, 0.25f);
        [SerializeField] private Color enemyDamageColor = Color.white;
        [SerializeField] private Color healColor = new Color(0.35f, 1f, 0.45f);
        [Tooltip("Hits this much above the recent average count as crits (bigger, gold, '!').")]
        [SerializeField, Min(1f)] private float critRatio = 1.6f;
        [SerializeField, Min(0f)] private float critMinimum = 12f;
        [SerializeField] private Color critColor = new Color(1f, 0.78f, 0.2f);

        [Header("Motion")]
        [SerializeField] private float rise = 0.9f;
        [SerializeField] private float duration = 0.7f;
        [SerializeField] private float popScale = 1.6f;
        [SerializeField] private float horizontalJitter = 0.25f;

        private ObjectPool<DamageNumber> _pool;
        private float _average = -1f;

        private void Awake()
        {
            _pool = new ObjectPool<DamageNumber>(Create, n => n.gameObject.SetActive(true),
                                                 n => n.gameObject.SetActive(false),
                                                 n => { if (n != null) Destroy(n.gameObject); },
                                                 false, 16, 64);
        }

        private void OnEnable()
        {
            if (channel != null) channel.Raised += Spawn;
        }

        private void OnDisable()
        {
            if (channel != null) channel.Raised -= Spawn;
        }

        private void Spawn(DamageNumberEvent e)
        {
            int rounded = Mathf.Max(1, Mathf.RoundToInt(e.Amount));
            string label = e.IsHeal ? $"+{rounded}" : $"-{rounded}";
            Color color = e.IsHeal ? healColor : e.TargetFaction == Faction.Player ? playerDamageColor : enemyDamageColor;

            bool crit = false;
            if (!e.IsHeal && e.TargetFaction != Faction.Player)
            {
                crit = _average > 0f && e.Amount >= critMinimum && e.Amount >= _average * critRatio;
                _average = _average < 0f ? e.Amount : Mathf.Lerp(_average, e.Amount, 0.15f);
                if (crit) { color = critColor; label += "!"; }
            }

            Vector3 position = e.WorldPosition + new Vector3(Random.Range(-horizontalJitter, horizontalJitter), 0f, 0f);
            _pool.Get().Play(label, color, position, rise, duration, popScale, n => _pool.Release(n), crit);
        }

        private DamageNumber Create()
        {
            var go = new GameObject("DamageNumber");
            go.transform.SetParent(transform, false);

            var text = go.AddComponent<TextMeshPro>();
            if (font != null) text.font = font;
            text.fontSize = fontSize;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.outlineWidth = 0.2f;
            text.outlineColor = Color.black;
            text.rectTransform.sizeDelta = new Vector2(3f, 1f);
            text.sortingLayerID = SortingLayer.NameToID(sortingLayer);
            text.sortingOrder = sortingOrder;

            var number = go.AddComponent<DamageNumber>();
            go.SetActive(false);
            return number;
        }
    }
}
