using UnityEngine;

namespace Elevator.Core.Diagnostics
{
    /// <summary>
    /// TEMPORARY: frame-rate readout in the top-left corner of every scene, for checking performance.
    /// Creates itself at startup; delete this file to remove it.
    /// Shows the average FPS and the slowest frame of the last half second.
    /// </summary>
    public sealed class FpsCounter : MonoBehaviour
    {
        private const float Window = 0.5f;

        private float _elapsed, _worst;
        private int _frames;
        private string _text = "FPS --";
        private GUIStyle _style;
        private readonly Rect _box = new Rect(6f, 4f, 230f, 24f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var go = new GameObject(nameof(FpsCounter));
            DontDestroyOnLoad(go);
            go.AddComponent<FpsCounter>();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _elapsed += dt;
            _frames++;
            if (dt > _worst) _worst = dt;
            if (_elapsed < Window) return;
            _text = $"FPS {Mathf.RoundToInt(_frames / _elapsed)}   min {Mathf.RoundToInt(1f / Mathf.Max(_worst, 0.0001f))}   {(_worst * 1000f):0.0} ms";
            _elapsed = 0f;
            _frames = 0;
            _worst = 0f;
        }

        private void OnGUI()
        {
            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold };
                _style.normal.textColor = new Color(0.4f, 1f, 0.45f);
            }
            GUI.depth = -1000;
            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(_box, Texture2D.whiteTexture);
            GUI.color = old;
            GUI.Label(new Rect(_box.x + 6f, _box.y + 2f, _box.width, _box.height), _text, _style);
        }
    }
}
