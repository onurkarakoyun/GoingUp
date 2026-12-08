using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static Elevator.EditorTools.FoundationSetup;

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
            vignette.intensity.Override(0.3f);
            vignette.smoothness.Override(0.45f);
            vignette.color.Override(new Color(0.03f, 0.015f, 0.01f));

            var bloom = Get<Bloom>();
            bloom.threshold.Override(0.8f);
            bloom.intensity.Override(0.5f);
            bloom.scatter.Override(0.65f);
            bloom.tint.Override(new Color(1f, 0.85f, 0.65f));

            var grain = Get<FilmGrain>();
            grain.type.Override(FilmGrainLookup.Medium2);
            grain.intensity.Override(0.14f);
            grain.response.Override(0.8f);

            // Circus night: shadows lean violet, highlights warm (lamps, glows, skin).
            var split = Get<SplitToning>();
            split.shadows.Override(new Color(0.42f, 0.36f, 0.62f));
            split.highlights.Override(new Color(0.7f, 0.58f, 0.44f));
            split.balance.Override(-15f);

            // PostFxPulse drives these on hits, slams, camera pans and low health.
            var aberration = Get<ChromaticAberration>();
            aberration.intensity.Override(0f);
            var lens = Get<LensDistortion>();
            lens.intensity.Override(0f);
            lens.scale.Override(1f);

            var color = Get<ColorAdjustments>();
            color.contrast.Override(12f);
            color.saturation.Override(-6f);
            color.colorFilter.Override(new Color(1f, 0.96f, 0.9f));

            EditorUtility.SetDirty(profile);
            return profile;
        }

        // =============================================================== particles

        /// <summary>Radial glow (white centre fading to nothing): the texture for every soft particle.</summary>
        private static Texture2D GetGlowTexture()
        {
            string path = $"{Generated}/Fx_Glow.png";
            if (!System.IO.File.Exists(path))
            {
                const int n = 64;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                    float a = Mathf.Clamp01(1f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a * (3f - 2f * a)));
                }
                tex.Apply();
                System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = false;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Material GlowMaterial => GetUnlitMaterial("Mat_FxGlow", GetGlowTexture());

        /// <summary>
        /// Re-dresses the combat particles: soft glow instead of square bits, a flash on hits,
        /// and a death burst with flash, smoke and slowing shards. Runs on the saved prefabs.
        /// </summary>
        private static void UpgradeVfxPrefabs()
        {
            Material glow = GlowMaterial;
            foreach (string path in new[] { HitSparkPath, PrefabsVfx + "/EnemyDeathBurst.prefab", VfxParryPath, VfxDustPuffPath, VfxDustBurstPath, VfxEscapeDustPath })
            {
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    foreach (var r in root.GetComponentsInChildren<ParticleSystemRenderer>(true)) r.sharedMaterial = glow;
                    var ps = root.GetComponent<ParticleSystem>();
                    if (path == HitSparkPath)
                    {
                        var main = ps.main;
                        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
                        AddChildBurst(root, "Flash", glow, 1, 0f, new Vector2(0.7f, 0.9f), new Vector2(0.06f, 0.09f), new Color(1f, 0.95f, 0.8f, 0.9f), 31, 0f);
                    }
                    else if (path.EndsWith("EnemyDeathBurst.prefab"))
                    {
                        var main = ps.main;
                        main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.22f);
                        main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 8f);
                        var limit = ps.limitVelocityOverLifetime;
                        limit.enabled = true;
                        limit.limit = 0.6f;
                        limit.dampen = 0.15f; // shards fly out, then slow to a drift
                        AddChildBurst(root, "Flash", glow, 1, 0f, new Vector2(1.8f, 2.2f), new Vector2(0.1f, 0.14f), new Color(1f, 0.92f, 0.8f, 0.85f), 32, 0f);
                        AddChildBurst(root, "Smoke", glow, 7, 0.6f, new Vector2(0.5f, 0.9f), new Vector2(0.45f, 0.8f), new Color(0.12f, 0.1f, 0.09f, 0.55f), 29, 0.25f, grow: 2.2f);
                    }
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }

        private static void AddChildBurst(GameObject parent, string name, Material mat, int count, float speed, Vector2 size,
                                          Vector2 life, Color color, int order, float radius, float grow = 0.4f)
        {
            Transform old = parent.transform.Find(name);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 0.3f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
            main.startSpeed = speed;
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = true;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = Mathf.Max(0.001f, radius);
            var sizeLife = ps.sizeOverLifetime;
            sizeLife.enabled = true;
            sizeLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, grow));
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.sortingOrder = order;
        }

        /// <summary>Slow warm dust drifting in front of the camera (screen space, always on).</summary>
        private static void AddAmbientMotes(UnityEngine.SceneManagement.Scene scene)
        {
            Camera cam = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Camera c in root.GetComponentsInChildren<Camera>(true))
                {
                    if (c.CompareTag("MainCamera")) cam = c;
                }
            }
            if (cam == null) return;
            Transform old = cam.transform.Find("Ambient_Motes");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var go = new GameObject("Ambient_Motes");
            go.transform.SetParent(cam.transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, 10f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 5f;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.03f, 0.15f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.6f, 0.35f), new Color(0.8f, 0.75f, 0.7f, 0.2f));
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 80;
            var emission = ps.emission;
            emission.rateOverTime = 7f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(22f, 13f, 0.1f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.12f;
            noise.frequency = 0.25f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = GlowMaterial;
            r.sortingOrder = 55;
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
                AddAmbientMotes(scene);
                volume.isGlobal = true;
                volume.sharedProfile = profile;
                var pulse = volume.GetComponent<Elevator.UI.PostFxPulse>();
                if (pulse == null) pulse = volume.gameObject.AddComponent<Elevator.UI.PostFxPulse>();
                var juice = CreateAssets();
                Set(pulse, "playerHealth", juice.PlayerHealthChanged);
                Set(pulse, "cameraShake", juice.CameraShake);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }
    }
}
