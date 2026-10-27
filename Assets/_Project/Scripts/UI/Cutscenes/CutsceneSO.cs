using System;
using UnityEngine;

namespace Elevator.UI
{
    /// <summary>A short illustrated story beat: still panels with a slow pan/zoom and a caption each.</summary>
    [CreateAssetMenu(menuName = "Elevator/Cutscene", fileName = "Cutscene")]
    public sealed class CutsceneSO : ScriptableObject
    {
        [Serializable]
        public sealed class Panel
        {
            public Sprite Image;
            [Tooltip("Localization key of the caption.")]
            public string CaptionKey;
            [TextArea(2, 4)] public string CaptionFallback;
            [Min(1f)] public float Seconds = 5f;
            [Tooltip("Start and end zoom (1 = fills the screen).")]
            public Vector2 Zoom = new Vector2(1.08f, 1.0f);
            [Tooltip("Start and end offset of the image centre, in screen fractions.")]
            public Vector2 PanFrom = new Vector2(-0.02f, 0f);
            public Vector2 PanTo = new Vector2(0.02f, 0f);
        }

        public string Id = "intro";
        public Panel[] Panels = new Panel[0];
        [Tooltip("Played once per save slot when true (story beats), every time when false.")]
        public bool OncePerSlot = true;
    }
}
