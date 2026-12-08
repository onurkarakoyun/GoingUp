using DG.Tweening;
using Elevator.Core.Feel;
using UnityEngine;
using UnityEngine.UI;

namespace Elevator.UI
{
    /// <summary>
    /// The FxKit language on canvases: star sparkles and crisp rings as UI images, on unscaled
    /// time (menus and pauses run at time scale 0).
    /// </summary>
    public static class UiFx
    {
        private static Image Make(RectTransform parent, string name, Sprite sprite, Vector2 at, Color color, float size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = Vector2.one * size;
            rt.anchoredPosition = at;
            return img;
        }

        /// <summary>Stars thrown out from a point (canvas units, relative to the parent's centre).</summary>
        public static void Sparkles(RectTransform parent, Vector2 at, Color color, int count, float radius, float size = 34f)
        {
            if (parent == null) return;
            for (int i = 0; i < count; i++)
            {
                float a = (i + Random.Range(-0.3f, 0.3f)) / Mathf.Max(1, count) * Mathf.PI * 2f;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Image img = Make(parent, "UiFx_Star", FxKit.Star, at, FxKit.Lighten(color, 0.35f), size * Random.Range(0.6f, 1.2f));
                RectTransform rt = img.rectTransform;
                rt.localScale = Vector3.zero;
                float life = Random.Range(0.35f, 0.55f);
                DOTween.Sequence().SetUpdate(true).SetLink(img.gameObject)
                    .Append(rt.DOScale(1f, life * 0.3f).SetEase(Ease.OutBack))
                    .Append(rt.DOScale(0f, life * 0.7f).SetEase(Ease.InQuad))
                    .Insert(0f, DOTween.To(() => rt.anchoredPosition, p => rt.anchoredPosition = p, at + dir * radius * Random.Range(0.8f, 1.2f), life).SetEase(Ease.OutCubic))
                    .Insert(0f, rt.DOLocalRotate(new Vector3(0f, 0f, Random.Range(-90f, 90f)), life))
                    .OnComplete(() => Object.Destroy(img.gameObject));
            }
        }

        /// <summary>A crisp ring easing out and fading.</summary>
        public static void Ring(RectTransform parent, Vector2 at, Color color, float from, float to, float seconds)
        {
            if (parent == null) return;
            Image img = Make(parent, "UiFx_Ring", FxKit.Ring, at, color, 1f);
            RectTransform rt = img.rectTransform;
            rt.sizeDelta = Vector2.one * from;
            DOTween.Sequence().SetUpdate(true).SetLink(img.gameObject)
                .Append(DOTween.To(() => rt.sizeDelta, s => rt.sizeDelta = s, Vector2.one * to, seconds).SetEase(Ease.OutCubic))
                .Join(DOTween.To(() => img.color, c => img.color = c, FxKit.Alpha(color, 0f), seconds).SetEase(Ease.InQuad))
                .OnComplete(() => Object.Destroy(img.gameObject));
        }

        /// <summary>Flash, ring and sparkles in one colour (the FxKit burst, on a canvas).</summary>
        public static void Burst(RectTransform parent, Vector2 at, Color color, float size, int sparkles = 6)
        {
            Ring(parent, at, FxKit.Alpha(color, 0.9f), size * 0.4f, size * 2.2f, 0.32f);
            Image flash = Make(parent, "UiFx_Flash", FxKit.Disc, at, FxKit.Alpha(FxKit.Lighten(color, 0.55f), 0.85f), size * 1.2f);
            DOTween.Sequence().SetUpdate(true).SetLink(flash.gameObject)
                .Append(flash.rectTransform.DOScale(1.3f, 0.16f))
                .Join(DOTween.To(() => flash.color, c => flash.color = c, FxKit.Alpha(flash.color, 0f), 0.16f))
                .OnComplete(() => Object.Destroy(flash.gameObject));
            Sparkles(parent, at, color, sparkles, size * 1.3f, 20f + size * 0.25f);
        }
    }
}
