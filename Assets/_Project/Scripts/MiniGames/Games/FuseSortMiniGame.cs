using DG.Tweening;
using UnityEngine;

namespace Elevator.MiniGames
{
    /// <summary>
    /// Fuse panel: every socket is labelled with the amperage it needs; the tray holds the
    /// matching fuses in a shuffled order. Click a fuse to lift it, then click a socket.
    /// A wrong socket sparks and drops the fuse back. Parts 0..n-1 = sockets, n..2n-1 = fuses
    /// (fuse i fits socket i). Socket and tray positions are shuffled on activation.
    /// </summary>
    public sealed class FuseSortMiniGame : WorldMiniGameBase
    {
        [SerializeField, Min(2)] private int fuseCount = 5;
        [SerializeField] private Color liftedTint = new Color(1f, 1f, 0.6f);
        [SerializeField] private float liftHeight = 0.18f;

        private Vector3[] _fuseHome;
        private bool[] _placed;
        private int _held = -1;
        private int _placedCount;

        protected override void Awake()
        {
            base.Awake();
            _fuseHome = new Vector3[fuseCount];
            _placed = new bool[fuseCount];
        }

        protected override void OnActivated()
        {
            ShufflePositions(0);
            ShufflePositions(fuseCount);
            for (int i = 0; i < fuseCount; i++) _fuseHome[i] = parts[fuseCount + i].transform.localPosition;
            _held = -1;
            _placedCount = 0;
        }

        private void ShufflePositions(int offset)
        {
            for (int i = fuseCount - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                Transform a = parts[offset + i].transform, b = parts[offset + j].transform;
                Vector3 pa = a.localPosition;
                a.localPosition = b.localPosition;
                b.localPosition = pa;
            }
        }

        protected override void OnPartClicked(MiniGamePart part)
        {
            int index = part.Index;
            if (index >= fuseCount)
            {
                int fuse = index - fuseCount;
                if (_placed[fuse]) return;
                if (_held == fuse) { Drop(); return; }
                if (_held >= 0) Drop();
                Lift(fuse);
                return;
            }

            if (_held < 0) return;
            int socket = index;
            if (socket == _held && !_placed[socket])
            {
                Place(_held, part.transform.localPosition);
                return;
            }
            Drop();
            Mistake();
        }

        private void Lift(int fuse)
        {
            _held = fuse;
            Transform t = parts[fuseCount + fuse].transform;
            t.DOKill();
            t.DOLocalMove(_fuseHome[fuse] + Vector3.up * liftHeight, 0.1f).SetLink(t.gameObject);
            Tint(parts[fuseCount + fuse].Visual, liftedTint);
        }

        private void Drop()
        {
            if (_held < 0) return;
            MiniGamePart p = parts[fuseCount + _held];
            p.transform.DOKill();
            p.transform.DOLocalMove(_fuseHome[_held], 0.12f).SetLink(p.gameObject);
            Tint(p.Visual, Color.white);
            _held = -1;
        }

        private void Place(int fuse, Vector3 socketPosition)
        {
            _placed[fuse] = true;
            _held = -1;
            MiniGamePart p = parts[fuseCount + fuse];
            p.transform.DOKill();
            p.transform.DOLocalMove(socketPosition, 0.12f).SetEase(Ease.OutBack).SetLink(p.gameObject);
            Tint(p.Visual, Color.white);
            if (parts[fuse].Visual != null) Tint(parts[fuse].Visual, new Color(0.12f, 0.42f, 0.2f));
            _placedCount++;
            if (_placedCount >= fuseCount) Complete();
        }
    }
}
