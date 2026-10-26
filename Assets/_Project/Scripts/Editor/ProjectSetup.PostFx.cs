using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Elevator.EditorTools
{
    /// <summary>
    /// Shared screen look for every scene: soft vignette, gentle bloom on lamps and glows, film grain
    /// and a touch more contrast. One volume profile; a last pass adds it to each built scene.
    /// </summary>
    public static partial class ProjectSetup
    {
        private static VolumeProfile GetPostFxProfile()
        {
            string path = $"{Generated}/PostFx_Profile.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }

            T Get<T>() where T : VolumeComponent
            {
                if (profile.TryGet(out T c)) return c;
                c = profile.Add<T>(true);
                c.name = typeof(T).Name;
                AssetDatabase.AddObjectToAsset(c, profile);
                return c;
            }

            var vignette = Get<Vignette>();
            vignette.intensity.Override(0.34f);
            vignette.smoothness.Override(0.45f);
            vignette.color.Override(new Color(0.03f, 0.015f, 0.01f));

            var bloom = Get<Bloom>();
            bloom.threshold.Override(0.85f);
            bloom.intensity.Override(0.55f);
            bloom.scatter.Override(0.65f);
            bloom.tint.Override(new Color(1f, 0.85f, 0.65f));

            var grain = Get<FilmGrain>();
            grain.type.Override(FilmGrainLookup.Medium2);
            grain.intensity.Override(0.22f);
            grain.response.Override(0.8f);

            var color = Get<ColorAdjustments>();
            color.contrast.Override(12f);
            color.saturation.Override(-6f);
            color.colorFilter.Override(new Color(1f, 0.96f, 0.9f));

            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static void ApplyPostFx(IEnumerable<string> scenes)
        {
            VolumeProfile profile = GetPostFxProfile();
            foreach (string scenePath in scenes)
            {
                var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                Volume volume = null;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    volume = volume != null ? volume : root.GetComponentInChildren<Volume>(true);
                    foreach (Camera cam in root.GetComponentsInChildren<Camera>(true))
                    {
                        cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                    }
                }
                if (volume == null) volume = new GameObject("PostFx_Volume").AddComponent<Volume>();
                volume.isGlobal = true;
                volume.sharedProfile = profile;
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }
    }
}
