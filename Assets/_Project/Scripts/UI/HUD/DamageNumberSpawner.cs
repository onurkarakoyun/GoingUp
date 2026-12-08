using Elevator.Combat;
using Elevator.Core.Feel;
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
        [SerializeField] private float fontSize = 5.5f;
        [SerializeField] private string sortingLayer = "Default";
        [SerializeField] private int sortingOrder = 100;
        [SerializeField] private Color playerDamageColor = new Color(1f, 0.32f, 0.28f);
        [SerializeField] private Color enemyDamageColor = new Color(1f, 0.96f, 0.86f);
        [SerializeField] private Color healColor = new Color(0.5f, 1f, 0.62f);
        [Tooltip("Hits this much above the recent average count as crits (bigger, gold, '!').")]
        [SerializeField, Min(1f)] private float critRatio = 1.6f;
        [SerializeField, Min(0f)] private float critMinimum = 12f;
        [SerializeField] private Color critColor = new Color(1f, 0.82f, 0.42f);

        [Header("Motion")]
        [SerializeField] private float rise = 0.9f;
        [SerializeField] private float duration = 0.7f;
        [SerializeField] private float popScale = 1.6f;
        [SerializeField] private float horizontalJitter = 0.25f;

        private ObjectPool<DamageNumber> _pool;
        private Material _material;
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

            Vector3 position = e.WorldPosition + new Vector3(Random.Range(-horizontalJitter, horizontalJitter), 0.2f, 0f);
            // Bigger hits read bigger (within reason), on top of the crit bump.
            float weight = e.IsHeal ? 1f : Mathf.Clamp(0.85f + e.Amount / 60f, 0.85f, 1.35f);
            _pool.Get().Play(label, color, position, rise, duration, popScale * weight, n => _pool.Release(n), crit);

            // Shared FxKit accents: a star burst behind crits, a small mint ring on heals.
            int layer = SortingLayer.NameToID(sortingLayer);
            if (crit) FxKit.Sparkles(position, critColor, 6, 0.9f, layer, sortingOrder - 1, 0.35f);
            else if (e.IsHeal) FxKit.RingWave(position, FxKit.Alpha(healColor, 0.8f), 0.3f, 1.3f, 0.35f, layer, sortingOrder - 1);
        }

        private DamageNumber Create()
        {
            var go = new GameObject("DamageNumber");
            go.transform.SetParent(transform, false);

            var text = go.AddComponent<TextMeshPro>();
            if (font != null) text.font = font;
            text.fontSize = fontSize;
            text.fontStyle = FontStyles.Normal;
            text.alignment = TextAlignmentOptions.Center;
            text.characterSpacing = 4f;
            // One shared material: warm ink outline plus a soft drop shadow (FxKit look).
            if (_material == null && text.font != null)
            {
                _material = new Material(text.font.material) { name = "DamageNumber_Mat" };
                _material.EnableKeyword(ShaderUtilities.Keyword_Outline);
                _material.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.28f);
                _material.SetColor(ShaderUtilities.ID_OutlineColor, FxKit.Ink);
                _material.SetFloat(ShaderUtilities.ID_FaceDilate, 0.12f);
                _material.EnableKeyword(ShaderUtilities.Keyword_Underlay);
                _material.SetColor(ShaderUtilities.ID_UnderlayColor, FxKit.Alpha(FxKit.Ink, 0.75f));
                _material.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.6f);
                _material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.8f);
                _material.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.3f);
            }
            if (_material != null) text.fontSharedMaterial = _material;
            text.rectTransform.sizeDelta = new Vector2(3f, 1f);
            text.sortingLayerID = SortingLayer.NameToID(sortingLayer);
            text.sortingOrder = sortingOrder;

            var number = go.AddComponent<DamageNumber>();
            go.SetActive(false);
            return number;
        }
    }
}
