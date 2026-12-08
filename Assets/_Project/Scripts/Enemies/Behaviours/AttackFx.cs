using DG.Tweening;
using Elevator.Core.Feel;
using UnityEngine;

namespace Elevator.Enemies
{
    /// <summary>
    /// Shared attack juice for every enemy, so their hits read the same way:
    /// a glint before an attack, a danger line for straight rushes, afterimages and a dust kick while
    /// dashing, and a dust burst where something slams. Sprites are made at runtime (no assets).
    /// </summary>
    public static class AttackFx
    {
        /// <summary>Plain white square, pivot in the middle, 1 unit across.</summary>
        public static Sprite Square => FxKit.Square;

        /// <summary>Soft white disc (bright centre fading out), 1 unit across.</summary>
        public static Sprite Disc => FxKit.Disc;

        private static int Layer(EnemyBase owner) => owner != null && owner.Body != null ? owner.Body.sortingLayerID : 0;

        private static int Order(EnemyBase owner, int offset) => (owner != null && owner.Body != null ? owner.Body.sortingOrder : 10) + offset;

        private static SpriteRenderer Make(string name, Sprite sprite, Vector2 at, Color color, int order, EnemyBase owner)
        {
            var go = new GameObject(name);
            go.transform.position = at;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            if (owner != null && owner.Body != null) sr.sortingLayerID = owner.Body.sortingLayerID;
            return sr;
        }

        private static float HeadHeight(EnemyBase owner)
        {
            if (owner == null || owner.Body == null || owner.Body.sprite == null) return 1f;
            return Mathf.Max(0.6f, owner.Body.bounds.max.y - owner.transform.position.y + 0.25f);
        }

        // ------------------------------------------------------------------ telegraph

        /// <summary>
        /// "Something is coming": a four-point star pops over the head and a ring pulses out.
        /// Call when an attack's wind-up begins.
        /// </summary>
        public static void Glint(EnemyBase owner, Color color, float size = 1f)
        {
            if (owner == null) return;
            Vector2 at = (Vector2)owner.transform.position + Vector2.up * HeadHeight(owner);
            Color c = new Color(Mathf.Lerp(color.r, 1f, 0.5f), Mathf.Lerp(color.g, 1f, 0.5f), Mathf.Lerp(color.b, 1f, 0.5f), 1f);

            // World space, following the enemy: parented, it would inherit the spawn pop-in scale
            // (spawners grow enemies from zero) and blow up as the enemy grew.
            var root = new GameObject("Fx_Glint");
            root.transform.position = at;
            Follow.Attach(root, owner.transform, at - (Vector2)owner.transform.position);
            SpriteRenderer halo = Make("Halo", FxKit.Glow, at, FxKit.Alpha(color, 0.55f), Order(owner, 11), owner);
            halo.transform.SetParent(root.transform, true);
            halo.transform.localScale = Vector3.one * 1.6f * size;
            SpriteRenderer star = Make("Star", FxKit.Star, at, c, Order(owner, 12), owner);
            star.transform.SetParent(root.transform, true);
            star.transform.localScale = Vector3.one * 1.1f * size;
            SpriteRenderer core = Make("Core", Disc, at, FxKit.Cream, Order(owner, 13), owner);
            core.transform.SetParent(root.transform, true);
            core.transform.localScale = Vector3.one * 0.35f * size;

            Vector3 rootScale = Vector3.one;
            root.transform.localScale = Vector3.zero;
            DOTween.Sequence().SetLink(root)
                .Append(root.transform.DOScale(rootScale, 0.12f).SetEase(Ease.OutBack))
                .Join(root.transform.DORotate(new Vector3(0f, 0f, 90f), 0.35f, RotateMode.FastBeyond360))
                .AppendInterval(0.08f)
                .Append(root.transform.DOScale(Vector3.zero, 0.15f).SetEase(Ease.InBack))
                .OnComplete(() => Object.Destroy(root));

            Ring(owner, owner.transform.position, color, 1.6f * size, 0.3f);
        }

        /// <summary>A ring that grows and fades at a point (telegraph pulse, landing, slam).</summary>
        public static void Ring(EnemyBase owner, Vector2 at, Color color, float radius, float seconds)
        {
            FxKit.RingWave(at, FxKit.Alpha(FxKit.Lighten(color, 0.2f), 0.8f), radius * 0.4f, radius * 2f, seconds, Layer(owner), Order(owner, -6), 0.75f);
            SpriteRenderer sr = Make("Fx_RingFill", Disc, at, new Color(color.r, color.g, color.b, 0.22f), Order(owner, -7), owner);
            sr.transform.localScale = new Vector3(radius * 0.4f, radius * 0.3f, 1f);
            sr.transform.DOScale(new Vector3(radius * 1.8f, radius * 1.35f, 1f), seconds).SetEase(Ease.OutCubic).SetLink(sr.gameObject);
            DOTween.To(() => sr.color, x => sr.color = x, new Color(color.r, color.g, color.b, 0f), seconds)
                .SetEase(Ease.InQuad).SetLink(sr.gameObject).OnComplete(() => Object.Destroy(sr.gameObject));
        }

        /// <summary>
        /// A translucent strip on the ground showing where a rush will go. It grows out from the
        /// enemy, pulses, and is removed with <see cref="EndDangerLine"/> (or after <paramref name="seconds"/>).
        /// Rotate the returned transform to re-aim it.
        /// </summary>
        public static Transform DangerLine(EnemyBase owner, Vector2 direction, float length, float width, Color color, float seconds)
        {
            if (owner == null) return null;
            // World space, following the enemy (see Glint: a parented line grew with the spawn pop-in).
            var root = new GameObject("Fx_DangerLine");
            root.transform.position = owner.transform.position;
            Follow.Attach(root, owner.transform, Vector2.zero);
            var info = root.AddComponent<DangerLineInfo>();
            info.Owner = owner;
            info.MaxLength = length;
            info.Width = width;

            // Light on purpose, so a few overlapping lines still read: a faint lane, a thin bright
            // spine down the middle and an arrow head at the end.
            Color body = new Color(color.r, color.g, color.b, 0.07f);
            Color spine = new Color(Mathf.Lerp(color.r, 1f, 0.3f), Mathf.Lerp(color.g, 1f, 0.3f), Mathf.Lerp(color.b, 1f, 0.3f), 0.55f);
            info.Strip = Piece(root, "Strip", Square, body, Order(owner, -8), owner);
            info.Spine = Piece(root, "Spine", Square, spine, Order(owner, -7), owner);
            info.HeadL = Piece(root, "Head_L", Square, spine, Order(owner, -7), owner);
            info.HeadR = Piece(root, "Head_R", Square, spine, Order(owner, -7), owner);
            Aim(root.transform, direction);

            // Grows out from the enemy (Grow 0 -> 1), then the lane breathes.
            DOTween.To(() => info.Grow, v => { info.Grow = v; info.Layout(); }, 1f, seconds * 0.45f).SetEase(Ease.OutCubic).SetLink(root);
            SpriteRenderer strip = info.Strip.GetComponent<SpriteRenderer>();
            DOTween.To(() => strip.color, x => strip.color = x, new Color(color.r, color.g, color.b, 0.16f), 0.14f)
                .SetLoops(-1, LoopType.Yoyo).SetTarget(root).SetLink(root);
            Object.Destroy(root, seconds + 0.6f); // safety net
            return root.transform;
        }

        private static Transform Piece(GameObject root, string name, Sprite sprite, Color color, int order, EnemyBase owner)
        {
            SpriteRenderer sr = Make(name, sprite, root.transform.position, color, order, owner);
            sr.transform.SetParent(root.transform, false);
            sr.transform.localPosition = Vector3.zero;
            sr.transform.localScale = Vector3.zero;
            return sr.transform;
        }

        public static void Aim(Transform line, Vector2 direction)
        {
            if (line == null || direction.sqrMagnitude < 0.0001f) return;
            line.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            if (line.TryGetComponent(out DangerLineInfo info)) info.Clip(direction);
        }

        /// <summary>Keeps an effect on its enemy without inheriting the enemy's scale; gone with it.</summary>
        private sealed class Follow : MonoBehaviour
        {
            private Transform _target;
            private Vector3 _offset;

            public static void Attach(GameObject go, Transform target, Vector2 offset)
            {
                var f = go.AddComponent<Follow>();
                f._target = target;
                f._offset = offset;
            }

            private void LateUpdate()
            {
                if (_target == null || !_target.gameObject.activeInHierarchy) { Destroy(gameObject); return; }
                transform.position = _target.position + _offset;
            }
        }

        /// <summary>Keeps a danger line's pieces in shape: cut short at the first wall, grown in by <see cref="Grow"/>.</summary>
        private sealed class DangerLineInfo : MonoBehaviour
        {
            public EnemyBase Owner;
            public Transform Strip, Spine, HeadL, HeadR;
            public float MaxLength, Width, Grow, Length;

            public void Clip(Vector2 direction)
            {
                Length = MaxLength;
                if (Owner != null && Owner.Motor != null)
                {
                    RaycastHit2D hit = Physics2D.Raycast(Owner.transform.position, direction.normalized, MaxLength, Owner.Motor.ObstacleMask);
                    if (hit.collider != null) Length = Mathf.Max(0.5f, hit.distance);
                }
                Layout();
            }

            public void Layout()
            {
                if (Strip == null || Spine == null) return;
                float l = Length * Grow;
                Strip.localPosition = new Vector3(l * 0.5f, 0f, 0f);
                Strip.localScale = new Vector3(Mathf.Max(0.01f, l), Width, 1f);
                Spine.localPosition = new Vector3(l * 0.5f, 0f, 0f);
                Spine.localScale = new Vector3(Mathf.Max(0.01f, l), 0.06f, 1f);
                // Arrow head: two short strokes meeting at the far end.
                float head = Mathf.Min(0.55f, Width * 0.6f) * Grow;
                Vector3 tip = new Vector3(l, 0f, 0f);
                HeadL.localRotation = Quaternion.Euler(0f, 0f, 145f);
                HeadR.localRotation = Quaternion.Euler(0f, 0f, -145f);
                HeadL.localPosition = tip + HeadL.localRotation * new Vector3(head * 0.5f, 0f, 0f);
                HeadR.localPosition = tip + HeadR.localRotation * new Vector3(head * 0.5f, 0f, 0f);
                HeadL.localScale = new Vector3(head, 0.07f, 1f);
                HeadR.localScale = new Vector3(head, 0.07f, 1f);
            }
        }

        public static void EndDangerLine(Transform line)
        {
            if (line == null) return;
            GameObject go = line.gameObject;
            if (go.TryGetComponent(out Follow follow)) Object.Destroy(follow); // stays put while the enemy rushes off
            DOTween.Kill(go); // the breathing loop would fight the fade
            foreach (SpriteRenderer sr in go.GetComponentsInChildren<SpriteRenderer>())
            {
                SpriteRenderer r = sr;
                DOTween.Kill(r);
                DOTween.To(() => r.color, x => r.color = x, new Color(r.color.r, r.color.g, r.color.b, 0f), 0.18f).SetLink(go);
            }
            Object.Destroy(go, 0.25f);
        }

        /// <summary>
        /// "Something arrives here": the shared ground marker in violet (enemy magic), closing in
        /// over the telegraph, with a puff of sparkles when it lands. Destroy the returned object
        /// when the enemy appears (it also removes itself).
        /// </summary>
        public static GameObject SpawnMarker(Vector2 at, float seconds, Transform parent)
        {
            Transform m = FxKit.Marker(at, 0.7f, seconds, FxKit.Violet, 0, 1, 0.6f);
            if (parent != null) m.SetParent(parent, true);
            m.name = "SpawnMarker";
            DOVirtual.DelayedCall(Mathf.Max(0f, seconds - 0.05f), () => FxKit.Sparkles(at, FxKit.Violet, 5, 0.9f, 0, 3, 0.3f))
                .SetLink(m.gameObject);
            return m.gameObject;
        }

        // ------------------------------------------------------------------ dashing

        /// <summary>The moment a rush starts: stretch along the way it goes and kick up dust behind.</summary>
        public static void Launch(EnemyBase owner, Vector2 direction)
        {
            if (owner == null || owner.Body == null) return;
            Transform body = owner.Body.transform;
            body.DOComplete();
            Vector3 baseScale = body.localScale;
            bool sideways = Mathf.Abs(direction.x) >= Mathf.Abs(direction.y);
            Vector3 stretch = sideways
                ? new Vector3(baseScale.x * 1.25f, baseScale.y * 0.8f, 1f)
                : new Vector3(baseScale.x * 0.8f, baseScale.y * 1.25f, 1f);
            DOTween.Sequence().SetLink(owner.gameObject)
                .Append(body.DOScale(stretch, 0.06f))
                .Append(body.DOScale(baseScale, 0.25f).SetEase(Ease.OutBack));
            Dust(owner, (Vector2)owner.transform.position - direction.normalized * 0.4f, -direction, 5, new Color(0.75f, 0.7f, 0.85f, 0.7f));
        }

        /// <summary>A fading copy of the body where it is now (call every few frames while dashing).</summary>
        public static void Afterimage(EnemyBase owner, Color tint)
        {
            SpriteRenderer body = owner != null ? owner.Body : null;
            if (body == null || body.sprite == null || !body.enabled) return;
            SpriteRenderer sr = Make("Fx_Afterimage", body.sprite, body.transform.position, tint, body.sortingOrder - 1, owner);
            sr.flipX = body.flipX;
            sr.flipY = body.flipY;
            sr.transform.rotation = body.transform.rotation;
            sr.transform.localScale = body.transform.lossyScale;
            DOTween.To(() => sr.color, x => sr.color = x, new Color(tint.r, tint.g, tint.b, 0f), 0.22f)
                .SetEase(Ease.OutQuad).SetLink(sr.gameObject).OnComplete(() => Object.Destroy(sr.gameObject));
        }

        // ------------------------------------------------------------------ impacts

        /// <summary>Puffs of dust thrown from a point, mostly along <paramref name="direction"/> (zero = all round).</summary>
        public static void Dust(EnemyBase owner, Vector2 at, Vector2 direction, int count, Color color)
        {
            Vector2 dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.zero;
            for (int i = 0; i < count; i++)
            {
                Vector2 spread = Random.insideUnitCircle;
                Vector2 fly = dir == Vector2.zero ? spread.normalized * Random.Range(0.6f, 1.4f)
                                                  : (dir + spread * 0.7f).normalized * Random.Range(0.5f, 1.3f);
                SpriteRenderer sr = Make("Fx_Dust", Disc, at + spread * 0.15f, color, Order(owner, -5), owner);
                float size = Random.Range(0.35f, 0.65f);
                sr.transform.localScale = Vector3.one * size * 0.5f;
                float life = Random.Range(0.3f, 0.5f);
                sr.transform.DOMove(at + fly, life).SetEase(Ease.OutCubic).SetLink(sr.gameObject);
                sr.transform.DOScale(size, life).SetEase(Ease.OutQuad).SetLink(sr.gameObject);
                DOTween.To(() => sr.color, x => sr.color = x, new Color(color.r, color.g, color.b, 0f), life)
                    .SetEase(Ease.InQuad).SetLink(sr.gameObject).OnComplete(() => Object.Destroy(sr.gameObject));
            }
        }

        /// <summary>A heavy landing or a slam into a wall: ring, dust all round and a white flash.</summary>
        public static void Slam(EnemyBase owner, Vector2 at, Color color, float size = 1f)
        {
            Ring(owner, at, color, 1.3f * size, 0.28f);
            Dust(owner, at, Vector2.zero, Mathf.RoundToInt(8 * size), new Color(0.78f, 0.74f, 0.86f, 0.75f));
            FxKit.Flash(at, FxKit.Alpha(FxKit.Cream, 0.9f), 1.8f * size, 0.14f, Layer(owner), Order(owner, 6));
            FxKit.Sparkles(at, color, Mathf.RoundToInt(5 * size) + 1, 1.2f * size, Layer(owner), Order(owner, 7), 0.3f + 0.1f * size);
        }
    }
}
