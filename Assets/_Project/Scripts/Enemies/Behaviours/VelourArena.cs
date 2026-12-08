using DG.Tweening;
using UnityEngine;

namespace Elevator.Enemies
{
    /// <summary>
    /// Madam Velour's room, on the room object (her enemy is a child of it). Her head sits in the
    /// fur gap the whole time: a still copy of her shows before the fight, the real enemy takes over
    /// when it starts. Once she falls her hooded head slides up a little and light seeps out from
    /// under it: the way into the secret room (the doorway under her opens with the room's doors).
    /// The behaviour reads the floor rectangle to throw her hand to the far end of the room.
    /// </summary>
    public sealed class VelourArena : MonoBehaviour
    {
        [Tooltip("The walkable floor of the room, in world space.")]
        [SerializeField] private Rect floor;
        [Tooltip("Her still head before the fight (body and eye layers).")]
        [SerializeField] private GameObject idle;
        [Tooltip("The hooded, defeated head that stays behind.")]
        [SerializeField] private SpriteRenderer defeated;
        [Tooltip("Light under her head, behind it: shows once she slides up.")]
        [SerializeField] private SpriteRenderer leakBehind;
        [Tooltip("Soft light spilling over the lower edge of her fur, in front of her.")]
        [SerializeField] private SpriteRenderer leakFront;
        [SerializeField, Min(0f)] private float slideUp = 1.1f;
        [SerializeField, Min(0.05f)] private float slideSeconds = 1.6f;
        [SerializeField, Min(0f)] private float defeatDelay = 0.7f;
        [SerializeField, Range(0f, 1f)] private float leakBehindAlpha = 1f;
        [SerializeField, Range(0f, 1f)] private float leakFrontAlpha = 0.4f;

        private bool _fought, _fallen;

        public Rect Floor => floor;

        private void Awake()
        {
            if (idle != null) idle.SetActive(true);
            if (defeated != null) defeated.gameObject.SetActive(false);
            Hide(leakBehind);
            Hide(leakFront);
        }

        private static void Hide(SpriteRenderer sr)
        {
            if (sr == null) return;
            sr.color = new Color(sr.color.r, sr.color.g, sr.color.b, 0f);
            sr.gameObject.SetActive(false);
        }

        /// <summary>The real enemy has appeared: the still copy steps aside.</summary>
        public void BeginFight()
        {
            if (_fought) return;
            _fought = true;
            if (idle != null) idle.SetActive(false);
        }

        /// <summary>She fell: the hooded head settles in, then slides up over a seam of light.</summary>
        public void Defeated()
        {
            if (_fallen) return;
            _fallen = true;
            if (idle != null) idle.SetActive(false);
            if (defeated == null) return;

            Transform head = defeated.transform;
            Vector3 rest = head.position;
            defeated.gameObject.SetActive(true);
            defeated.color = new Color(1f, 1f, 1f, 0f);

            DOTween.Sequence().SetLink(defeated.gameObject)
                .AppendInterval(defeatDelay) // the death pop plays first
                .Append(DOTween.To(() => defeated.color, c => defeated.color = c, Color.white, 0.45f))
                .AppendInterval(0.35f)
                // A shiver, as if something behind her is pushing.
                .Append(head.DOShakePosition(0.4f, new Vector3(0.12f, 0.05f, 0f), 18, 90f, false, true))
                .AppendCallback(() =>
                {
                    Show(leakBehind, leakBehindAlpha, slideSeconds * 0.6f);
                    Show(leakFront, leakFrontAlpha, slideSeconds);
                })
                .Append(head.DOMove(rest + Vector3.up * slideUp, slideSeconds).SetEase(Ease.OutCubic))
                .OnComplete(() =>
                {
                    Pulse(leakBehind, leakBehindAlpha);
                    Pulse(leakFront, leakFrontAlpha);
                });
        }

        private static void Show(SpriteRenderer sr, float alpha, float seconds)
        {
            if (sr == null) return;
            sr.gameObject.SetActive(true);
            Vector3 scale = sr.transform.localScale;
            sr.transform.localScale = new Vector3(scale.x * 0.4f, scale.y, 1f);
            sr.transform.DOScale(scale, seconds).SetEase(Ease.OutCubic).SetLink(sr.gameObject);
            DOTween.To(() => sr.color, c => sr.color = c, new Color(sr.color.r, sr.color.g, sr.color.b, alpha), seconds)
                .SetLink(sr.gameObject);
        }

        // The light keeps breathing, so the gap reads as a way through.
        private static void Pulse(SpriteRenderer sr, float alpha)
        {
            if (sr == null) return;
            DOTween.To(() => sr.color, c => sr.color = c, new Color(sr.color.r, sr.color.g, sr.color.b, alpha * 0.6f), 1.1f)
                .SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetLink(sr.gameObject);
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.5f, 0.8f, 0.8f);
            Gizmos.DrawWireCube(floor.center, floor.size);
        }
#endif
    }
}
