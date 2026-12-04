using System.Collections.Generic;
using Elevator.Core.Audio;
using Elevator.Core.Map;
using Elevator.MiniGames;
using Elevator.Rooms;
using Elevator.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Elevator.EditorTools.FoundationSetup;

namespace Elevator.EditorTools
{
    /// <summary>
    /// Game-feel pass: VFX prefabs, the fuse / pipe consoles and the console pool, door icons,
    /// and the weapon HUD, item toast, pause menu, run summary and full-map toggle.
    /// </summary>
    public static partial class ProjectSetup
    {
        private const string VfxParryPath = PrefabsVfx + "/VFX_Parry.prefab";
        private const string VfxDustPuffPath = PrefabsVfx + "/VFX_DustPuff.prefab";
        private const string VfxDustBurstPath = PrefabsVfx + "/VFX_DustBurst.prefab";
        private const string VfxEscapeDustPath = PrefabsVfx + "/VFX_EscapeDust.prefab";

        // =============================================================== assets

        private static void CreatePolishAssets()
        {
            Sprite circle = GetCircleSprite();
            Material soft = GetUnlitMaterial("Mat_ParticleSoft", circle.texture);
            Material hard = GetUnlitMaterial("Mat_Particle", GetWhiteSprite().texture);

            CreateBurstVfx(VfxParryPath, "VFX_Parry", hard, 18, new Vector2(4f, 9f), new Vector2(0.05f, 0.12f),
                new Vector2(0.12f, 0.3f), new Color(1f, 1f, 0.85f), new Color(1f, 0.75f, 0.3f), 0f, 0.05f, 40);
            CreateBurstVfx(VfxDustPuffPath, "VFX_DustPuff", soft, 10, new Vector2(0.8f, 2.4f), new Vector2(0.15f, 0.35f),
                new Vector2(0.3f, 0.6f), new Color(0.75f, 0.68f, 0.6f, 0.8f), new Color(0.45f, 0.4f, 0.35f, 0.7f), 0.2f, 0.15f, 31);
            CreateBurstVfx(VfxDustBurstPath, "VFX_DustBurst", soft, 34, new Vector2(1.5f, 5f), new Vector2(0.2f, 0.5f),
                new Vector2(0.4f, 0.9f), new Color(0.8f, 0.72f, 0.62f, 0.85f), new Color(0.4f, 0.35f, 0.3f, 0.75f), 0.35f, 0.5f, 31);
            CreateEscapeDustPrefab(soft);
        }

        private static GameObject CreateBurstVfx(string path, string name, Material mat, int count, Vector2 speed, Vector2 size,
                                                 Vector2 life, Color a, Color b, float gravity, float radius, int order)
        {
            var go = new GameObject(name);
            try
            {
                var ps = go.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main;
                main.duration = 0.4f;
                main.loop = false;
                main.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
                main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
                main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
                main.startColor = new ParticleSystem.MinMaxGradient(a, b);
                main.gravityModifier = gravity;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.playOnAwake = true;
                main.stopAction = ParticleSystemStopAction.Destroy;

                var emission = ps.emission;
                emission.rateOverTime = 0f;
                emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.radius = radius;

                var sizeLife = ps.sizeOverLifetime;
                sizeLife.enabled = true;
                sizeLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));

                var col = ps.colorOverLifetime;
                col.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                          new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
                col.color = g;

                var renderer = go.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = mat;
                renderer.sortingOrder = order;
                PrefabUtility.SaveAsPrefabAsset(go, path);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        /// <summary>Looping dust that falls across the screen; parented to the camera during the escape.</summary>
        private static void CreateEscapeDustPrefab(Material mat)
        {
            var go = new GameObject("VFX_EscapeDust");
            try
            {
                var ps = go.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main;
                main.duration = 2f;
                main.loop = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.3f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.16f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.8f, 0.72f, 0.6f, 0.75f), new Color(0.5f, 0.45f, 0.4f, 0.55f));
                main.gravityModifier = 0.25f;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.playOnAwake = true;
                main.maxParticles = 300;

                var emission = ps.emission;
                emission.rateOverTime = 70f;
                emission.SetBursts(new[] { new ParticleSystem.Burst(0.5f, 12, 3, 1.4f) });

                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(22f, 0.5f, 1f);
                go.transform.localPosition = new Vector3(0f, 6.5f, 10f);

                var col = ps.colorOverLifetime;
                col.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                          new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
                col.color = g;

                var renderer = go.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = mat;
                renderer.sortingOrder = 60;
                PrefabUtility.SaveAsPrefabAsset(go, VfxEscapeDustPath);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        // =============================================================== consoles (pool)

        /// <summary>Every console variant at one spot; ConsoleSlot keeps one at runtime.</summary>
        private static ConsoleSlot BuildConsoleSlot(Transform room, Vector2 position, FloorAssets f, string fixedId = "", float wallX = -3.4f)
        {
            var slotGo = new GameObject("ConsoleSlot");
            slotGo.transform.SetParent(room, false);
            slotGo.transform.position = position;
            var variants = new List<WorldMiniGameBase>
            {
                BuildWireConsole(slotGo.transform, position, f),
                BuildValveConsole(slotGo.transform, position, f),
                BuildMemoryConsole(slotGo.transform, position, f),
                BuildFuseConsole(slotGo.transform, position, f),
                BuildPipeConsole(slotGo.transform, position, f),
                BuildLampConsole(slotGo.transform, position, f)
            };
            foreach (WorldMiniGameBase v in variants)
            {
                // The puzzle is a close-up over the room now: drawn above everything, never in the way.
                v.gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder = 200;
                foreach (BoxCollider2D box in v.GetComponents<BoxCollider2D>()) box.isTrigger = true;
                v.gameObject.SetActive(false);
            }
            var slot = slotGo.AddComponent<ConsoleSlot>();
            SetArray(slot, "variants", variants.ToArray());
            Set(slot, "fixedId", fixedId ?? "");
            Set(slot, "runState", f.A.RunState);
            BuildConsoleMachine(room, slot, wallX);
            return slot;
        }

        // Puzzle machine art: 948 x 754 px, pivot bottom-centre; medallion and lamp centres in pixels.
        private const float MachineHeight = 1.9f, MachinePxW = 948f, MachinePxH = 754f;
        private static readonly Vector2 MachineMedallionPx = new Vector2(474f, 299f), MachineLampPx = new Vector2(474f, 37f);

        /// <summary>The wall machine that holds the room's puzzle (E opens the close-up).</summary>
        private static void BuildConsoleMachine(Transform room, ConsoleSlot slot, float wallX)
        {
            Sprite sprite = LoadArtSprite("Props/Puzzle_Machine", MachineHeight, new Vector2(0.5f, 0f));
            if (sprite == null) return;
            Vector2 c = room.position;
            var root = new GameObject("ConsoleMachine");
            root.transform.SetParent(room, false);
            root.transform.position = c + new Vector2(wallX, RoomH * 0.5f - WallT * 0.5f - WallFaceHeight - 1.15f);

            var art = new GameObject("Art");
            art.transform.SetParent(root.transform, false);
            art.AddComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder = 10;
            var body = art.AddComponent<SpriteRenderer>();
            body.sprite = sprite;

            float k = MachineHeight / MachinePxH;
            Vector3 Px(Vector2 px) => new Vector3((px.x - MachinePxW * 0.5f) * k, (MachinePxH - px.y) * k, 0f);

            var iconGo = new GameObject("Icon");
            iconGo.transform.SetParent(art.transform, false);
            iconGo.transform.localPosition = Px(MachineMedallionPx);
            var icon = iconGo.AddComponent<SpriteRenderer>();
            icon.sortingOrder = 2;
            iconGo.transform.localScale = Vector3.one * 0.5f; // icons are imported 1 unit tall

            var lampGo = new GameObject("Lamp");
            lampGo.transform.SetParent(art.transform, false);
            lampGo.transform.localPosition = Px(MachineLampPx);
            lampGo.transform.localScale = Vector3.one * 0.16f;
            var lamp = lampGo.AddComponent<SpriteRenderer>();
            lamp.sprite = GetCircleSprite();
            lamp.sortingOrder = 3;

            var blocker = new GameObject("Base") { layer = LayerMask.NameToLayer(ObstaclesLayer) };
            blocker.transform.SetParent(root.transform, false);
            var box = blocker.AddComponent<BoxCollider2D>();
            box.size = new Vector2(2.1f, 0.4f);
            box.offset = new Vector2(0f, 0.2f);

            // Dims the room while the close-up is open (just under the puzzle's sorting group).
            var dimGo = new GameObject("Dim");
            dimGo.transform.SetParent(root.transform, false);
            dimGo.transform.position = c;
            dimGo.transform.localScale = new Vector3(RoomW, RoomH, 1f);
            var dim = dimGo.AddComponent<SpriteRenderer>();
            dim.sprite = GetWhiteSprite();
            dim.color = new Color(0f, 0f, 0f, 0f);
            dim.sortingOrder = 190;

            var trigger = root.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 1.5f;
            trigger.offset = new Vector2(0f, -0.4f);

            var machine = root.AddComponent<ConsoleMachine>();
            Set(machine, "slot", slot);
            Set(machine, "iconPlate", icon);
            Set(machine, "lamp", lamp);
            Set(machine, "dim", dim);
            string[] ids = { "wire_match", "pressure_valve", "memory_relay", "fuse_panel", "pipe_flow", "lamp_grid" };
            var icons = new Sprite[]
            {
                PaintIcon("Icon_Console_Wires", PaintWireConsole), PaintIcon("Icon_Console_Valve", PaintValveConsole),
                PaintIcon("Icon_Console_Memory", PaintMemoryConsole), PaintIcon("Icon_Console_Fuses", PaintFuseConsoleIcon),
                PaintIcon("Icon_Console_Pipes", PaintPipeConsoleIcon), PaintIcon("Icon_Console_Lamps", PaintLampConsoleIcon)
            };
            var so = new SerializedObject(machine);
            SerializedProperty idArr = so.FindProperty("iconIds"), iconArr = so.FindProperty("icons");
            idArr.arraySize = ids.Length;
            iconArr.arraySize = icons.Length;
            for (int i = 0; i < ids.Length; i++)
            {
                idArr.GetArrayElementAtIndex(i).stringValue = ids[i];
                iconArr.GetArrayElementAtIndex(i).objectReferenceValue = icons[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            AudioSetup.SetCue(machine, "openSound", SoundId.MiniGameClick);
            AudioSetup.SetCue(machine, "closeSound", SoundId.UiClick);
        }

        private static WorldMiniGameBase BuildFuseConsole(Transform room, Vector2 position, FloorAssets f)
        {
            GameObject root = BuildConsoleShell(room, "Console_Fuses", position, new Vector2(4.4f, 2.6f), "FUSE PANEL", out SpriteRenderer light);
            var game = root.AddComponent<FuseSortMiniGame>();
            Sprite white = GetWhiteSprite();
            Sprite fuse = PaintSprite("Console_Fuse", new IconCanvas(32, 64), PaintFuseCartridge, new Vector2(0.5f, 0.5f), 64f);
            int[] amps = { 5, 10, 15, 20, 25 };
            Color[] bands = { new Color(0.95f, 0.8f, 0.25f), new Color(0.95f, 0.35f, 0.3f), new Color(0.35f, 0.65f, 1f),
                              new Color(0.4f, 0.9f, 0.45f), new Color(0.85f, 0.5f, 1f) };
            const int count = 5;
            var parts = new MiniGamePart[count * 2];
            for (int i = 0; i < count; i++)
            {
                float x = -1.6f + i * 0.8f;
                MiniGamePart socket = CreatePart(root.transform, i, new Vector2(x, 0.45f), new Vector2(0.5f, 0.85f), white,
                    new Color(0.18f, 0.17f, 0.17f), $"Socket_{amps[i]}A");
                socket.GetComponent<CircleCollider2D>().radius = 0.6f;
                AddConsoleText(socket.transform, $"{amps[i]}A", new Vector2(0f, 0.75f), 2.2f, bands[i]);
                parts[i] = socket;

                MiniGamePart cart = CreatePart(root.transform, count + i, new Vector2(x, -0.75f), new Vector2(0.5f, 0.75f), fuse,
                    Color.white, $"Fuse_{amps[i]}A");
                cart.GetComponent<SpriteRenderer>().sortingOrder = 8;
                var bandGo = new GameObject("Band");
                bandGo.transform.SetParent(cart.transform, false);
                bandGo.transform.localScale = new Vector3(0.9f, 0.18f, 1f);
                var band = bandGo.AddComponent<SpriteRenderer>();
                band.sprite = white;
                band.color = bands[i];
                band.sortingOrder = 9;
                parts[count + i] = cart;
            }
            Set(game, "fuseCount", count);
            FinishConsole(root, game, "fuse_panel", light, parts, f);
            return game;
        }

        private static WorldMiniGameBase BuildPipeConsole(Transform room, Vector2 position, FloorAssets f)
        {
            GameObject root = BuildConsoleShell(room, "Console_Pipes", position, new Vector2(3.9f, 3.7f), "PIPE FLOW", out SpriteRenderer light);
            var game = root.AddComponent<PipeFlowMiniGame>();
            Sprite straight = PaintSprite("Console_PipeStraight", new IconCanvas(64, 64), c => PaintPipe(c, false), new Vector2(0.5f, 0.5f), 64f);
            Sprite corner = PaintSprite("Console_PipeCorner", new IconCanvas(64, 64), c => PaintPipe(c, true), new Vector2(0.5f, 0.5f), 64f);
            Sprite white = GetWhiteSprite();
            const float step = 0.74f;
            const int n = 4;
            float mid = (n - 1) * 0.5f;
            var parts = new MiniGamePart[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    int i = y * n + x;
                    MiniGamePart tile = CreatePart(root.transform, i, new Vector2((x - mid) * step, (mid - y) * step - 0.05f),
                        Vector2.one * 0.74f, straight, new Color(0.55f, 0.55f, 0.6f), $"Pipe_{x}{y}");
                    tile.GetComponent<CircleCollider2D>().radius = 0.62f;
                    parts[i] = tile;
                }
            }
            // Inlet (left middle) and one possible outlet per row on the right.
            SpriteRenderer Marker(string name, Vector2 local, Color color)
            {
                var go = new GameObject(name);
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = local;
                go.transform.localScale = new Vector3(0.3f, 0.3f, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = white;
                sr.color = color;
                sr.sortingOrder = 7;
                return sr;
            }
            Marker("Inlet", new Vector2(-(mid + 1f) * step + 0.12f, (mid - n / 2) * step - 0.05f), new Color(0.35f, 0.8f, 1f));
            var outlets = new SpriteRenderer[n];
            for (int y = 0; y < n; y++) outlets[y] = Marker($"Outlet_{y}", new Vector2((mid + 1f) * step - 0.12f, (mid - y) * step - 0.05f), new Color(0.3f, 1f, 0.45f));

            Set(game, "straightSprite", straight);
            Set(game, "cornerSprite", corner);
            Set(game, "size", n);
            SetArray(game, "outlets", outlets);
            FinishConsole(root, game, "pipe_flow", light, parts, f);
            return game;
        }

        private static void AddConsoleText(Transform parent, string text, Vector2 local, float size, Color color)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            // Counter the part's non-uniform scale so the text keeps its shape.
            Vector3 s = parent.localScale;
            go.transform.localScale = new Vector3(1f / Mathf.Max(0.01f, s.x), 1f / Mathf.Max(0.01f, s.y), 1f);
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.rectTransform.sizeDelta = new Vector2(1.2f, 0.5f);
            tmp.sortingOrder = 9;
        }

        private static void PaintFuseCartridge(IconCanvas c)
        {
            c.Box(4, 2, 28, 12, 3, new Color(0.75f, 0.72f, 0.68f));
            c.Box(4, 52, 28, 62, 3, new Color(0.75f, 0.72f, 0.68f));
            c.Box(7, 10, 25, 54, 4, new Color(0.92f, 0.88f, 0.8f));
            c.Box(12, 14, 20, 50, 2, new Color(0.6f, 0.55f, 0.5f, 0.6f));
        }

        /// <summary>Pipe tile at rotation 0: straight = left↔right, corner = top↔right.</summary>
        private static void PaintPipe(IconCanvas c, bool corner)
        {
            var edge = new Color(0.35f, 0.35f, 0.38f);
            c.Box(2, 2, 62, 62, 8, new Color(0.14f, 0.14f, 0.16f));
            if (corner)
            {
                c.Line(32, 32, 64, 32, 22, Color.white);
                c.Line(32, 32, 32, 64, 22, Color.white);
                c.Circle(32, 32, 11, Color.white);
            }
            else
            {
                c.Line(0, 32, 64, 32, 22, Color.white);
            }
            c.Ring(32, 32, 30, 2, edge);
        }

        // =============================================================== door icons

        private static bool HasDoorIcon(MapRoomKind kind) =>
            kind == MapRoomKind.MiniBoss || kind == MapRoomKind.EndBoss || kind == MapRoomKind.Upgrade ||
            kind == MapRoomKind.Weapon || kind == MapRoomKind.Challenge;

        /// <summary>Icon on the outside of a door that leads into a special room.</summary>
        private static void AddDoorIcons(Transform door, MapRoom a, MapRoom b, Vector2 mid)
        {
            void One(MapRoom target, MapRoom from)
            {
                if (!HasDoorIcon(target.Kind)) return;
                Vector2 into = ((Vector2)(target.Cell - from.Cell));
                into.y = -into.y; // map rows grow downward
                Vector2 pos = mid - into.normalized * 1.15f;
                var go = new GameObject($"DoorIcon_{target.Kind}");
                go.transform.SetParent(door, false);
                go.transform.position = pos;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = DoorIconSprite(target.Kind);
                sr.sortingOrder = -35;
                FitSprite(sr, 0.75f, 0.75f);
            }
            One(a, b);
            One(b, a);
        }

        private static Sprite DoorIconSprite(MapRoomKind kind)
        {
            switch (kind)
            {
                case MapRoomKind.MiniBoss: return PaintSprite("DoorIcon_MiniBoss", new IconCanvas(64, 64), c => PaintSkull(c, new Color(0.95f, 0.35f, 0.3f), false), new Vector2(0.5f, 0.5f), 64f);
                case MapRoomKind.EndBoss: return PaintSprite("DoorIcon_EndBoss", new IconCanvas(64, 64), c => PaintSkull(c, new Color(0.8f, 0.08f, 0.12f), true), new Vector2(0.5f, 0.5f), 64f);
                case MapRoomKind.Upgrade: return PaintSprite("DoorIcon_Upgrade", new IconCanvas(64, 64), PaintStarIcon, new Vector2(0.5f, 0.5f), 64f);
                case MapRoomKind.Weapon: return PaintSprite("DoorIcon_Weapon", new IconCanvas(64, 64), PaintSwordIcon, new Vector2(0.5f, 0.5f), 64f);
                default: return PaintSprite("DoorIcon_Challenge", new IconCanvas(64, 64), PaintChallengeIcon, new Vector2(0.5f, 0.5f), 64f);
            }
        }

        private static void IconDisc(IconCanvas c, Color rim)
        {
            c.Circle(32, 32, 30, new Color(0.07f, 0.06f, 0.05f, 0.9f));
            c.Ring(32, 32, 29, 3, rim);
        }

        private static void PaintSkull(IconCanvas c, Color color, bool crown)
        {
            IconDisc(c, color);
            c.Circle(32, 36, 15, color);
            c.Box(24, 16, 40, 28, 3, color);
            c.Circle(26, 37, 4.5f, IconDark);
            c.Circle(38, 37, 4.5f, IconDark);
            c.Line(28, 18, 28, 24, 2, IconDark);
            c.Line(32, 18, 32, 24, 2, IconDark);
            c.Line(36, 18, 36, 24, 2, IconDark);
            if (!crown) return;
            c.Line(20, 50, 24, 58, 3, new Color(1f, 0.8f, 0.3f));
            c.Line(32, 52, 32, 60, 3, new Color(1f, 0.8f, 0.3f));
            c.Line(44, 50, 40, 58, 3, new Color(1f, 0.8f, 0.3f));
        }

        private static void PaintStarIcon(IconCanvas c)
        {
            var gold = new Color(1f, 0.82f, 0.25f);
            IconDisc(c, gold);
            for (int i = 0; i < 5; i++)
            {
                float a = Mathf.PI / 2f + i * Mathf.PI * 2f / 5f;
                c.Line(32, 32, 32 + Mathf.Cos(a) * 18, 32 + Mathf.Sin(a) * 18, 7, gold);
            }
            c.Circle(32, 32, 8, gold);
        }

        private static void PaintSwordIcon(IconCanvas c)
        {
            var blue = new Color(0.4f, 0.85f, 1f);
            IconDisc(c, blue);
            c.Line(22, 22, 44, 44, 6, new Color(0.9f, 0.92f, 0.95f));
            c.Line(18, 30, 30, 18, 4, blue);
            c.Line(14, 14, 22, 22, 4, new Color(0.55f, 0.4f, 0.25f));
        }

        private static void PaintChallengeIcon(IconCanvas c)
        {
            var orange = new Color(1f, 0.5f, 0.15f);
            IconDisc(c, orange);
            c.Box(28, 26, 36, 50, 3, orange);
            c.Circle(32, 17, 4.5f, orange);
        }

        // =============================================================== HUD / menus

        private static Canvas NewOverlayCanvas(Transform parent, string name, int order, bool raycast)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            // Expand: the 1920x1080 layout always fits, whatever the aspect ratio.
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            if (raycast) go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        private static TextMeshProUGUI LocText(Transform parent, string name, string key, string fallback, float size, Color color)
        {
            TextMeshProUGUI t = CreateUiText(parent, name, fallback, size, color);
            Localize(t, key);
            return t;
        }

        /// <summary>Floor clock, item toast, pause menu and run summary for a gameplay scene.</summary>
        private static void BuildPolishUi(Transform ui, Assets a, bool withSummary)
        {
            Sprite uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            var amber = new Color(1f, 0.8f, 0.45f);
            var panelColor = new Color(0.06f, 0.05f, 0.05f, 0.78f);

            // ---------------- HUD canvas: clock + toast
            Canvas hud = NewOverlayCanvas(ui, "Polish_HUD_Canvas", 4, false);


            // Floor clock (top-right)
            Image clock = CreateImage(hud.transform, "FloorTimer", uiSprite, panelColor, false);
            Anchor(clock.rectTransform, new Vector2(1f, 1f), new Vector2(-24f, -24f), new Vector2(250f, 104f));
            TextMeshProUGUI clockTitle = LocText(clock.transform, "Title", "ui.timer", "TIME", 22f, amber);
            Anchor(clockTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(210f, 28f));
            TextMeshProUGUI clockTime = CreateUiText(clock.transform, "Time", "00:00", 44f, new Color(0.95f, 0.9f, 0.82f));
            Anchor(clockTime.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(210f, 54f));
            var timer = clock.gameObject.AddComponent<FloorTimerHUD>();
            Set(timer, "timeText", clockTime);
            Set(timer, "playerDied", a.PlayerDied);
            Set(timer, "reachedElevator", a.ReachedElevator);

            // Item toast (above the health bar)
            Image toast = CreateImage(hud.transform, "Item_Toast", uiSprite, new Color(0.05f, 0.045f, 0.04f, 0.88f), false);
            Anchor(toast.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 110f), new Vector2(700f, 104f)); // clear of the health bar
            toast.gameObject.AddComponent<CanvasGroup>();
            Image toastIcon = CreateImage(toast.transform, "Icon", null, Color.white, false);
            toastIcon.type = Image.Type.Simple;
            RectTransform tirt = toastIcon.rectTransform;
            tirt.anchorMin = tirt.anchorMax = tirt.pivot = new Vector2(0f, 0.5f);
            tirt.anchoredPosition = new Vector2(16f, 0f);
            tirt.sizeDelta = new Vector2(76f, 76f);
            TextMeshProUGUI toastTitle = CreateUiText(toast.transform, "Title", "Item", 30f, amber);
            toastTitle.alignment = TextAlignmentOptions.Left;
            toastTitle.fontStyle = FontStyles.Bold;
            RectTransform ttrt = toastTitle.rectTransform;
            ttrt.anchorMin = ttrt.anchorMax = ttrt.pivot = new Vector2(0f, 1f);
            ttrt.anchoredPosition = new Vector2(108f, -10f);
            ttrt.sizeDelta = new Vector2(570f, 38f);
            TextMeshProUGUI toastDesc = CreateUiText(toast.transform, "Description", "", 21f, new Color(0.9f, 0.88f, 0.84f));
            FontSetup.UseBody(toastDesc);
            toastDesc.alignment = TextAlignmentOptions.TopLeft;
            RectTransform tdrt = toastDesc.rectTransform;
            tdrt.anchorMin = tdrt.anchorMax = tdrt.pivot = new Vector2(0f, 1f);
            tdrt.anchoredPosition = new Vector2(108f, -48f);
            tdrt.sizeDelta = new Vector2(570f, 50f);
            var toastHud = toast.gameObject.AddComponent<ItemToastHUD>();
            Set(toastHud, "itemCollected", a.ItemCollected);
            Set(toastHud, "synergyActivated", SynergyChannel);
            Set(toastHud, "icon", toastIcon);
            Set(toastHud, "title", toastTitle);
            Set(toastHud, "description", toastDesc);
            AudioSetup.SetCue(toastHud, "pickupSound", SoundId.ItemPickup);

            BuildPuzzleGuide(hud.transform);

            BuildPauseMenu(ui, a, uiSprite, amber);
            if (withSummary) BuildRunSummary(ui, a, uiSprite, amber);
        }

        /// <summary>Mini-game rules card on the right edge, in the interact prompt's look (dark card, bulb frame).</summary>
        internal static PuzzleGuideHUD BuildPuzzleGuide(Transform hud)
        {
            var amber = new Color(1f, 0.8f, 0.45f);
            Sprite uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            Image card = CreateImage(hud, "Puzzle_Guide", uiSprite, new Color(0.07f, 0.06f, 0.05f, 0.94f), false);
            card.type = Image.Type.Sliced;
            Anchor(card.rectTransform, new Vector2(1f, 0.5f), new Vector2(-34f, 90f), new Vector2(460f, 330f));
            card.gameObject.AddComponent<CanvasGroup>();
            Sprite frame = LoadUiSprite("UI_Frame", new Vector4(100, 100, 100, 100));
            if (frame != null) AddSkinOverlay(card.rectTransform, frame, 2.6f, new Vector2(10f, 10f));

            TextMeshProUGUI title = CreateUiText(card.transform, "Title", "MINI-GAME", 30f, amber);
            title.fontStyle = FontStyles.Bold;
            title.alignment = TextAlignmentOptions.Top;
            title.enableAutoSizing = true; title.fontSizeMin = 18f; title.fontSizeMax = 30f;
            RectTransform trt = title.rectTransform;
            trt.anchorMin = new Vector2(0f, 1f); trt.anchorMax = new Vector2(1f, 1f); trt.pivot = new Vector2(0.5f, 1f);
            trt.anchoredPosition = new Vector2(0f, -22f);
            trt.sizeDelta = new Vector2(-48f, 40f);

            TextMeshProUGUI body = CreateUiText(card.transform, "Body", "", 22f, new Color(0.92f, 0.89f, 0.84f));
            var bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/Art/Fonts/Alegreya SDF.asset");
            if (bodyFont != null) body.font = bodyFont; else FontSetup.UseBody(body);
            body.textWrappingMode = TextWrappingModes.Normal;
            body.overflowMode = TextOverflowModes.Truncate;
            body.richText = true;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            body.alignment = TextAlignmentOptions.TopLeft;
            body.enableAutoSizing = true;
            body.fontSizeMin = 15f;
            body.fontSizeMax = 22f;
            RectTransform brt = body.rectTransform;
            brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one; brt.pivot = new Vector2(0.5f, 0.5f);
            brt.offsetMin = new Vector2(28f, 22f);
            brt.offsetMax = new Vector2(-28f, -70f);

            var guide = card.gameObject.AddComponent<PuzzleGuideHUD>();
            Set(guide, "title", title);
            Set(guide, "body", body);
            return guide;
        }

        private static void BuildPauseMenu(Transform ui, Assets a, Sprite uiSprite, Color amber, bool elevatorButton = true)
        {
            Canvas canvas = NewOverlayCanvas(ui, "Pause_Canvas", 80, true);
            var rootGo = new GameObject("PauseMenu", typeof(RectTransform));
            rootGo.transform.SetParent(canvas.transform, false);
            Stretch((RectTransform)rootGo.transform, 0f);
            rootGo.AddComponent<CanvasGroup>();
            Image dim = rootGo.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.72f);

            Image card = CreateImage(rootGo.transform, "Card", uiSprite, new Color(0.08f, 0.07f, 0.06f, 0.96f), false);
            Anchor(card.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 760f));
            TextMeshProUGUI title = LocText(card.transform, "Title", "ui.pause.title", "PAUSED", 52f, amber);
            title.fontStyle = FontStyles.Bold;
            Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(500f, 70f));

            // Text-only buttons, as on the main menu board: no plate, the label grows and warms on hover.
            Button MakeButton(Transform parent, string name, string key, string fallback, float y)
            {
                Button b = CreateUiButton(parent, name, fallback, uiSprite, new Color(0.22f, 0.18f, 0.14f));
                Anchor((RectTransform)b.transform, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(380f, 88f));
                var plate = b.GetComponent<Image>();
                plate.sprite = null;
                plate.color = new Color(1f, 1f, 1f, 0f); // still catches the pointer
                b.transition = Selectable.Transition.None;
                TextMeshProUGUI label = b.GetComponentInChildren<TextMeshProUGUI>();
                label.fontSize = 40f;
                label.color = new Color(0.93f, 0.85f, 0.66f);
                Localize(label, key);
                Set(b.gameObject.AddComponent<TextButtonJuice>(), "label", label);
                return b;
            }

            // Main page
            var mainPage = new GameObject("Main", typeof(RectTransform));
            mainPage.transform.SetParent(card.transform, false);
            Stretch((RectTransform)mainPage.transform, 0f);
            float y = -130f;
            const float step = 100f;
            Button resume = MakeButton(mainPage.transform, "Resume", "ui.pause.resume", "RESUME", y);
            Button guide = MakeButton(mainPage.transform, "Guide", "ui.pause.guide", "GUIDE", y -= step);
            Button elevator = null;
            if (elevatorButton) elevator = MakeButton(mainPage.transform, "Elevator", "ui.pause.elevator", "BACK TO ELEVATOR", y -= step);
            Button settings = MakeButton(mainPage.transform, "Settings", "ui.pause.settings", "SETTINGS", y -= step);
            Button menu = MakeButton(mainPage.transform, "MainMenu", "ui.pause.menu", "MAIN MENU", y -= step);
            TextMeshProUGUI hint = LocText(mainPage.transform, "Hint", "ui.pause.hint", "Esc: resume  ·  Tab: map", 22f, new Color(0.7f, 0.66f, 0.6f));
            Anchor(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(500f, 34f));

            // Settings page
            var settingsPage = new GameObject("Settings", typeof(RectTransform));
            settingsPage.transform.SetParent(card.transform, false);
            Stretch((RectTransform)settingsPage.transform, 0f);
            Slider MakeSlider(string name, string key, string fallback, float y)
            {
                TextMeshProUGUI label = LocText(settingsPage.transform, name + "_Label", key, fallback, 26f, new Color(0.92f, 0.9f, 0.86f));
                label.alignment = TextAlignmentOptions.Left;
                Anchor(label.rectTransform, new Vector2(0.5f, 1f), new Vector2(-90f, y), new Vector2(300f, 40f));
                return CreateSlider(settingsPage.transform, name, uiSprite, amber, new Vector2(0.5f, 1f), new Vector2(120f, y), new Vector2(230f, 26f));
            }
            Slider master = MakeSlider("Master", "ui.pause.master", "Master", -140f);
            Slider music = MakeSlider("Music", "ui.pause.music", "Music / Ambience", -200f);
            Slider sfx = MakeSlider("Sfx", "ui.pause.sfx", "Effects", -260f);
            TextMeshProUGUI langTitle = LocText(settingsPage.transform, "Language_Label", "ui.pause.language", "Language", 26f, new Color(0.92f, 0.9f, 0.86f));
            langTitle.alignment = TextAlignmentOptions.Left;
            Anchor(langTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(-90f, -330f), new Vector2(300f, 40f));
            Button language = CreateUiButton(settingsPage.transform, "Language", "TÜRKÇE", uiSprite, new Color(0.22f, 0.18f, 0.14f));
            Anchor((RectTransform)language.transform, new Vector2(0.5f, 1f), new Vector2(120f, -330f), new Vector2(230f, 52f));
            TextMeshProUGUI languageLabel = language.GetComponentInChildren<TextMeshProUGUI>();
            languageLabel.color = amber;
            Button back = MakeButton(settingsPage.transform, "Back", "ui.pause.back", "BACK", -430f);
            settingsPage.SetActive(false);

            var pause = rootGo.AddComponent<PauseMenu>();
            Set(pause, "input", a.InputReader);
            Set(pause, "mainPage", mainPage);
            Set(pause, "settingsPage", settingsPage);
            Set(pause, "resumeButton", resume);
            Set(pause, "settingsButton", settings);
            Set(pause, "menuButton", menu);
            Set(pause, "masterSlider", master);
            Set(pause, "musicSlider", music);
            Set(pause, "plate", card.rectTransform);
            Set(pause, "sfxSlider", sfx);
            Set(pause, "languageButton", language);
            Set(pause, "languageLabel", languageLabel);
            Set(pause, "backButton", back);
            Set(pause, "homeRequested", a.HomeRequested);
            Set(pause, "elevatorRequested", a.ElevatorRequested);
            Set(pause, "options", BuildOptionsPanel(canvas.transform, a, uiSprite));
            if (elevator != null) Set(pause, "elevatorButton", elevator);

            // GUIDE: the field manual (same as the main menu's) opens over the paused game.
            var manual = BuildArchivePanel(canvas.transform,
                Load<Elevator.Menu.Compendium.CompendiumDatabaseSO>(DataCompendium + "/CompendiumDatabase.asset"), uiSprite,
                AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"));
            var bridge = rootGo.AddComponent<Elevator.Menu.Compendium.PauseGuide>();
            Set(bridge, "pause", pause);
            Set(bridge, "guideButton", guide);
            Set(bridge, "compendium", manual);
            AudioSetup.SetCue(pause, "openSound", SoundId.UiPause);
            AudioSetup.SetCue(pause, "clickSound", SoundId.UiClick);
        }

        private static Slider CreateSlider(Transform parent, string name, Sprite uiSprite, Color fillColor, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Anchor((RectTransform)go.transform, anchor, pos, size);
            Image bg = CreateImage(go.transform, "Background", uiSprite, new Color(0.18f, 0.15f, 0.13f), false);
            Stretch(bg.rectTransform, 0f);
            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(go.transform, false);
            Stretch((RectTransform)fillArea.transform, 3f);
            Image fill = CreateImage(fillArea.transform, "Fill", uiSprite, fillColor, false);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(0f, 1f);
            fill.rectTransform.sizeDelta = Vector2.zero;
            var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(go.transform, false);
            Stretch((RectTransform)handleArea.transform, 0f);
            Image handle = CreateImage(handleArea.transform, "Handle", GetCircleSprite(), Color.white, false);
            handle.type = Image.Type.Simple;
            handle.raycastTarget = true;
            handle.rectTransform.sizeDelta = new Vector2(30f, 0f);
            handle.rectTransform.anchorMin = new Vector2(0f, 0f);
            handle.rectTransform.anchorMax = new Vector2(0f, 1f);
            var slider = go.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            bg.raycastTarget = true;
            return slider;
        }

        private static void BuildRunSummary(Transform ui, Assets a, Sprite uiSprite, Color amber)
        {
            Canvas canvas = NewOverlayCanvas(ui, "Summary_Canvas", 90, true);
            var rootGo = new GameObject("RunSummary", typeof(RectTransform));
            rootGo.transform.SetParent(canvas.transform, false);
            Stretch((RectTransform)rootGo.transform, 0f);
            rootGo.AddComponent<CanvasGroup>();
            Image dim = rootGo.AddComponent<Image>();
            dim.color = new Color(0.16f, 0.015f, 0.015f, 0.93f);
            Image glow = CreateImage(rootGo.transform, "BloodGlow", GetSoftDiscSprite(), new Color(0.75f, 0.05f, 0.04f, 0.45f), false);
            Anchor(glow.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 80f), new Vector2(2200f, 900f));
            glow.raycastTarget = false;

            Color red = new Color(0.95f, 0.22f, 0.18f);
            Color text = new Color(0.92f, 0.86f, 0.8f);
            Color muted = new Color(0.72f, 0.62f, 0.58f);
            Color cardColor = new Color(0.09f, 0.03f, 0.03f, 0.92f);

            // ---- header
            Image ornament = CreateImage(rootGo.transform, "HeaderOrnament", uiSprite, new Color(0.3f, 0.04f, 0.04f, 0.95f), false);
            ornament.type = Image.Type.Sliced;
            Anchor(ornament.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(980f, 110f));
            ornament.raycastTarget = false;
            Sprite banner = LoadArtSprite("UI/Death_Banner", 1f, new Vector2(0.5f, 0.5f));
            if (banner != null)
            {
                ornament.sprite = banner;
                ornament.type = Image.Type.Simple;
                ornament.color = Color.white;
                ornament.preserveAspect = true;
                ornament.rectTransform.sizeDelta = new Vector2(1300f, 190f);
                ornament.rectTransform.anchoredPosition = new Vector2(0f, -10f);
            }
            TextMeshProUGUI title = CreateUiText(rootGo.transform, "Title", "DEFEAT", 80f, new Color(1f, 0.9f, 0.85f));
            title.fontStyle = FontStyles.Bold;
            title.characterSpacing = 18f;
            title.outlineWidth = 0.2f;
            title.outlineColor = new Color32(70, 5, 5, 255);
            Anchor(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -55f), new Vector2(900f, 100f));
            title.gameObject.AddComponent<ContentSizeFitter>().enabled = false;

            RectTransform Card(string name, Vector2 pos, Vector2 size)
            {
                Image img = CreateImage(rootGo.transform, name, uiSprite, cardColor, false);
                img.type = Image.Type.Sliced;
                img.raycastTarget = false;
                Anchor(img.rectTransform, new Vector2(0.5f, 0.5f), pos, size);
                return img.rectTransform;
            }

            // ---- nemesis (left)
            RectTransform nem = Card("Nemesis", new Vector2(-620f, -40f), new Vector2(420f, 600f));
            TextMeshProUGUI nemHead = LocText(nem, "Head", "ui.summary.nemesis", "NEMESIS", 32f, red);
            nemHead.fontStyle = FontStyles.Bold;
            nemHead.characterSpacing = 10f;
            Anchor(nemHead.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(380f, 46f));
            Image portraitBg = CreateImage(nem, "PortraitBg", GetSoftDiscSprite(), new Color(0.6f, 0.08f, 0.06f, 0.55f), false);
            Anchor(portraitBg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(340f, 340f));
            Image portrait = CreateImage(nem, "Portrait", null, Color.white, false);
            Anchor(portrait.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(280f, 280f));
            portrait.raycastTarget = false;
            TextMeshProUGUI nemName = CreateUiText(nem, "Name", "", 34f, text);
            nemName.fontStyle = FontStyles.Bold;
            nemName.textWrappingMode = TextWrappingModes.Normal;
            Anchor(nemName.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 110f), new Vector2(380f, 80f));
            TextMeshProUGUI nemDmg = CreateUiText(nem, "Damage", "", 26f, muted);
            FontSetup.UseBody(nemDmg);
            Anchor(nemDmg.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(380f, 44f));

            // ---- run (centre)
            RectTransform run = Card("Run", new Vector2(0f, -40f), new Vector2(700f, 640f));
            TextMeshProUGUI runName = CreateUiText(run, "RunName", "", 30f, amber);
            runName.fontStyle = FontStyles.Bold;
            Anchor(runName.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(640f, 46f));
            Image runRule = CreateImage(run, "Rule", null, new Color(0.7f, 0.2f, 0.15f, 0.7f), false);
            Anchor(runRule.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(600f, 3f));
            Sprite white = GetWhiteSprite();
            RunSummaryPanel.StatRow Row(string name, float y, bool withBar)
            {
                var go = new GameObject(name, typeof(RectTransform));
                go.transform.SetParent(run, false);
                Anchor((RectTransform)go.transform, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(600f, 70f));
                Image strip = go.AddComponent<Image>();
                strip.color = new Color(0.2f, 0.05f, 0.04f, 0.6f);
                strip.raycastTarget = false;
                TextMeshProUGUI l = CreateUiText(go.transform, "Label", "", 28f, text);
                FontSetup.UseBody(l);
                l.alignment = TextAlignmentOptions.MidlineLeft;
                Anchor(l.rectTransform, new Vector2(0f, 0.5f), new Vector2(20f, withBar ? 10f : 0f), new Vector2(360f, 44f));
                l.rectTransform.pivot = new Vector2(0f, 0.5f);
                TextMeshProUGUI v = CreateUiText(go.transform, "Value", "", 34f, Color.white);
                v.fontStyle = FontStyles.Bold;
                v.alignment = TextAlignmentOptions.MidlineRight;
                Anchor(v.rectTransform, new Vector2(1f, 0.5f), new Vector2(-20f, 0f), new Vector2(220f, 50f));
                v.rectTransform.pivot = new Vector2(1f, 0.5f);
                Image tagImg = CreateImage(go.transform, "Record", uiSprite, new Color(0.85f, 0.65f, 0.2f), false);
                tagImg.type = Image.Type.Sliced;
                Anchor(tagImg.rectTransform, new Vector2(1f, 0f), new Vector2(-14f, -14f), new Vector2(170f, 30f));
                tagImg.rectTransform.pivot = new Vector2(1f, 0f);
                TextMeshProUGUI tagText = LocText(tagImg.transform, "Text", "ui.summary.record", "New record!", 18f, new Color(0.2f, 0.08f, 0.02f));
                tagText.fontStyle = FontStyles.Bold;
                Stretch(tagText.rectTransform, 2f);
                tagImg.gameObject.SetActive(false);
                Image barFill = null;
                if (withBar)
                {
                    Image barBg = CreateImage(go.transform, "BarBg", white, new Color(0.05f, 0.01f, 0.01f), false);
                    Anchor(barBg.rectTransform, new Vector2(0f, 0f), new Vector2(20f, 10f), new Vector2(330f, 8f));
                    barBg.rectTransform.pivot = new Vector2(0f, 0f);
                    barFill = CreateImage(barBg.transform, "Fill", white, red, true);
                    barFill.type = Image.Type.Filled;
                    barFill.fillMethod = Image.FillMethod.Horizontal;
                    barFill.fillAmount = 0f;
                    Stretch(barFill.rectTransform, 0f);
                }
                return new RunSummaryPanel.StatRow { Root = (RectTransform)go.transform, Label = l, Value = v, RecordTag = tagImg.gameObject, Bar = barFill };
            }
            var progress = Row("Progress", -110f, true);
            var time = Row("Time", -196f, false);
            var kills = Row("Kills", -282f, false);
            TextMeshProUGUI dots = CreateUiText(run, "Dots", "•   •   •", 26f, new Color(0.7f, 0.25f, 0.2f));
            Anchor(dots.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -450f), new Vector2(300f, 36f));
            TextMeshProUGUI itemsTitle = LocText(run, "ItemsTitle", "ui.summary.items", "ITEMS COLLECTED", 22f, muted);
            Anchor(itemsTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -490f), new Vector2(600f, 34f));
            var row = new GameObject("Items", typeof(RectTransform));
            row.transform.SetParent(run, false);
            Anchor((RectTransform)row.transform, new Vector2(0.5f, 1f), new Vector2(0f, -540f), new Vector2(640f, 56f));
            var layout = row.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 10f;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;

            // ---- details (right)
            RectTransform det = Card("Details", new Vector2(620f, -40f), new Vector2(420f, 600f));
            TextMeshProUGUI detHead = LocText(det, "Head", "ui.summary.details", "DETAILS", 26f, muted);
            detHead.characterSpacing = 8f;
            Anchor(detHead.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(380f, 40f));
            TextMeshProUGUI labels = CreateUiText(det, "Labels", "", 23f, muted);
            FontSetup.UseBody(labels);
            labels.alignment = TextAlignmentOptions.TopLeft;
            labels.lineSpacing = 32f;
            Anchor(labels.rectTransform, new Vector2(0f, 1f), new Vector2(26f, -90f), new Vector2(260f, 480f));
            labels.rectTransform.pivot = new Vector2(0f, 1f);
            TextMeshProUGUI values = CreateUiText(det, "Values", "", 23f, text);
            FontSetup.UseBody(values); // same font as the labels, or the rows drift apart (different line heights)
            values.alignment = TextAlignmentOptions.TopRight;
            values.fontStyle = FontStyles.Bold;
            values.lineSpacing = 32f;
            Anchor(values.rectTransform, new Vector2(1f, 1f), new Vector2(-26f, -90f), new Vector2(160f, 480f));
            values.rectTransform.pivot = new Vector2(1f, 1f);
            foreach (TextMeshProUGUI t in new[] { labels, values, nemName }) t.gameObject.AddComponent<ContentSizeFitter>().enabled = false;

            // ---- next
            Button cont = CreateUiButton(rootGo.transform, "Continue", "NEXT", uiSprite, new Color(0.35f, 0.06f, 0.05f));
            Anchor((RectTransform)cont.transform, new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(360f, 70f));
            TextMeshProUGUI contLabel = cont.GetComponentInChildren<TextMeshProUGUI>();
            contLabel.fontSize = 30f;
            contLabel.color = new Color(1f, 0.85f, 0.75f);
            Localize(contLabel, "ui.summary.next");

            var panel = rootGo.AddComponent<RunSummaryPanel>();
            Set(panel, "summaryChannel", a.RunSummary);
            Set(panel, "continueChannel", a.RunEndContinue);
            Set(panel, "itemDatabase", a.ItemDatabase);
            Set(panel, "musicChannel", AudioSetup.AmbienceChannel);
            Set(panel, "title", title);
            Set(panel, "runName", runName);
            Set(panel, "headerOrnament", ornament.rectTransform);
            Set(panel, "nemesisCard", nem);
            Set(panel, "nemesisPortrait", portrait);
            Set(panel, "nemesisName", nemName);
            Set(panel, "nemesisDamage", nemDmg);
            Set(panel, "centerCard", run);
            Set(panel, "itemRow", (RectTransform)row.transform);
            Set(panel, "detailCard", det);
            Set(panel, "detailLabels", labels);
            Set(panel, "detailValues", values);
            Set(panel, "continueButton", cont);
            AudioSetup.SetCue(panel, "stampSound", SoundId.Stamp);
            AudioSetup.SetCue(panel, "tickSound", SoundId.UiHover);
            var so = new SerializedObject(panel);
            void SetRow(string field, RunSummaryPanel.StatRow r)
            {
                SerializedProperty p = so.FindProperty(field);
                p.FindPropertyRelative("Root").objectReferenceValue = r.Root;
                p.FindPropertyRelative("Label").objectReferenceValue = r.Label;
                p.FindPropertyRelative("Value").objectReferenceValue = r.Value;
                p.FindPropertyRelative("RecordTag").objectReferenceValue = r.RecordTag;
                p.FindPropertyRelative("Bar").objectReferenceValue = r.Bar;
            }
            SetRow("progressRow", progress);
            SetRow("timeRow", time);
            SetRow("killsRow", kills);
            var defs = new List<Elevator.Enemies.EnemyDefinitionSO>();
            foreach (string guid in AssetDatabase.FindAssets("t:EnemyDefinitionSO"))
            {
                var d = AssetDatabase.LoadAssetAtPath<Elevator.Enemies.EnemyDefinitionSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (d != null && d.Sprite != null) defs.Add(d);
            }
            SerializedProperty arr = so.FindProperty("portraits");
            arr.arraySize = defs.Count;
            for (int i = 0; i < defs.Count; i++)
            {
                arr.GetArrayElementAtIndex(i).FindPropertyRelative("Id").stringValue = defs[i].Id;
                arr.GetArrayElementAtIndex(i).FindPropertyRelative("Sprite").objectReferenceValue = defs[i].Sprite;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // =============================================================== shared wiring helpers

        private static void AddRoomClearFeedback(RoomController room)
        {
            var ringGo = new GameObject("ClearRing");
            ringGo.transform.SetParent(room.transform, false);
            var ring = ringGo.AddComponent<SpriteRenderer>();
            ring.sprite = GetRingSprite();
            ring.sortingOrder = -30;
            ring.enabled = false;
            var fb = room.gameObject.AddComponent<RoomClearFeedback>();
            Set(fb, "ring", ring);
            AudioSetup.SetCue(fb, "clearSound", SoundId.RoomClear);
            AddRoomLamp(room);
        }

        /// <summary>Escape dust under the scene camera + rumble shake.</summary>
        private static void WireEscapeAtmosphere(EscapeController escape, Transform cameraTransform, Assets a)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(VfxEscapeDustPath);
            if (prefab != null && cameraTransform != null)
            {
                var dust = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                dust.transform.SetParent(cameraTransform, false);
                dust.SetActive(false);
                Set(escape, "escapeVfx", dust);
            }
            Set(escape, "cameraShake", a.CameraShake);
        }
    }
}
