using DG.Tweening;
using Elevator.Core.Feel;
using UnityEngine;

namespace Elevator.Combat
{
    /// <summary>
    /// Look of Guardian's Blade's flying flame: the painted fire crescent swells in, flickers,
    /// sheds embers and leaves fading afterimages, then burns out over the shot's life.
    /// Works with pooled projectiles (resets on enable).
    /// </summary>
    public sealed class FlameSlashFx : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer flame;
        [SerializeField] private float lifetime = 0.6f;
        [SerializeField] private Color emberColor = new Color(1f, 0.6f, 0.15f, 1f);
        [SerializeField] private float emberRate = 80f;
        [SerializeField] private float ghostEvery = 0.02f;

        private Vector3 _baseScale;
        private float _born, _nextGhost, _emberDebt, _seed;
        private SpriteRenderer _halo;

        private void Awake()
        {
            if (flame != null) _baseScale = flame.transform.localScale;
            if (flame != null)
                _halo = FxKit.Halo(transform, FxKit.Alpha(new Color(1f, 0.55f, 0.15f), 0.6f), 2.4f,
                    flame.sortingLayerID, flame.sortingOrder - 1, 0f);
        }

        private void OnEnable()
        {
            _born = Time.time;
            _nextGhost = Time.time;
            _emberDebt = 0f;
            _seed = Random.value * 10f;
            if (flame != null) flame.transform.localScale = _baseScale * 0.55f;
        }

        private void Update()
        {
            if (flame == null) return;
            float age = Time.time - _born;
            float t = Mathf.Clamp01(age / Mathf.Max(0.05f, lifetime));

            // Swell in fast, then hold; flicker on top.
            float grow = Mathf.Lerp(0.7f, 1.1f, 1f - Mathf.Pow(1f - Mathf.Clamp01(age / 0.08f), 3f));
            float flick = 1f + (Mathf.PerlinNoise(_seed, Time.time * 18f) - 0.5f) * 0.18f;
            flame.transform.localScale = new Vector3(_baseScale.x * grow, _baseScale.y * grow * flick, 1f);

            // Burns out over the last third: hotter white early, deep orange late.
            float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 1f, t));
            flame.color = new Color(1f, Mathf.Lerp(1f, 0.8f, t), Mathf.Lerp(1f, 0.6f, t), fade);
            if (_halo != null) _halo.color = FxKit.Alpha(_halo.color, 0.6f * fade);

            if (Time.time >= _nextGhost && fade > 0.2f)
            {
                _nextGhost = Time.time + ghostEvery;
                Ghost(fade);
            }

            _emberDebt += emberRate * Time.deltaTime * fade;
            while (_emberDebt >= 1f)
            {
                _emberDebt -= 1f;
                Ember();
            }
        }

        private void Ghost(float fade)
        {
            SpriteRenderer g = FxKit.Spawn("Fx_FlameGhost", flame.sprite, flame.transform.position, new Color(1f, 0.5f, 0.15f, 0.22f * fade),
                flame.sortingLayerID, flame.sortingOrder - 1);
            g.transform.rotation = flame.transform.rotation;
            g.transform.localScale = flame.transform.lossyScale;
            g.transform.DOScale(flame.transform.lossyScale * 0.75f, 0.12f).SetLink(g.gameObject);
            FxKit.FadeTo(g, 0f, 0.12f).SetEase(Ease.InQuad).OnComplete(() => Destroy(g.gameObject));
        }

        private void Ember()
        {
            // From the burning edge, drifting backwards and up.
            Vector2 right = transform.right;
            Vector2 up = transform.up;
            Vector2 at = (Vector2)transform.position + right * Random.Range(0.1f, 0.5f) + up * Random.Range(-0.65f, 0.65f);
            float size = Random.Range(0.07f, 0.17f);
            SpriteRenderer e = FxKit.Spawn("Fx_FlameEmber", FxKit.Disc, at, emberColor, flame.sortingLayerID, flame.sortingOrder + 1, size);
            float life = Random.Range(0.25f, 0.5f);
            Vector2 to = at - right * Random.Range(0.3f, 0.8f) + Vector2.up * Random.Range(0.1f, 0.5f) + Random.insideUnitCircle * 0.2f;
            e.transform.DOMove(to, life).SetEase(Ease.OutQuad).SetLink(e.gameObject);
            e.transform.DOScale(size * 0.3f, life).SetLink(e.gameObject);
            DOTween.To(() => e.color, c => e.color = c, new Color(0.9f, 0.2f, 0.05f, 0f), life).SetTarget(e).SetLink(e.gameObject)
                .OnComplete(() => Destroy(e.gameObject));
        }
    }
}
