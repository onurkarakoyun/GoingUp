using UnityEngine;

namespace Elevator.Core
{
    /// <summary>
    /// Keeps the game at 16:9 on every monitor, so the UI sits in the same place on every PC.
    /// On a non-16:9 screen in full screen it picks the largest 16:9 resolution that fits;
    /// Unity then shows black bars at the sides or top. A 16:9 screen is left untouched.
    /// </summary>
    public sealed class AspectLock : MonoBehaviour
    {
        private int _lastW, _lastH;
        private FullScreenMode _lastMode;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Create()
        {
            if (Application.isEditor || Application.platform == RuntimePlatform.WebGLPlayer) return;
            var go = new GameObject(nameof(AspectLock));
            DontDestroyOnLoad(go);
            go.AddComponent<AspectLock>();
        }

        private void Start() => Apply();

        private void Update()
        {
            // Re-check only when the window changes (Alt+Enter, display change).
            if (Screen.width != _lastW || Screen.height != _lastH || Screen.fullScreenMode != _lastMode) Apply();
        }

        private void Apply()
        {
            _lastW = Screen.width;
            _lastH = Screen.height;
            _lastMode = Screen.fullScreenMode;
            if (_lastMode == FullScreenMode.Windowed) return;

            int sw = UnityEngine.Display.main.systemWidth, sh = UnityEngine.Display.main.systemHeight;
            int w, h;
            if (sw * 9 > sh * 16) { h = sh; w = h * 16 / 9; }
            else { w = sw; h = w * 9 / 16; }
            if (Mathf.Abs(Screen.width - w) <= 2 && Mathf.Abs(Screen.height - h) <= 2) return;
            Screen.SetResolution(w, h, FullScreenMode.FullScreenWindow);
        }
    }
}
