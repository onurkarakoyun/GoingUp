using TMPro;
using UnityEngine;
using static Elevator.EditorTools.FoundationSetup;

namespace Elevator.EditorTools
{
    /// <summary>
    /// The first room of a floor is the elevator itself: a freight cabin interior (plank floor in
    /// a brass frame, panelled walls, handrails, a call panel, warm lamp glow) with its sliding doors
    /// drawn open on the exit side.
    /// </summary>
    public static partial class ProjectSetup
    {
        private static readonly Color CabinWall = new Color(0.58f, 0.42f, 0.29f);
        private static readonly Color Brass = new Color(0.78f, 0.62f, 0.32f);
        private static readonly Color Steel = new Color(0.62f, 0.64f, 0.68f);

        private static void BuildElevatorInterior(Transform room, Vector2 c, Side exit, string floorLabel, bool painted = false)
        {
            if (painted)
            {
                // The painting has the panelling, rails, dial and carpet: only the floor number goes on top,
                // just under the painted floor-indicator dial (unless the exit door sits there).
                room.Find("Floor").GetComponent<SpriteRenderer>().color = Color.white; // no start-room tint on the painting
                if (exit == Side.North) return;
                var label = new GameObject("FloorIndicator");
                label.transform.SetParent(room, false);
                label.transform.position = c + new Vector2(0f, 4.15f);
                var num = label.AddComponent<TextMeshPro>();
                num.text = floorLabel;
                num.fontSize = 3.2f;
                num.alignment = TextAlignmentOptions.Center;
                num.color = new Color(1f, 0.62f, 0.25f);
                num.rectTransform.sizeDelta = new Vector2(2f, 0.8f);
                num.sortingOrder = -34;
                return;
            }

            // Floor
            var floor = room.Find("Floor").GetComponent<SpriteRenderer>();
            floor.sprite = PaintSprite("Elevator_Floor", new IconCanvas(576, 320), PaintElevatorFloor, new Vector2(0.5f, 0.5f), 32f);
            floor.color = Color.white;
            floor.drawMode = SpriteDrawMode.Simple;
            FitSprite(floor, RoomW, RoomH);

            // Walls: warm wood panelling instead of dungeon stone
            foreach (Transform child in room)
            {
                if (!child.name.StartsWith("Wall_")) continue;
                var sr = child.GetComponent<SpriteRenderer>();
                if (sr != null) sr.color = CabinWall;
            }

            var decor = new GameObject("CabinDecor").transform;
            decor.SetParent(room, false);
            Sprite white = GetWhiteSprite();

            SpriteRenderer Quad(string name, Vector2 pos, Vector2 size, Color color, int order, float rot = 0f)
            {
                var go = new GameObject(name);
                go.transform.SetParent(decor, false);
                go.transform.position = pos;
                go.transform.localRotation = Quaternion.Euler(0f, 0f, rot);
                go.transform.localScale = new Vector3(size.x, size.y, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = white;
                sr.color = color;
                sr.sortingOrder = order;
                return sr;
            }

            // Handrails along the walls that have no door (brass bar on small brackets)
            float innerX = RoomW / 2f - WallT - 0.35f, innerY = RoomH / 2f - WallT - 0.35f;
            void Rail(Side side)
            {
                if (side == exit) return;
                bool horizontal = side == Side.North || side == Side.South;
                Vector2 dir = side switch { Side.North => Vector2.up, Side.South => Vector2.down, Side.East => Vector2.right, _ => Vector2.left };
                Vector2 mid = c + new Vector2(dir.x * innerX, dir.y * innerY);
                float len = horizontal ? RoomW - 3.4f : RoomH - 3.2f;
                Quad($"Rail_{side}", mid, horizontal ? new Vector2(len, 0.12f) : new Vector2(0.12f, len), Brass, -38);
                for (int i = -2; i <= 2; i++)
                {
                    Vector2 along = horizontal ? new Vector2(i * len / 4.4f, 0f) : new Vector2(0f, i * len / 4.4f);
                    Quad($"Bracket_{side}_{i}", mid + along - dir * 0.0f + dir * 0.18f,
                         horizontal ? new Vector2(0.1f, 0.3f) : new Vector2(0.3f, 0.1f), Dim(Brass, 0.75f), -39);
                }
            }
            Rail(Side.North);
            Rail(Side.South);
            Rail(Side.East);
            Rail(Side.West);

            // Call panel + floor indicator on the north wall (or south if the door is north)
            Side panelSide = exit == Side.North ? Side.South : Side.North;
            float py = (panelSide == Side.North ? 1f : -1f) * (RoomH / 2f - WallT - 0.9f);
            Vector2 panelPos = c + new Vector2(exit == Side.West ? 3f : -3f, py);
            Quad("CallPanel_Frame", panelPos, new Vector2(1.1f, 1.5f), Dim(Brass, 0.8f), -37);
            Quad("CallPanel", panelPos, new Vector2(0.9f, 1.3f), new Color(0.16f, 0.13f, 0.11f), -36);
            for (int i = 0; i < 6; i++)
            {
                Vector2 b = panelPos + new Vector2(i % 2 == 0 ? -0.2f : 0.2f, 0.4f - (i / 2) * 0.35f);
                var btn = Quad($"Button_{i}", b, new Vector2(0.18f, 0.18f), i == 4 ? new Color(1f, 0.55f, 0.2f) : Brass, -35);
                btn.sprite = GetCircleSprite();
            }
            var indicator = new GameObject("FloorIndicator");
            indicator.transform.SetParent(decor, false);
            indicator.transform.position = panelPos + new Vector2(0f, 1.15f);
            var tmp = indicator.AddComponent<TextMeshPro>();
            tmp.text = floorLabel;
            tmp.fontSize = 5f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 0.55f, 0.2f);
            tmp.rectTransform.sizeDelta = new Vector2(2f, 1f);
            tmp.sortingOrder = -34;

            // Sliding door leaves, drawn open on both sides of the exit gap
            bool horizontalExit = exit == Side.North || exit == Side.South;
            Vector2 exitDir = exit switch { Side.North => Vector2.up, Side.South => Vector2.down, Side.East => Vector2.right, _ => Vector2.left };
            Vector2 doorMid = c + new Vector2(exitDir.x * (RoomW / 2f - WallT * 1.6f), exitDir.y * (RoomH / 2f - WallT * 1.6f));
            Vector2 axis = horizontalExit ? Vector2.right : Vector2.up;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector2 leafPos = doorMid + axis * s * (DoorGap / 2f + 0.55f);
                Quad($"DoorLeaf_{s}", leafPos, horizontalExit ? new Vector2(1.1f, 0.22f) : new Vector2(0.22f, 1.1f), Steel, -33);
                Quad($"DoorLeafEdge_{s}", leafPos - axis * s * 0.5f, horizontalExit ? new Vector2(0.08f, 0.26f) : new Vector2(0.26f, 0.08f),
                     Dim(Steel, 0.6f), -32);
            }
            // Threshold plate across the doorway
            Quad("Threshold", doorMid, horizontalExit ? new Vector2(DoorGap, 0.18f) : new Vector2(0.18f, DoorGap), new Color(0.35f, 0.35f, 0.37f), -95);

        }

        private static Color Dim(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, 1f);

        /// <summary>Plank floor in a brass frame with a darker anti-slip plate in the middle.</summary>
        private static void PaintElevatorFloor(IconCanvas c)
        {
            var rng = new System.Random(77);
            const int plank = 24;
            for (int x = 0; x < c.W; x++)
            {
                int column = x / plank;
                float tone = 0.85f + (float)((column * 7919 % 13) / 13.0) * 0.25f;
                for (int y = 0; y < c.H; y++)
                {
                    // staggered plank ends
                    int offset = (column % 3) * 70;
                    bool seamX = x % plank == 0;
                    bool seamY = (y + offset) % 140 == 0;
                    float grain = 0.93f + 0.07f * Mathf.Sin((y + column * 13) * 0.35f + Mathf.Sin(x * 0.7f) * 2f);
                    float noise = 0.96f + (float)rng.NextDouble() * 0.06f;
                    float k = tone * grain * noise * (seamX || seamY ? 0.55f : 1f);
                    c.Px[y * c.W + x] = new Color(0.36f * k, 0.24f * k, 0.15f * k, 1f);
                }
            }
            // Anti-slip steel plate
            c.Box(c.W * 0.32f, c.H * 0.28f, c.W * 0.68f, c.H * 0.72f, 6, new Color(0.24f, 0.24f, 0.26f));
            for (float x = c.W * 0.34f; x < c.W * 0.66f; x += 14f)
            for (float y = c.H * 0.3f; y < c.H * 0.7f; y += 14f)
                c.Line(x, y, x + 6f, y + 6f, 2.2f, new Color(0.34f, 0.34f, 0.37f));
            // Brass frame with rivets
            var brass = new Color(0.6f, 0.47f, 0.24f);
            c.Box(0, 0, c.W, 10, 0, brass);
            c.Box(0, c.H - 10, c.W, c.H, 0, brass);
            c.Box(0, 0, 10, c.H, 0, brass);
            c.Box(c.W - 10, 0, c.W, c.H, 0, brass);
            for (int x = 20; x < c.W; x += 48)
            {
                c.Circle(x, 5, 2.4f, new Color(0.85f, 0.72f, 0.42f));
                c.Circle(x, c.H - 5, 2.4f, new Color(0.85f, 0.72f, 0.42f));
            }
        }
    }
}
