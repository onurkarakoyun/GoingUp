using System.Collections.Generic;
using System.IO;
using Elevator.Combat;
using Elevator.Core.Audio;
using Elevator.Core.Map;
using Elevator.Enemies;
using Elevator.Items;
using Elevator.Rooms;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static Elevator.EditorTools.FoundationSetup;

namespace Elevator.EditorTools
{
    /// <summary>
    /// Floor 1 with hand-painted rooms (Art/Rooms/Puzzle, layers on a shared canvas + manifest.json).
    /// Every room is framed whole by the camera and rooms sit far apart, so a neighbour never shows:
    /// a doorway leads into a portal that cuts to the paired doorway of the next room.
    /// Bedroom, chess and cup rooms are puzzles; the other rooms are temporary Gemini rooms with
    /// arenas. No consoles, no vending machines.
    /// </summary>
    public static partial class ProjectSetup
    {
        private const string PuzzleArt = Root + "/Art/Rooms/Puzzle";
        /// <summary>Full-resolution canvas pixels per world unit (the PNGs are stored at half size).</summary>
        private const float CanvasPxPerUnit = 150f;
        private const float ArtStoredScale = 0.5f;
        private static readonly Vector2 PaintedStride = new Vector2(40f, 34f);

        private sealed class PaintedRoomDef
        {
            public string[] Layers;
            public Vector2Int Canvas;
            /// <summary>Walkable floor in canvas pixels (y down).</summary>
            public RectInt Floor;
            /// <summary>Doorway position along its wall, canvas pixels (y for West/East, x for North/South).</summary>
            public Dictionary<Side, int> Doors;
            /// <summary>Draw ring arches over the doorways (the Gemini rooms have none painted).</summary>
            public bool Arches;
            /// <summary>How far past the wall the doorway light sits (world units), per side; default 1.1.</summary>
            public Dictionary<Side, float> GlowOut;
        }

        private static readonly Dictionary<string, PaintedRoomDef> PaintedRooms = new Dictionary<string, PaintedRoomDef>
        {
            ["bedroom"] = new PaintedRoomDef
            {
                Layers = new[] { "Bedroom/Bedroom_base", "Bedroom/Bedroom_doors_and_objects" },
                Canvas = new Vector2Int(2971, 2703),
                Floor = new RectInt(440, 882, 2056, 1168),
                Doors = new Dictionary<Side, int> { [Side.West] = 1396, [Side.East] = 1352, [Side.South] = 1396 }
            },
            ["chess"] = new PaintedRoomDef
            {
                Layers = new[] { "Chess/Chessroom_base", "Chess/Doors" },
                Canvas = new Vector2Int(2971, 2703),
                Floor = new RectInt(446, 1159, 2050, 1188),
                Doors = new Dictionary<Side, int> { [Side.West] = 1720, [Side.East] = 1720 } // row 2: the entry cushions
            },
            ["cup"] = new PaintedRoomDef
            {
                Layers = new[] { "Cup/Cuproom_base", "Cup/Cuproom_doors" },
                Canvas = new Vector2Int(2971, 2703),
                Floor = new RectInt(425, 945, 2065, 1170),
                Doors = new Dictionary<Side, int> { [Side.West] = 1441, [Side.North] = 1426, [Side.South] = 1411 }
            },
            ["abandoned"] = new PaintedRoomDef
            {
                Layers = new[] { "Abandoned/Abandoned_base", "Abandoned/Abandoned_door" },
                Canvas = new Vector2Int(3138, 2703),
                // The tear in the lower-left corner is the way down to the secret room: BuildAbandoned
                // moves the south doorway, its light and portal into the tear (MoveDoorIntoTear).
                Floor = new RectInt(700, 980, 2020, 1380),
                Doors = new Dictionary<Side, int> { [Side.North] = 1553, [Side.South] = 760 }
            },
            // Floor 1 end boss (Madam Velour sits in the gap between the fur clumps at the top).
            // BossRoom.PNG was painted on a taller canvas; the art was cut to the usual 2971x2703 window.
            // The north doorway sits right under her head: the way to the secret room, shut until she
            // falls (then her head slides up and light seeps out from under it).
            ["boss"] = new PaintedRoomDef
            {
                Layers = new[] { "Boss/BossRoom_base" },
                Canvas = new Vector2Int(2971, 2703),
                Floor = new RectInt(440, 1030, 2050, 1320),
                Doors = new Dictionary<Side, int> { [Side.West] = 1690, [Side.South] = 1445, [Side.North] = 1440 },
                GlowOut = new Dictionary<Side, float> { [Side.North] = 0.6f }
            },
            // The secret room behind the boss: a nest of fur, entered from below.
            ["fur"] = new PaintedRoomDef
            {
                Layers = new[] { "Boss/FurRoom" },
                Canvas = new Vector2Int(2971, 2703),
                Floor = new RectInt(660, 880, 1830, 1100),
                Doors = new Dictionary<Side, int> { [Side.South] = 1485 }
            },
            ["elevator"] = new PaintedRoomDef
            {
                // Elevator_v2: the cleaned-up cabin (clean rug, game palette). The original
                // "Generic/Elevator" is kept: put it back here to return to the old look.
                Layers = new[] { "Generic/Elevator_v2" },
                Canvas = new Vector2Int(2971, 2665),
                Floor = new RectInt(628, 805, 1713, 1222),
                Doors = new Dictionary<Side, int> { [Side.East] = 1352 } // the open lattice gate
            },
            // The painted default room (red striped walls); both variants use it for now.
            ["generic_a"] = GenericRoom("Generic/Room_red"),
            ["generic_b"] = GenericRoom("Generic/Room_red"),
        };

        private static PaintedRoomDef GenericRoom(string layer)
        {
            var floor = new RectInt(365, 673, 2196, 1258);
            return new PaintedRoomDef
            {
                Layers = new[] { layer },
                Canvas = new Vector2Int(2971, 2207),
                Floor = floor,
                Doors = new Dictionary<Side, int>
                {
                    [Side.West] = floor.y + floor.height / 2, [Side.East] = floor.y + floor.height / 2,
                    [Side.North] = floor.x + floor.width / 2, [Side.South] = floor.x + floor.width / 2
                },
                Arches = true
            };
        }

        // ------------------------------------------------------------------ art helpers

        private static Dictionary<string, RectInt> _manifest;

        private static RectInt ManifestBox(string key)
        {
            if (_manifest == null)
            {
                _manifest = new Dictionary<string, RectInt>();
                var json = JsonUtility.FromJson<ManifestWrapper>("{\"Entries\":" + ManifestToArray(File.ReadAllText($"{PuzzleArt}/manifest.json")) + "}");
                foreach (ManifestEntry e in json.Entries) _manifest[e.key] = new RectInt(e.bbox[0], e.bbox[1], e.bbox[2] - e.bbox[0], e.bbox[3] - e.bbox[1]);
            }
            return _manifest.TryGetValue(key, out RectInt r) ? r : default;
        }

        [System.Serializable] private sealed class ManifestEntry { public string key; public int[] bbox; }
        [System.Serializable] private sealed class ManifestWrapper { public ManifestEntry[] Entries; }

        // manifest.json is {"key": {"canvas": [...], "bbox": [...]}, ...}; JsonUtility needs an array.
        private static string ManifestToArray(string json)
        {
            var sb = new System.Text.StringBuilder("[");
            var re = new System.Text.RegularExpressions.Regex("\"([^\"]+)\"\\s*:\\s*\\{[^}]*?\"bbox\"\\s*:\\s*\\[([^\\]]*)\\]");
            bool first = true;
            foreach (System.Text.RegularExpressions.Match m in re.Matches(json))
            {
                if (!first) sb.Append(',');
                first = false;
                sb.Append("{\"key\":\"").Append(m.Groups[1].Value).Append("\",\"bbox\":[").Append(m.Groups[2].Value).Append("]}");
            }
            return sb.Append(']').ToString();
        }

        /// <summary>
        /// Loads a puzzle-art sprite. <paramref name="canvasPivot"/>: pivot on the centre of the original
        /// canvas, so frames cut from the same canvas (pillow hops, star burst, lamp on/off) stay aligned.
        /// </summary>
        private static Sprite PuzzleSprite(string key, bool canvasPivot = false, int canvasW = 2971, int canvasH = 2703, Vector2? customPivot = null)
        {
            string path = $"{PuzzleArt}/{key}.png";
            if (!File.Exists(path)) return null;
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            float ppu = CanvasPxPerUnit * ArtStoredScale;
            Vector2 pivot = new Vector2(0.5f, 0.5f);
            if (canvasPivot)
            {
                RectInt box = ManifestBox(key);
                pivot = new Vector2((canvasW * 0.5f - box.xMin) / box.width, 1f - (canvasH * 0.5f - box.yMin) / box.height);
            }
            if (customPivot.HasValue) pivot = customPivot.Value;
            if (imp.textureType != TextureImporterType.Sprite || !Mathf.Approximately(imp.spritePixelsPerUnit, ppu)
                || imp.maxTextureSize < 2048 || (imp.spritePivot - pivot).sqrMagnitude > 0.0001f)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = ppu;
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = false;
                imp.filterMode = FilterMode.Bilinear;
                imp.maxTextureSize = 2048;
                imp.textureCompression = TextureImporterCompression.CompressedHQ;
                var st = new TextureImporterSettings();
                imp.ReadTextureSettings(st);
                st.spriteAlignment = (int)SpriteAlignment.Custom;
                st.spritePivot = pivot;
                imp.SetTextureSettings(st);
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>
        /// Canvas-aligned prop: its first sprite's painted centre lands on <paramref name="position"/>,
        /// scaled by <paramref name="scale"/> (the props were painted large, alone on the canvas).
        /// </summary>
        private static SpriteRenderer AlignedProp(Transform parent, string name, string key, Vector2 position, float scale, int order)
        {
            Sprite sprite = PuzzleSprite(key, canvasPivot: true);
            RectInt box = ManifestBox(key);
            var offset = new Vector2(box.center.x - 2971 * 0.5f, -(box.center.y - 2703 * 0.5f)) / CanvasPxPerUnit * scale;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position - offset;
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return sr;
        }

        /// <summary>Canvas pixel (y down) to a world point, the canvas centred on the room centre.</summary>
        private static Vector2 CanvasToWorld(Vector2 roomCenter, Vector2Int canvas, Vector2 px) =>
            roomCenter + new Vector2((px.x - canvas.x * 0.5f) / CanvasPxPerUnit, -(px.y - canvas.y * 0.5f) / CanvasPxPerUnit);

        /// <summary>A layer at the spot it was painted on the room canvas.</summary>
        private static SpriteRenderer PlaceLayer(Transform parent, Vector2 roomCenter, Vector2Int canvas, string key, int order)
        {
            Sprite sprite = PuzzleSprite(key);
            if (sprite == null) return null;
            RectInt box = ManifestBox(key);
            var go = new GameObject(Path.GetFileName(key));
            go.transform.SetParent(parent, false);
            go.transform.position = CanvasToWorld(roomCenter, canvas, box.center);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return sr;
        }

        /// <summary>A loose prop (drawn alone in the middle of its canvas): placed anywhere, scaled to a world width.</summary>
        private static SpriteRenderer Prop(Transform parent, string name, string key, Vector2 position, float worldWidth, int order)
        {
            Sprite sprite = PuzzleSprite(key);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            if (sprite != null) go.transform.localScale = Vector3.one * (worldWidth / sprite.bounds.size.x);
            return sr;
        }

        private static Rect FloorWorld(Vector2 center, PaintedRoomDef def)
        {
            Vector2 a = CanvasToWorld(center, def.Canvas, new Vector2(def.Floor.xMin, def.Floor.yMax));
            Vector2 b = CanvasToWorld(center, def.Canvas, new Vector2(def.Floor.xMax, def.Floor.yMin));
            return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
        }

        private static Vector2 DoorPoint(Rect floor, Vector2 center, PaintedRoomDef def, Side side)
        {
            int along = def.Doors[side];
            Vector2 p = CanvasToWorld(center, def.Canvas, new Vector2(along, along));
            return side switch
            {
                Side.West => new Vector2(floor.xMin, p.y),
                Side.East => new Vector2(floor.xMax, p.y),
                Side.North => new Vector2(p.x, floor.yMax),
                _ => new Vector2(p.x, floor.yMin)
            };
        }

        private static Vector2 Outward(Side side) => side switch
        {
            Side.West => Vector2.left, Side.East => Vector2.right, Side.North => Vector2.up, _ => Vector2.down
        };

        private static Side Opposite(Side side) => side switch
        {
            Side.West => Side.East, Side.East => Side.West, Side.North => Side.South, _ => Side.North
        };

        // ------------------------------------------------------------------ room shell

        private sealed class PaintedRoom
        {
            public RoomController Room;
            public PaintedRoomDef Def;
            public Vector2 Center;
            public Rect Floor;
            public readonly Dictionary<Side, RoomDoor> Doors = new Dictionary<Side, RoomDoor>();
            public readonly Dictionary<Side, Transform> Arrivals = new Dictionary<Side, Transform>();
        }

        private static PaintedRoom CreatePaintedRoom(Transform parent, string id, Vector2 center, RoomType type, FloorAssets f,
                                                     PaintedRoomDef def, ICollection<Side> openSides)
        {
            var root = new GameObject(id);
            root.transform.SetParent(parent, false);
            root.transform.position = center;

            for (int i = 0; i < def.Layers.Length; i++) PlaceLayer(root.transform, center, def.Canvas, def.Layers[i], -100 + i * 5);

            Rect floor = FloorWorld(center, def);
            var pr = new PaintedRoom { Def = def, Center = center, Floor = floor };

            // Walls hug the floor; a door gap where a doorway is open.
            int obstacles = LayerMask.NameToLayer(ObstaclesLayer);
            foreach (Side side in new[] { Side.North, Side.South, Side.East, Side.West })
            {
                bool open = openSides.Contains(side);
                BuildFloorWall(root.transform, floor, side, open ? DoorPoint(floor, center, def, side) : (Vector2?)null, obstacles);
                if (open && def.Arches) AddArch(root.transform, DoorPoint(floor, center, def, side), side);
            }

            var area = root.AddComponent<BoxCollider2D>();
            area.isTrigger = true;
            area.size = new Vector2(def.Canvas.x, def.Canvas.y) / CanvasPxPerUnit;

            var room = root.AddComponent<RoomController>();
            Set(room, "roomId", id);
            Set(room, "type", type);
            Set(room, "roomEnteredChannel", f.RoomEntered);
            Set(room, "bossIntroChannel", f.A.BossIntro);
            Set(room, "cameraSize", area.size.y * 0.5f * 1.03f);
            Set(room, "lockInset", 0.6f);

            var ringGo = new GameObject("ClearRing");
            ringGo.transform.SetParent(root.transform, false);
            ringGo.transform.position = floor.center;
            var ring = ringGo.AddComponent<SpriteRenderer>();
            ring.sprite = GetRingSprite();
            ring.sortingOrder = -30;
            ring.enabled = false;
            var fb = root.AddComponent<RoomClearFeedback>();
            Set(fb, "ring", ring);
            AudioSetup.SetCue(fb, "clearSound", SoundId.RoomClear);

            pr.Room = room;
            return pr;
        }

        private static void BuildFloorWall(Transform parent, Rect floor, Side side, Vector2? door, int layer)
        {
            const float T = 1f;
            bool horizontal = side == Side.North || side == Side.South;
            float length = (horizontal ? floor.width : floor.height) + T * 2f;
            Vector2 mid = side switch
            {
                Side.North => new Vector2(floor.center.x, floor.yMax + T / 2f),
                Side.South => new Vector2(floor.center.x, floor.yMin - T / 2f),
                Side.East => new Vector2(floor.xMax + T / 2f, floor.center.y),
                _ => new Vector2(floor.xMin - T / 2f, floor.center.y)
            };

            void Segment(string name, float from, float to) // along-axis world coordinates
            {
                if (to - from < 0.05f) return;
                var go = new GameObject(name) { layer = layer };
                go.transform.SetParent(parent, false);
                float c = (from + to) * 0.5f;
                go.transform.position = horizontal ? new Vector2(c, mid.y) : new Vector2(mid.x, c);
                var col = go.AddComponent<BoxCollider2D>();
                col.size = horizontal ? new Vector2(to - from, T) : new Vector2(T, to - from);
            }

            float start = (horizontal ? mid.x : mid.y) - length / 2f, end = start + length;
            if (door == null)
            {
                Segment($"Wall_{side}", start, end);
                return;
            }
            float d = horizontal ? door.Value.x : door.Value.y;
            Segment($"Wall_{side}_A", start, d - DoorGap / 2f);
            Segment($"Wall_{side}_B", d + DoorGap / 2f, end);
        }

        /// <summary>The bedroom's padded ring arch over a doorway, with a black opening behind it.</summary>
        private static void AddArch(Transform parent, Vector2 door, Side side)
        {
            bool vertical = side == Side.West || side == Side.East;
            Sprite arch = PuzzleSprite(vertical ? "Generic/Arch_W" : "Generic/Arch_S");
            if (arch == null) return;
            Vector2 size = arch.bounds.size;
            Vector2 outward = Outward(side);
            // The crescent sits outside the floor edge, its open side facing the room.
            float depth = vertical ? size.x : size.y;
            Vector2 pos = door + outward * (depth * 0.5f - 0.15f);

            var hole = new GameObject($"DoorHole_{side}");
            hole.transform.SetParent(parent, false);
            hole.transform.position = door + outward * (depth * 0.35f);
            hole.transform.localScale = vertical ? new Vector3(depth * 0.9f, DoorGap * 1.3f, 1f) : new Vector3(DoorGap * 1.3f, depth * 0.9f, 1f);
            var holeSr = hole.AddComponent<SpriteRenderer>();
            holeSr.sprite = GetCircleSprite();
            holeSr.color = new Color(0.02f, 0.015f, 0.03f);
            holeSr.sortingOrder = -94;

            var go = new GameObject($"Arch_{side}");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = arch;
            sr.sortingOrder = -91;
            sr.flipX = side == Side.East;
            sr.flipY = side == Side.North;
        }

        /// <summary>
        /// Door in this room's doorway (an invisible blocker; the opening glows while it is open),
        /// a portal past it and an arrival spot inside.
        /// </summary>
        private static void AddDoorway(PaintedRoom pr, Side side, string name, bool startLocked)
        {
            Vector2 at = DoorPoint(pr.Floor, pr.Center, pr.Def, side);
            Vector2 outward = Outward(side);
            bool horizontal = side == Side.North || side == Side.South;
            RoomDoor door = CreateDoor(pr.Room.transform, name, at + outward * 0.4f, horizontal);
            if (startLocked) Set(door, "startLocked", true);
            Object.DestroyImmediate(door.transform.Find("Bars").gameObject);
            Set(door, "bars", null);
            Set(door, "barsRenderer", null);
            AudioSetup.SetCue(door, "moveSound", SoundId.DoorSlam);

            // Warm light in the opening, between the floor and the painted arch rim.
            var glowGo = new GameObject("Glow");
            glowGo.transform.SetParent(door.transform, false);
            float glowOut = pr.Def.GlowOut != null && pr.Def.GlowOut.TryGetValue(side, out float g) ? g : 1.1f;
            glowGo.transform.position = at + outward * glowOut;
            var glow = glowGo.AddComponent<SpriteRenderer>();
            glow.sprite = PuzzleSprite("Generic/DoorGlow");
            glow.color = new Color(1f, 0.86f, 0.55f, 0f);
            glow.sortingOrder = pr.Def.Arches ? -93 : -97;
            Vector2 size = glow.sprite.bounds.size;
            Vector2 want = horizontal ? new Vector2(DoorGap * 1.9f, 2.8f) : new Vector2(2.8f, DoorGap * 1.9f);
            glowGo.transform.localScale = new Vector3(want.x / size.x, want.y / size.y, 1f);
            Set(door, "glow", glow);
            Set(door, "glowAlpha", 1f); // a clear "this way is open" light
            pr.Doors[side] = door;

            var arrival = new GameObject($"Arrival_{side}").transform;
            arrival.SetParent(pr.Room.transform, false);
            arrival.position = at - outward * 1.5f;
            pr.Arrivals[side] = arrival;
        }

        private static DoorPortal LinkPortal(PaintedRoom from, Side side, PaintedRoom to)
        {
            Vector2 at = DoorPoint(from.Floor, from.Center, from.Def, side);
            Vector2 outward = Outward(side);
            bool horizontal = side == Side.North || side == Side.South;

            var go = new GameObject($"Portal_{side}");
            go.transform.SetParent(from.Room.transform, false);
            go.transform.position = at + outward * 1.3f;
            var col = go.AddComponent<BoxCollider2D>();
            col.size = horizontal ? new Vector2(DoorGap, 0.8f) : new Vector2(0.8f, DoorGap);
            var portal = go.AddComponent<DoorPortal>();
            Set(portal, "arrival", to.Arrivals[Opposite(side)]);

            // Backstop so nothing walks off into the dark behind the portal.
            var stop = new GameObject($"PortalBackstop_{side}") { layer = LayerMask.NameToLayer(ObstaclesLayer) };
            stop.transform.SetParent(from.Room.transform, false);
            stop.transform.position = at + outward * 2.2f;
            var stopCol = stop.AddComponent<BoxCollider2D>();
            stopCol.size = horizontal ? new Vector2(DoorGap + 2f, 1f) : new Vector2(1f, DoorGap + 2f);
            return portal;
        }

        /// <summary>Keep a spawner's points inside the (smaller) painted floor.</summary>
        private static void FitSpawnPoints(Component spawner, Rect floor)
        {
            if (spawner == null) return;
            Rect inner = Rect.MinMaxRect(floor.xMin + 1f, floor.yMin + 0.8f, floor.xMax - 1f, floor.yMax - 0.8f);
            foreach (Transform p in spawner.transform)
                p.position = new Vector2(Mathf.Clamp(p.position.x, inner.xMin, inner.xMax), Mathf.Clamp(p.position.y, inner.yMin, inner.yMax));
        }
    }
}
