using System;
using DG.Tweening;
using UnityEngine;

namespace Elevator.Rooms
{
    /// <summary>
    /// Quick cut between rooms that don't touch: the world dips to black, the player is moved,
    /// the camera cuts to the new room behind the black, then it fades back. The HUD stays up
    /// (the black sits on the camera, under the screen-space UI). Unscaled time, one at a time.
    /// </summary>
    public static class RoomTransition
    {
        public const float FadeOut = 0.12f;
        public const float Hold = 0.05f;
        public const float FadeIn = 0.18f;

        private static SpriteRenderer _cover;
        private static Sequence _running;

        public static bool IsRunning => _running != null && _running.IsActive();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _cover = null;
            _running = null;
        }

        /// <summary>Fade out, run <paramref name="atBlack"/>, fade in. Ignored while one is running.</summary>
        public static bool Play(Action atBlack)
        {
            if (IsRunning) return false;
            SpriteRenderer cover = Cover();
            if (cover == null)
            {
                atBlack?.Invoke();
                return true;
            }

            cover.enabled = true;
            _running = DOTween.Sequence().SetUpdate(true).SetTarget(cover)
                .Append(Fade(cover, 1f, FadeOut, Ease.InQuad))
                .AppendCallback(() => atBlack?.Invoke())
                .AppendInterval(Hold)
                .Append(Fade(cover, 0f, FadeIn, Ease.OutQuad))
                .OnComplete(() => cover.enabled = false);
            return true;
        }

        private static Tween Fade(SpriteRenderer sr, float alpha, float duration, Ease ease) =>
            DOTween.To(() => sr.color.a, a => sr.color = new Color(0f, 0f, 0f, a), alpha, duration).SetEase(ease);

        // A black quad parented to the main camera, big enough for any zoom.
        private static SpriteRenderer Cover()
        {
            Camera cam = Camera.main;
            if (cam == null) return null;
            if (_cover != null && _cover.transform.parent == cam.transform) return _cover;

            var go = new GameObject("[RoomTransitionCover]");
            go.transform.SetParent(cam.transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, 1f);
            go.transform.localScale = new Vector3(400f, 400f, 1f);
            _cover = go.AddComponent<SpriteRenderer>();
            var tex = Texture2D.whiteTexture;
            _cover.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width);
            _cover.color = new Color(0f, 0f, 0f, 0f);
            _cover.sortingOrder = short.MaxValue;
            _cover.enabled = false;
            return _cover;
        }
    }
}
