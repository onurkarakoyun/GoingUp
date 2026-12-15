using DG.Tweening;
using Elevator.Combat;
using Elevator.Core.Utils;
using UnityEngine;

namespace Elevator.Player
{
    /// <summary>
    /// Movement and recovery juice on the player (Game Feel library specs, tuned to world units):
    /// footstep dust while running, afterimages during a dash, rising pluses and a mint tint on heals.
    /// </summary>
    [RequireComponent(typeof(PlayerMotor2D))]
    public sealed class PlayerFeel : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer body;

        [Header("Footstep Dust")]
        [Tooltip("Distance walked between two foot contacts.")]
        [SerializeField, Min(0.1f)] private float stepDistance = 0.7f;
        [SerializeField, Min(0f)] private float minRunSpeed = 1.2f;
        [SerializeField] private Vector2Int puffsPerStep = new Vector2Int(2, 3);
        [Tooltip("Drift speed opposite to the run (world units/s).")]
        [SerializeField] private Vector2 puffSpeed = new Vector2(0.35f, 0.7f);
        [SerializeField, Min(0.05f)] private float puffLifetime = 0.32f;
        [SerializeField, Min(0.01f)] private float puffSize = 0.22f;
        [SerializeField] private Color dustColor = new Color(0.86f, 0.78f, 0.64f, 0.6f);

        [Header("Dash Afterimages")]
        [SerializeField, Min(0.01f)] private float ghostInterval = 0.03f;
        [SerializeField, Min(0.05f)] private float ghostFade = 0.2f;
        [SerializeField] private Color ghostColor = new Color(0.45f, 0.95f, 1f, 0.6f);

        [Header("Heal Rising Pluses")]
        [SerializeField, Min(1)] private int plusCount = 8;
        [SerializeField, Min(0.05f)] private float plusSpread = 0.4f;
        [SerializeField] private Vector2 plusRise = new Vector2(0.45f, 0.8f);
        [SerializeField, Min(0f)] private float plusSway = 0.05f;
        [SerializeField, Min(0.05f)] private float plusFade = 0.5f;
        [SerializeField, Min(0.01f)] private float plusSize = 0.2f;
        [SerializeField] private Color mint = new Color(0.45f, 1f, 0.72f, 1f);
        [SerializeField, Range(0f, 1f)] private float healTint = 0.3f;

        private PlayerMotor2D _motor;
        private Health _health;
        private float _walked;
        private float _nextGhost;
        private Vector2 _lastPos;

        private void Awake()
        {
            _motor = GetComponent<PlayerMotor2D>();
            _health = GetComponent<Health>();
            if (body == null) body = GetComponentInChildren<SpriteRenderer>();
            _lastPos = transform.position;
        }

        private void OnEnable()
        {
            if (_health != null) _health.Changed += OnHealthChanged;
        }

        private void OnDisable()
        {
            if (_health != null) _health.Changed -= OnHealthChanged;
        }

        private void Update()
        {
            Vector2 pos = transform.position;
            Vector2 step = pos - _lastPos;
            _lastPos = pos;
            if (Elevator.Core.Timing.GameTime.IsPaused) return;

            if (_motor.IsDashing)
            {
                if (Time.time >= _nextGhost) { _nextGhost = Time.time + ghostInterval; SpawnGhost(); }
                return;
            }

            Vector2 v = _motor.Velocity;
            if (v.magnitude < minRunSpeed) { _walked = stepDistance * 0.6f; return; } // first step comes quickly
            _walked += step.magnitude;
            if (_walked < stepDistance) return;
            _walked = 0f;
            int n = Random.Range(puffsPerStep.x, puffsPerStep.y + 1);
            for (int i = 0; i < n; i++) SpawnPuff(-v.normalized);
        }

        // ------------------------------------------------------------ dust

        private void SpawnPuff(Vector2 back)
        {
            var sr = NewSprite("Dust", FxSprites.Disc, -1);
            Vector2 feet = (Vector2)transform.position + new Vector2(Random.Range(-0.12f, 0.12f), Random.Range(-0.05f, 0.05f));
            sr.transform.position = feet;
            float size = puffSize * Random.Range(0.7f, 1.2f);
            sr.transform.localScale = Vector3.one * size;
            sr.color = dustColor;
            Vector2 drift = (back + Random.insideUnitCircle * 0.5f).normalized * Random.Range(puffSpeed.x, puffSpeed.y) * puffLifetime;
            sr.transform.DOMove(feet + drift + Vector2.up * 0.08f, puffLifetime).SetEase(Ease.OutQuad).SetLink(sr.gameObject);
            sr.transform.DOScale(size * 1.6f, puffLifetime).SetEase(Ease.OutQuad).SetLink(sr.gameObject);
            FadeAndDie(sr, puffLifetime);
        }

        // ------------------------------------------------------------ dash

        private void SpawnGhost()
        {
            if (body == null || body.sprite == null) return;
            var sr = NewSprite("Afterimage", body.sprite, -1);
            sr.transform.SetPositionAndRotation(body.transform.position, body.transform.rotation);
            sr.transform.localScale = body.transform.lossyScale;
            sr.flipX = body.flipX;
            sr.color = ghostColor;
            FadeAndDie(sr, ghostFade);
        }

        // ------------------------------------------------------------ heal

        private void OnHealthChanged(HealthChangedArgs args)
        {
            // Spawn and scene loads restore health too: only real heals sparkle.
            if (args.Delta <= 0f || !isActiveAndEnabled || Time.timeSinceLevelLoad < 1f) return;
            float h = body != null ? body.bounds.size.y : 1.5f;
            for (int i = 0; i < plusCount; i++)
            {
                float delay = i * 0.4f / plusCount;
                DOVirtual.DelayedCall(delay, () => SpawnPlus(h), false).SetLink(gameObject);
            }
            if (body != null && healTint > 0f)
            {
                // Tint the RGB only: the hurt blink and the vanish fade own the alpha, and a captured
                // mid-blink alpha used to stick (the player stayed see-through into the next room).
                Color tint = Color.Lerp(Color.white, mint, healTint);
                SetRgb(tint);
                DOVirtual.Float(0f, 1f, 0.2f, t => SetRgb(Color.Lerp(tint, Color.white, t))).SetLink(gameObject);
            }
        }

        private void SetRgb(Color rgb)
        {
            if (body != null) body.color = new Color(rgb.r, rgb.g, rgb.b, body.color.a);
        }

        private void SpawnPlus(float height)
        {
            if (this == null) return;
            var sr = NewSprite("HealPlus", FxSprites.Plus, 3);
            Vector2 start = (Vector2)transform.position + new Vector2(Random.Range(-plusSpread, plusSpread), Random.Range(0.1f, height * 0.8f));
            sr.transform.position = start;
            sr.transform.localScale = Vector3.one * plusSize * Random.Range(0.75f, 1.15f);
            sr.color = mint;
            float rise = Random.Range(plusRise.x, plusRise.y);
            float phase = Random.value * 6.28f;
            float t0 = Time.time;
            DOTween.To(() => 0f, k =>
            {
                if (sr == null) return;
                sr.transform.position = start + new Vector2(Mathf.Sin(phase + (Time.time - t0) * 12f) * plusSway, rise * k);
            }, 1f, plusFade).SetEase(Ease.OutQuad).SetLink(sr.gameObject);
            FadeAndDie(sr, plusFade);
        }

        // ------------------------------------------------------------ helpers

        private SpriteRenderer NewSprite(string name, Sprite sprite, int orderOffset)
        {
            var go = new GameObject(name);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            if (body != null)
            {
                sr.sortingLayerID = body.sortingLayerID;
                sr.sortingOrder = body.sortingOrder + orderOffset;
            }
            return sr;
        }

        private static void FadeAndDie(SpriteRenderer sr, float seconds)
        {
            Color c = sr.color;
            DOTween.To(() => sr.color, x => sr.color = x, new Color(c.r, c.g, c.b, 0f), seconds)
                .SetEase(Ease.InQuad).SetLink(sr.gameObject)
                .OnComplete(() => { if (sr != null) Object.Destroy(sr.gameObject); });
        }
    }
}
