using UnityEngine;
using UnityEngine.SceneManagement;

namespace Elevator.Core.Scenes
{
    /// <summary>
    /// Keeps exactly one additive "content" scene loaded next to the persistent Bootstrap scene.
    /// </summary>
    public sealed class SceneLoader
    {
        private string _currentContentScene;

        public string CurrentContentScene => _currentContentScene;

        public async Awaitable LoadContentSceneAsync(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                Debug.LogError("[SceneLoader] Scene name is empty.");
                return;
            }

            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"[SceneLoader] Scene '{sceneName}' is not in Build Settings.");
                return;
            }

            if (!string.IsNullOrEmpty(_currentContentScene))
            {
                Scene loaded = SceneManager.GetSceneByName(_currentContentScene);
                if (loaded.isLoaded)
                {
                    await SceneManager.UnloadSceneAsync(loaded);
                }
                _currentContentScene = null;
            }

            await SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);

            Scene newScene = SceneManager.GetSceneByName(sceneName);
            if (newScene.IsValid())
            {
                SceneManager.SetActiveScene(newScene);
            }
            _currentContentScene = sceneName;
        }
    }
}
