using DG.Tweening;
using Elevator.Core.Save;
using UnityEngine;

namespace Elevator.Items
{
    /// <summary>
    /// A bit of scrap. Pops out, then flies to the player once they come close and is banked
    /// on touch (MetaProgress keeps it even if the run ends in death).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class ScrapPickup2D : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer visual;
        [SerializeField, Min(0f)] private float magnetRadius = 2.6f;
        [SerializeField, Min(0f)] private float magnetSpeed = 11f;
        [SerializeField, Min(0f)] private float armDelay = 0.45f;
        [SerializeField, Min(1f)] private float lifetime = 25f;

        private static Transform _player;
        private int _amount = 1;
        private float _armedAt;
        private float _dieAt;
        private bool _collected;
        private float _speed;

        public void Launch(int amount, Vector2 impulse)
        {
            _amount = Mathf.Max(1, amount);
            _armedAt = Time.time + armDelay;
            _dieAt = Time.time + lifetime;
            Vector3 to = transform.position + (Vector3)impulse;
            transform.DOJump(to, 0.5f, 1, armDelay).SetEase(Ease.OutQuad).SetLink(gameObject);
            if (visual != null)
                visual.transform.DORotate(new Vector3(0f, 0f, Random.Range(-360f, 360f)), armDelay, RotateMode.FastBeyond360).SetLink(gameObject);
        }

        private void Update()
        {
            if (_collected) return;
            if (Time.time > _dieAt)
            {
                Destroy(gameObject);
                return;
            }
            if (Time.time < _armedAt) return;
            if (_player == null)
            {
                GameObject p = GameObject.FindGameObjectWithTag("Player");
                if (p == null) return;
                _player = p.transform;
            }
            Vector2 to = _player.position - transform.position;
            if (to.magnitude > magnetRadius && _speed <= 0f) return;
            _speed = Mathf.MoveTowards(_speed, magnetSpeed, magnetSpeed * 3f * Time.deltaTime);
            transform.position += (Vector3)(to.normalized * Mathf.Min(to.magnitude, _speed * Time.deltaTime));
            if (to.magnitude < 0.35f) Collect();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_collected || Time.time < _armedAt) return;
            IItemCollector collector = null;
            if (other.attachedRigidbody != null) other.attachedRigidbody.TryGetComponent(out collector);
            if (collector == null) other.TryGetComponent(out collector);
            if (collector != null) Collect();
        }

        private void Collect()
        {
            if (_collected) return;
            _collected = true;
            Elevator.Core.Events.FeelEvents.RaiseScrapCollected(transform.position, _amount);
            MetaProgress.AddScrap(_amount);
            GetComponent<Collider2D>().enabled = false;
            transform.DOKill();
            transform.DOScale(Vector3.zero, 0.15f).SetEase(Ease.InBack).SetLink(gameObject).OnComplete(() => Destroy(gameObject));
        }
    }
}
