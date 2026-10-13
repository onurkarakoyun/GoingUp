using DG.Tweening;
using Elevator.Core.Targeting;
using UnityEngine;

namespace Elevator.Skills
{
    /// <summary>Temporary aggro target left by Mirror Dash.</summary>
    public sealed class MirrorDecoy : MonoBehaviour
    {
        private TargetRegistrySO _registry;

        public static MirrorDecoy Spawn(Vector3 position, SpriteRenderer source, TargetRegistrySO registry,
                                        int priority, float lifetime, Color tint)
        {
            var go = new GameObject("MirrorDecoy");
            go.transform.position = position;

            var sr = go.AddComponent<SpriteRenderer>();
            if (source != null)
            {
                sr.sprite = source.sprite;
                sr.sortingLayerID = source.sortingLayerID;
                sr.sortingOrder = source.sortingOrder - 1;
                sr.flipX = source.flipX;
                go.transform.localScale = source.transform.lossyScale;
            }
            sr.color = tint;

            var decoy = go.AddComponent<MirrorDecoy>();
            decoy._registry = registry;
            if (registry != null) registry.Register(go.transform, priority);

            Vector3 baseScale = go.transform.localScale;
            DOTween.Sequence()
                .Append(go.transform.DOScale(baseScale * 1.15f, 0.1f))
                .Append(go.transform.DOScale(baseScale, 0.1f))
                .AppendInterval(Mathf.Max(0f, lifetime - 0.45f))
                .Append(DOTween.To(() => sr.color.a, a => { Color c = sr.color; c.a = a; sr.color = c; }, 0f, 0.25f))
                .SetLink(go)
                .OnComplete(() => Destroy(go));

            return decoy;
        }

        private void OnDestroy()
        {
            if (_registry != null) _registry.Unregister(transform);
        }
    }
}
