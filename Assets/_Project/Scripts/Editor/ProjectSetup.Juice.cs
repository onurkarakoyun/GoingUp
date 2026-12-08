using Elevator.Combat;
using Elevator.Core.Audio;
using Elevator.Enemies;
using Elevator.Rooms;
using Elevator.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using static Elevator.EditorTools.FoundationSetup;

namespace Elevator.EditorTools
{
    /// <summary>Presentation polish: spawn puff, hurt vignette, cleared stamp, floor title, room lamps, door wipe.</summary>
    public static partial class ProjectSetup
    {
        private const string SpawnPuffPath = PrefabsVfx + "/EnemySpawnPuff.prefab";

        /// <summary>Spawn puff prefab (smoke + circus confetti), hooked onto the enemy prefab.</summary>
        private static void CreateJuiceAssets()
        {
            var root = new GameObject("EnemySpawnPuff");
            Material glow = GlowMaterial;
            AddChildBurst(root, "Smoke", glow, 9, 1.4f, new Vector2(0.5f, 0.9f), new Vector2(0.5f, 0.8f), new Color(0.75f, 0.72f, 0.68f, 0.5f), 25, 0.3f, grow: 2f);
            AddChildBurst(root, "Flash", glow, 1, 0f, new Vector2(1.4f, 1.6f), new Vector2(0.08f, 0.1f), new Color(1f, 0.9f, 0.75f, 0.7f), 26, 0f);
            AddChildBurst(root, "Confetti", GetUnlitMaterial("Mat_Backdrop", GetWhiteSprite().texture), 16, 4f,
                          new Vector2(0.06f, 0.1f), new Vector2(0.6f, 1.1f), Color.white, 27, 0.2f, grow: 1f);
            var confetti = root.transform.Find("Confetti").GetComponent<ParticleSystem>();
            var main = confetti.main;
            var colors = new Gradient();
            colors.SetKeys(new[]
            {
                new GradientColorKey(new Color(0.9f, 0.2f, 0.25f), 0f), new GradientColorKey(new Color(1f, 0.8f, 0.2f), 0.33f),
                new GradientColorKey(new Color(0.25f, 0.6f, 0.95f), 0.66f), new GradientColorKey(new Color(0.95f, 0.95f, 0.9f), 1f)
            }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            main.startColor = new ParticleSystem.MinMaxGradient(colors) { mode = ParticleSystemGradientMode.RandomColor };
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = 0.6f;
            var rot = confetti.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-8f, 8f);
            PrefabUtility.SaveAsPrefabAsset(root, SpawnPuffPath);
            Object.DestroyImmediate(root);

            string enemyPath = PrefabsEnemies + "/Enemy.prefab";
            GameObject enemy = PrefabUtility.LoadPrefabContents(enemyPath);
            try
            {
                Set(enemy.GetComponent<EnemyBase>(), "spawnVfx", AssetDatabase.LoadAssetAtPath<GameObject>(SpawnPuffPath));
                PrefabUtility.SaveAsPrefabAsset(enemy, enemyPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(enemy);
            }
        }

        /// <summary>Floor overlay: hurt vignette, "CLEARED" stamp and (floorNumber > 0) the floor title card.</summary>
        private static void BuildJuiceUi(Transform ui, Assets a, int floorNumber)
        {
            Canvas canvas = NewOverlayCanvas(ui, "Juice_Canvas", 40, false);

            // Hurt vignette (under everything else on this canvas).
            Image vignette = CreateImage(canvas.transform, "HurtVignette", VignetteSprite(), new Color(0.75f, 0.03f, 0.03f, 0f), false);
            Stretch(vignette.rectTransform, 0f);
            var hurt = canvas.gameObject.AddComponent<HurtVignetteHUD>();
            Set(hurt, "channel", a.PlayerHealthChanged);
            Set(hurt, "vignette", vignette);
            AudioSetup.SetCue(hurt, "heartbeat", SoundId.Heartbeat);

            // Cleared marquee: a plum banner in the HUD's bulb frame, gold word, small subtitle,
            // a shine sweeping across (masked to the banner). Stars are added at runtime.
            var stampRoot = new GameObject("ClearedStamp", typeof(RectTransform));
            stampRoot.transform.SetParent(canvas.transform, false);
            Stretch((RectTransform)stampRoot.transform, 0f);
            stampRoot.AddComponent<CanvasGroup>();
            Sprite uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            Image box = CreateImage(stampRoot.transform, "Banner", uiSprite, new Color(0.16f, 0.06f, 0.13f, 0.94f), false);
            box.type = Image.Type.Sliced;
            Anchor(box.rectTransform, new Vector2(0.5f, 0.78f), Vector2.zero, new Vector2(640f, 150f));
            Sprite frame = LoadUiSprite("UI_Frame", new Vector4(100, 100, 100, 100));
            if (frame != null) AddSkinOverlay(box.rectTransform, frame, 2.6f, new Vector2(10f, 10f));

            var maskGo = new GameObject("ShineMask", typeof(RectTransform));
            maskGo.transform.SetParent(box.transform, false);
            Stretch((RectTransform)maskGo.transform, 8f);
            maskGo.AddComponent<RectMask2D>();
            Image shine = CreateImage(maskGo.transform, "Shine", GetWhiteSprite(), new Color(1f, 0.95f, 0.8f, 0.16f), false);
            shine.raycastTarget = false;
            Anchor(shine.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(70f, 260f));
            shine.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -22f);

            TextMeshProUGUI word = CreateUiText(box.transform, "Word", "CLEARED", 78f, new Color(1f, 0.82f, 0.42f));
            word.textWrappingMode = TextWrappingModes.NoWrap;
            word.enableAutoSizing = true;
            word.fontSizeMin = 40f;
            word.fontSizeMax = 78f;
            word.characterSpacing = 10f;
            word.alignment = TextAlignmentOptions.Center;
            word.outlineWidth = 0.22f;
            word.outlineColor = new Color32(34, 12, 26, 255);
            RectTransform wrt = word.rectTransform;
            wrt.anchorMin = new Vector2(0f, 0.3f); wrt.anchorMax = new Vector2(1f, 1f);
            wrt.offsetMin = new Vector2(70f, 0f); wrt.offsetMax = new Vector2(-70f, -12f);

            TextMeshProUGUI clearSub = CreateUiText(box.transform, "Sub", "DOORS OPEN", 24f, new Color(0.95f, 0.88f, 0.74f));
            clearSub.textWrappingMode = TextWrappingModes.NoWrap;
            clearSub.alignment = TextAlignmentOptions.Center;
            clearSub.characterSpacing = 16f;
            RectTransform srt = clearSub.rectTransform;
            srt.anchorMin = new Vector2(0f, 0f); srt.anchorMax = new Vector2(1f, 0.34f);
            srt.offsetMin = new Vector2(70f, 14f); srt.offsetMax = new Vector2(-70f, 0f);

            var stamp = stampRoot.AddComponent<RoomClearStampHUD>();
            Set(stamp, "stamp", box.rectTransform);
            Set(stamp, "label", word);
            Set(stamp, "subLabel", clearSub);
            Set(stamp, "shine", shine.rectTransform);
            AudioSetup.SetCue(stamp, "stampSound", SoundId.Stamp);

            if (floorNumber <= 0) return;
            var card = new GameObject("FloorTitle", typeof(RectTransform));
            card.transform.SetParent(canvas.transform, false);
            Stretch((RectTransform)card.transform, 0f);
            card.AddComponent<CanvasGroup>();
            var amber = new Color(1f, 0.82f, 0.5f);
            TextMeshProUGUI title = CreateUiText(card.transform, "Title", $"FLOOR {floorNumber}", 110f, amber);
            title.fontStyle = FontStyles.Bold;
            title.alignment = TextAlignmentOptions.Center;
            title.outlineWidth = 0.18f;
            title.outlineColor = new Color32(20, 8, 4, 255);
            Anchor(title.rectTransform, new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(1400f, 150f));
            Image rule = CreateImage(card.transform, "Rule", GetWhiteSprite(), new Color(1f, 0.82f, 0.5f, 0.8f), false);
            Anchor(rule.rectTransform, new Vector2(0.5f, 0.62f), new Vector2(0f, -78f), new Vector2(620f, 4f));
            TextMeshProUGUI sub = CreateUiText(card.transform, "Subtitle", "", 42f, new Color(0.92f, 0.86f, 0.76f));
            sub.alignment = TextAlignmentOptions.Center;
            sub.characterSpacing = 18f;
            Anchor(sub.rectTransform, new Vector2(0.5f, 0.62f), new Vector2(0f, -120f), new Vector2(1400f, 60f));
            var titleCard = card.AddComponent<FloorTitleCard>();
            Set(titleCard, "title", title);
            Set(titleCard, "subtitle", sub);
            Set(titleCard, "rule", rule.rectTransform);
            Set(titleCard, "floorNumber", floorNumber);
            Set(titleCard, "subtitleKey", $"floor.{floorNumber}.subtitle");
        }

        /// <summary>A tired warm ceiling lamp over each fight room.</summary>
        private static void AddRoomLamp(RoomController room)
        {
            var area = room.GetComponent<BoxCollider2D>();
            Vector2 size = area != null ? Vector2.Scale(area.size, room.transform.lossyScale) : new Vector2(16f, 9f);
            var go = new GameObject("Lamp");
            go.transform.SetParent(room.transform, false);
            go.transform.localPosition = area != null ? (Vector3)area.offset : Vector3.zero;
            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = new Color(1f, 0.82f, 0.6f);
            light.intensity = 0.45f;
            light.pointLightOuterRadius = Mathf.Min(size.x, size.y) * 0.65f;
            light.pointLightInnerRadius = light.pointLightOuterRadius * 0.15f;
            go.AddComponent<LightFlicker>();
        }

        /// <summary>
        /// Circus iris for the scene-transition wipe (Bootstrap fader canvas): a black square with a
        /// see-through circle, four black bands round it and a gold rim on the circle's edge.
        /// </summary>
        private static void AddFaderIris(GameObject faderCanvas, ScreenFader fader)
        {
            if (faderCanvas.GetComponent<CanvasScaler>() == null)
            {
                var scaler = faderCanvas.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
                // Expand: the 1920x1080 layout always fits, whatever the aspect ratio.
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            }
            Sprite hole = PaintSprite("Fader_IrisHole", new IconCanvas(512, 512), c =>
            {
                for (int y = 0; y < c.H; y++)
                for (int x = 0; x < c.W; x++)
                {
                    float u = (x + 0.5f) / c.W * 2f - 1f, v = (y + 0.5f) / c.H * 2f - 1f;
                    float d = Mathf.Sqrt(u * u + v * v);
                    c.Px[y * c.W + x] = new Color(1f, 1f, 1f, Mathf.Clamp01((d - 0.985f) / 0.015f));
                }
            }, new Vector2(0.5f, 0.5f), 100f);
            Sprite rim = PaintSprite("Fader_IrisRim", new IconCanvas(512, 512), c =>
            {
                for (int y = 0; y < c.H; y++)
                for (int x = 0; x < c.W; x++)
                {
                    float u = (x + 0.5f) / c.W * 2f - 1f, v = (y + 0.5f) / c.H * 2f - 1f;
                    float d = Mathf.Sqrt(u * u + v * v);
                    // Bright gold band with a soft glow inward, like the marquee bulbs' light.
                    float band = Mathf.Clamp01(1f - Mathf.Abs(d - 0.975f) / 0.02f);
                    float glow = Mathf.Clamp01(1f - (0.975f - d) / 0.08f) * (d < 0.975f ? 0.35f : 0f);
                    c.Px[y * c.W + x] = new Color(1f, 1f, 1f, Mathf.Max(band, glow));
                }
            }, new Vector2(0.5f, 0.5f), 100f);

            var irisGo = new GameObject("Iris", typeof(RectTransform));
            irisGo.transform.SetParent(faderCanvas.transform, false);
            var iris = (RectTransform)irisGo.transform;
            iris.anchorMin = iris.anchorMax = iris.pivot = new Vector2(0.5f, 0.5f);
            iris.sizeDelta = new Vector2(2400f, 2400f);
            Image holeImg = irisGo.AddComponent<Image>();
            holeImg.sprite = hole;
            holeImg.color = Color.black;
            holeImg.raycastTarget = false;

            void Band(string name, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 size)
            {
                var go = new GameObject(name, typeof(RectTransform));
                go.transform.SetParent(iris, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = size;
                var img = go.AddComponent<Image>();
                img.color = Color.black;
                img.raycastTarget = false;
            }
            const float far = 6000f;
            Band("Left", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 0.5f), new Vector2(far, far * 2f));
            Band("Right", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f), new Vector2(far, far * 2f));
            Band("Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, far));
            Band("Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, far));

            var rimGo = new GameObject("Rim", typeof(RectTransform));
            rimGo.transform.SetParent(iris, false);
            var rrt = (RectTransform)rimGo.transform;
            rrt.anchorMin = Vector2.zero; rrt.anchorMax = Vector2.one;
            rrt.offsetMin = rrt.offsetMax = Vector2.zero;
            var rimImg = rimGo.AddComponent<Image>();
            rimImg.sprite = rim;
            rimImg.color = new Color(1f, 0.82f, 0.42f);
            rimImg.raycastTarget = false;

            Set(fader, "iris", iris);
            AudioSetup.SetCue(fader, "closeSound", SoundId.UiClick);
            irisGo.SetActive(false);
        }

        private static Sprite VignetteSprite() =>
            PaintSprite("Hud_Vignette", new IconCanvas(256, 144), c =>
            {
                for (int y = 0; y < c.H; y++)
                for (int x = 0; x < c.W; x++)
                {
                    float u = (x + 0.5f) / c.W * 2f - 1f, v = (y + 0.5f) / c.H * 2f - 1f;
                    float d = Mathf.Sqrt(u * u * 0.85f + v * v);
                    float a = Mathf.Clamp01((d - 0.55f) / 0.6f);
                    c.Px[y * c.W + x] = new Color(1f, 1f, 1f, a * a);
                }
            }, new Vector2(0.5f, 0.5f), 144f);

        // Hollow rounded box (9-sliced) for the stamp border.
        private static Sprite RingBoxSprite()
        {
            Sprite s = PaintSprite("Hud_StampBox", new IconCanvas(64, 64), c =>
            {
                for (int y = 0; y < c.H; y++)
                for (int x = 0; x < c.W; x++)
                {
                    float d = Mathf.Min(Mathf.Min(x, c.W - 1 - x), Mathf.Min(y, c.H - 1 - y));
                    float a = d < 2f ? 0f : d < 10f ? 1f : 0f;
                    c.Px[y * c.W + x] = new Color(1f, 1f, 1f, a);
                }
            }, new Vector2(0.5f, 0.5f), 64f);
            string path = AssetDatabase.GetAssetPath(s);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            if (imp != null && imp.spriteBorder != new Vector4(16f, 16f, 16f, 16f))
            {
                imp.spriteBorder = new Vector4(16f, 16f, 16f, 16f);
                imp.SaveAndReimport();
                s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            return s;
        }
    }
}
