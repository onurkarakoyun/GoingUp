using System;
using System.Collections.Generic;
using UnityEngine;

namespace Elevator.Core.Animation
{
    /// <summary>
    /// Plays frame-by-frame clips (cut from sprite sheets) on a SpriteRenderer. Every clip of one
    /// animator starts on the same rest frame, so switching clips never pops. One-shot clips
    /// return to the default loop when they end.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class SpriteSheetAnimator : MonoBehaviour
    {
        [Serializable]
        public sealed class Clip
        {
            public string Name = "Idle";
            public Sprite[] Frames = new Sprite[0];
            [Min(0.5f)] public float Fps = 6f;
            public bool Loop;
            [Tooltip("One-shots: hold the last frame instead of going back to the default clip.")]
            public bool HoldLast;
        }

        [SerializeField] private Clip[] clips = new Clip[0];
        [SerializeField] private string defaultClip = "Idle";
        [SerializeField] private bool unscaledTime = true;

        private SpriteRenderer _sr;
        private Clip _current;
        private float _time;
        private Action _onDone;
        private readonly Dictionary<string, Clip> _byName = new Dictionary<string, Clip>();

        public string Current => _current != null ? _current.Name : "";

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            foreach (Clip c in clips) if (c != null && !string.IsNullOrEmpty(c.Name)) _byName[c.Name] = c;
            Play(defaultClip);
        }

        /// <summary>Length of a clip in seconds (0 if missing).</summary>
        public float Duration(string clip) =>
            _byName.TryGetValue(clip, out Clip c) && c.Frames.Length > 0 ? c.Frames.Length / c.Fps : 0f;

        public bool Has(string clip) => _byName.ContainsKey(clip);

        /// <summary>Starts a clip from its first frame. onDone fires when a one-shot ends.</summary>
        public void Play(string clip, Action onDone = null)
        {
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            if (!_byName.TryGetValue(clip, out Clip c) || c.Frames.Length == 0)
            {
                onDone?.Invoke();
                return;
            }
            _current = c;
            _time = 0f;
            _onDone = onDone;
            _sr.sprite = c.Frames[0];
        }

        private void Update()
        {
            if (_current == null || _current.Frames.Length == 0) return;
            _time += unscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            int frame = Mathf.FloorToInt(_time * _current.Fps);
            if (frame >= _current.Frames.Length)
            {
                if (_current.Loop) frame %= _current.Frames.Length;
                else
                {
                    Clip done = _current;
                    Action cb = _onDone;
                    _onDone = null;
                    if (done.HoldLast)
                    {
                        _sr.sprite = done.Frames[done.Frames.Length - 1];
                        _current = null;
                    }
                    else Play(defaultClip);
                    cb?.Invoke();
                    return;
                }
            }
            _sr.sprite = _current.Frames[frame];
        }
    }
}
