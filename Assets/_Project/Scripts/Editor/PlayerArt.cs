using UnityEngine;
using PCanvas = Elevator.EditorTools.ProjectSetup.IconCanvas;

namespace Elevator.EditorTools
{
    /// <summary>
    /// Procedural placeholder art for the human player (top-down, 4 directions) and the sword
    /// with its slash / thrust trails. Same outfit as the hub figure: teal jacket, jeans, boots.
    /// </summary>
    internal static class PlayerArt
    {
        internal sealed class Sprites
        {
            public Sprite Down, Up, Side, Sword, Slash, Thrust;
            public Sprite Spear, Hammer, Daggers, Crossbow, Bolt;
            public Sprite[] WalkDown, WalkUp, WalkSide;
            public Sprite[] IdleDown, IdleUp, IdleSide;
            public Sprite[] Star;
            public Sprite[] AtkDown, AtkSideA, AtkSideB, AtkUpA, AtkUpB;
        }

        private static readonly Color Ink = new Color(0.08f, 0.055f, 0.045f);
        private const float InkW = 2.6f;
        private static readonly Color Jacket = new Color(0.16f, 0.32f, 0.32f);
        private static readonly Color JacketDark = new Color(0.1f, 0.21f, 0.21f);
        private static readonly Color Jeans = new Color(0.18f, 0.22f, 0.34f);
        private static readonly Color Boots = new Color(0.24f, 0.15f, 0.08f);
        private static readonly Color Skin = new Color(0.86f, 0.66f, 0.52f);
        private static readonly Color Hair = new Color(0.17f, 0.1f, 0.06f);
        private static readonly Color HairLight = new Color(0.32f, 0.2f, 0.11f);

        private const float AtkHeight = 540f / (512f / 1.45f);
        private static readonly Vector2 AtkPivot = new Vector2(0.5f, 0.258148f);

        internal static Sprites Create()
        {
            var bodyPivot = new Vector2(0.5f, 0.3f);
            // Hand-drawn (Art) bodies are slimmer than the painted chibi, so they stand taller.
            const float aiHeight = 1.45f;
            var aiPivot = new Vector2(0.5f, 0.2f);
            Sprite Body(string name, System.Action<PCanvas> paint) =>
                ProjectSetup.LoadArtSprite(name, aiHeight, aiPivot) ?? ProjectSetup.PaintSprite(name, new PCanvas(128, 128), paint, bodyPivot);
            return new Sprites
            {
                Down = Body("Player_Down", PaintDown),
                Up = Body("Player_Up", PaintUp),
                Side = Body("Player_Side", PaintSide),
                // 1 unit long blade sprite, pivot at the middle of the grip (where the hand holds it).
                Sword = ProjectSetup.PaintSprite("Player_Sword", new PCanvas(128, 32), PaintSword, new Vector2(0.165f, 0.5f), 128f),
                // Crescent with outer radius 1 unit (scaled to the strike range at runtime).
                Slash = ProjectSetup.PaintSprite("Player_Slash", new PCanvas(256, 256), PaintSlash, new Vector2(0.5f, 0.5f), 128f),
                // Streak 1 unit long from the pivot forward.
                Thrust = ProjectSetup.PaintSprite("Player_Thrust", new PCanvas(256, 64), PaintThrust, new Vector2(0f, 0.5f), 256f),
                // Other weapons (all point along +X from the grip).
                Spear = ProjectSetup.PaintSprite("Weapon_Spear", new PCanvas(224, 32), PaintSpear, new Vector2(0.12f, 0.5f), 128f),
                Hammer = ProjectSetup.PaintSprite("Weapon_Hammer", new PCanvas(128, 64), PaintHammer, new Vector2(0.08f, 0.5f), 128f),
                Daggers = ProjectSetup.PaintSprite("Weapon_Daggers", new PCanvas(96, 48), PaintDaggers, new Vector2(0.12f, 0.5f), 128f),
                Crossbow = ProjectSetup.PaintSprite("Weapon_Crossbow", new PCanvas(128, 80), PaintCrossbow, new Vector2(0.25f, 0.5f), 128f),
                Bolt = ProjectSetup.PaintSprite("Weapon_Bolt", new PCanvas(64, 16), PaintBolt, new Vector2(0.5f, 0.5f), 128f),
                // Hand-drawn walk cycles (Art), empty when there are none.
                WalkDown = ProjectSetup.LoadArtFrames("Player_Down_Walk", aiHeight, aiPivot),
                WalkUp = ProjectSetup.LoadArtFrames("Player_Up_Walk", aiHeight, aiPivot),
                WalkSide = ProjectSetup.LoadArtFrames("Player_Side_Walk", aiHeight, aiPivot),
                // Breathing idle (frames derived from the still poses, so they match pixel for pixel).
                IdleDown = ProjectSetup.LoadArtFrames("Player_Down_Idle", aiHeight, aiPivot),
                IdleUp = ProjectSetup.LoadArtFrames("Player_Up_Idle", aiHeight, aiPivot),
                IdleSide = ProjectSetup.LoadArtFrames("Player_Side_Idle", aiHeight, aiPivot),
                // Face star (sits on the face, see PlayerFaceStar).
                Star = ProjectSetup.LoadArtFrames("Player_Star", 0.45f, new Vector2(0.5f, 0.5f)),
                // Attack frames: wider 1194x540 canvas (slash arcs), same scale and feet as the body.
                AtkDown = ProjectSetup.LoadArtFrames("Player_AtkDown", AtkHeight, AtkPivot),
                AtkSideA = ProjectSetup.LoadArtFrames("Player_AtkSideA", AtkHeight, AtkPivot),
                AtkSideB = ProjectSetup.LoadArtFrames("Player_AtkSideB", AtkHeight, AtkPivot),
                AtkUpA = ProjectSetup.LoadArtFrames("Player_AtkUpA", AtkHeight, AtkPivot),
                AtkUpB = ProjectSetup.LoadArtFrames("Player_AtkUpB", AtkHeight, AtkPivot)
            };
        }

        private static void InkBox(PCanvas c, float x0, float y0, float x1, float y1, float r, Color col) =>
            c.Inked(PCanvas.BoxSdf(x0, y0, x1, y1, r), col, InkW, Ink);

        private static void InkCircle(PCanvas c, float x, float y, float r, Color col) =>
            c.Inked(PCanvas.CircleSdf(x, y, r), col, InkW, Ink);

        private static void Legs(PCanvas c, float lx, float rx)
        {
            InkBox(c, lx - 9, 6, lx + 9, 18, 4, Boots);
            InkBox(c, rx - 9, 6, rx + 9, 18, 4, Boots);
            InkBox(c, lx - 8, 14, lx + 8, 40, 4, Jeans);
            InkBox(c, rx - 8, 14, rx + 8, 40, 4, Jeans);
        }

        private static void PaintDown(PCanvas c)
        {
            Legs(c, 54, 74);
            InkBox(c, 26, 38, 41, 70, 7, Jacket);
            InkBox(c, 87, 38, 102, 70, 7, Jacket);
            InkCircle(c, 33, 37, 6, Skin);
            InkCircle(c, 95, 37, 6, Skin);
            InkBox(c, 36, 32, 92, 76, 12, Jacket);
            c.Fill(PCanvas.BoxSdf(64, 34, 92, 74, 10), new Color(0f, 0f, 0f, 0.15f));
            c.Fill(PCanvas.LineSdf(64, 36, 64, 72, 2f), JacketDark);
            InkBox(c, 48, 66, 80, 78, 6, JacketDark); // collar

            InkCircle(c, 64, 96, 29, Hair);
            InkBox(c, 42, 72, 86, 104, 19, Skin);
            c.Fill(PCanvas.BoxSdf(40, 98, 88, 112, 8), Hair); // fringe
            c.Circle(55, 89, 3.6f, Ink);
            c.Circle(73, 89, 3.6f, Ink);
            c.Fill(PCanvas.LineSdf(59, 79, 69, 79, 2f), new Color(0.5f, 0.28f, 0.22f));
        }

        private static void PaintUp(PCanvas c)
        {
            Legs(c, 54, 74);
            InkBox(c, 26, 38, 41, 70, 7, Jacket);
            InkBox(c, 87, 38, 102, 70, 7, Jacket);
            InkCircle(c, 33, 37, 6, Skin);
            InkCircle(c, 95, 37, 6, Skin);
            InkBox(c, 36, 32, 92, 76, 12, Jacket);
            c.Fill(PCanvas.BoxSdf(64, 34, 92, 74, 10), new Color(0f, 0f, 0f, 0.15f));
            InkBox(c, 44, 64, 84, 82, 9, JacketDark); // hood
            InkCircle(c, 64, 96, 29, Hair);
            c.Fill(PCanvas.LineSdf(52, 108, 72, 114, 3f), HairLight);
            c.Fill(PCanvas.LineSdf(58, 100, 78, 104, 2.5f), HairLight);
        }

        private static void PaintSide(PCanvas c)
        {
            // Facing right.
            InkBox(c, 48, 6, 66, 18, 4, Boots);
            InkBox(c, 64, 6, 84, 18, 4, Boots);
            InkBox(c, 50, 14, 64, 40, 4, Jeans);
            InkBox(c, 62, 14, 76, 40, 4, Jeans);
            InkBox(c, 44, 32, 84, 76, 12, Jacket);
            c.Fill(PCanvas.BoxSdf(44, 34, 60, 74, 8), new Color(0f, 0f, 0f, 0.15f));
            InkBox(c, 57, 38, 72, 70, 7, JacketDark); // near arm
            InkCircle(c, 66, 36, 6, Skin);

            InkCircle(c, 60, 96, 29, Hair);
            InkBox(c, 58, 72, 90, 104, 16, Skin);
            c.Fill(PCanvas.BoxSdf(52, 98, 92, 112, 7), Hair);
            InkCircle(c, 92, 86, 4.5f, Skin); // nose
            c.Circle(80, 90, 3.6f, Ink);
            InkCircle(c, 56, 88, 6, Skin);   // ear
        }

        private static void PaintSword(PCanvas c)
        {
            var steel = new Color(0.78f, 0.8f, 0.83f);
            var steelLight = new Color(0.95f, 0.96f, 0.98f);
            var gold = new Color(0.82f, 0.62f, 0.25f);
            var grip = new Color(0.32f, 0.19f, 0.1f);
            // blade (tapered), guard, grip, pommel
            c.Inked((x, y) =>
            {
                float t = Mathf.InverseLerp(26f, 124f, x);
                float half = Mathf.Lerp(5.5f, 0.6f, t * t);
                float dx = Mathf.Max(26f - x, x - 124f, 0f);
                return Mathf.Max(Mathf.Abs(y - 16f) - half, dx > 0f ? dx : -1f);
            }, steel, 1.8f, Ink);
            c.Fill(PCanvas.LineSdf(28, 17.5f, 112, 16.5f, 1.6f), steelLight);
            c.Inked(PCanvas.BoxSdf(20, 5, 27, 27, 2), gold, 1.8f, Ink);
            c.Inked(PCanvas.BoxSdf(6, 12, 21, 20, 2), grip, 1.8f, Ink);
            c.Inked(PCanvas.CircleSdf(6, 16, 4.5f), gold, 1.8f, Ink);
        }

        private static readonly Color Steel = new Color(0.78f, 0.8f, 0.83f);
        private static readonly Color Wood = new Color(0.45f, 0.29f, 0.15f);
        private static readonly Color Brass = new Color(0.82f, 0.62f, 0.25f);

        private static void PaintSpear(PCanvas c)
        {
            c.Inked(PCanvas.BoxSdf(4, 13, 176, 19, 2), Wood, 1.8f, Ink);
            c.Inked(PCanvas.BoxSdf(150, 10, 160, 22, 2), Brass, 1.8f, Ink);
            c.Inked((x, y) =>
            {
                // leaf blade 160..220
                float t = Mathf.InverseLerp(160f, 220f, x);
                float half = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI * 0.85f + 0.2f) * 9f * (1f - t * 0.6f);
                float dx = Mathf.Max(160f - x, x - 220f, 0f);
                return Mathf.Max(Mathf.Abs(y - 16f) - half, dx > 0f ? dx : -1f);
            }, Steel, 1.8f, Ink);
            c.Fill(PCanvas.LineSdf(164, 16.5f, 212, 16.2f, 1.4f), new Color(0.96f, 0.97f, 0.99f));
        }

        private static void PaintHammer(PCanvas c)
        {
            c.Inked(PCanvas.BoxSdf(4, 28, 100, 36, 3), Wood, 2f, Ink);
            c.Inked(PCanvas.BoxSdf(88, 8, 122, 56, 5), new Color(0.42f, 0.44f, 0.47f), 2f, Ink);
            c.Fill(PCanvas.BoxSdf(92, 44, 118, 52, 2), new Color(0.62f, 0.64f, 0.68f));
            c.Inked(PCanvas.BoxSdf(82, 24, 90, 40, 2), Brass, 1.8f, Ink);
        }

        private static void PaintDaggers(PCanvas c)
        {
            for (int k = 0; k < 2; k++)
            {
                float oy = k == 0 ? 15f : 33f;
                c.Inked(PCanvas.BoxSdf(4, oy - 3, 22, oy + 3, 2), new Color(0.3f, 0.18f, 0.1f), 1.6f, Ink);
                c.Inked(PCanvas.BoxSdf(20, oy - 7, 25, oy + 7, 1.5f), Brass, 1.6f, Ink);
                c.Inked((x, y) =>
                {
                    float t = Mathf.InverseLerp(25f, 88f, x);
                    float half = Mathf.Lerp(4.5f, 0.5f, t);
                    float dx = Mathf.Max(25f - x, x - 88f, 0f);
                    return Mathf.Max(Mathf.Abs(y - oy) - half, dx > 0f ? dx : -1f);
                }, Steel, 1.6f, Ink);
            }
        }

        private static void PaintCrossbow(PCanvas c)
        {
            c.Inked(PCanvas.BoxSdf(4, 34, 104, 46, 4), Wood, 2f, Ink);              // stock
            c.Inked(PCanvas.LineSdf(92, 8, 100, 40, 6), new Color(0.35f, 0.25f, 0.15f), 2f, Ink); // limbs
            c.Inked(PCanvas.LineSdf(100, 40, 92, 72, 6), new Color(0.35f, 0.25f, 0.15f), 2f, Ink);
            c.Fill(PCanvas.LineSdf(92, 8, 60, 40, 1.4f), new Color(0.85f, 0.82f, 0.75f)); // string
            c.Fill(PCanvas.LineSdf(60, 40, 92, 72, 1.4f), new Color(0.85f, 0.82f, 0.75f));
            c.Inked(PCanvas.BoxSdf(56, 38, 124, 42, 1), Steel, 1.4f, Ink);            // loaded bolt
            c.Inked(PCanvas.BoxSdf(30, 24, 40, 36, 2), Brass, 1.6f, Ink);             // trigger
        }

        private static void PaintBolt(PCanvas c)
        {
            c.Fill(PCanvas.BoxSdf(6, 6.5f, 52, 9.5f, 1), Wood);
            c.Fill((x, y) => Mathf.Max(Mathf.Abs(y - 8f) - (62f - x) * 0.45f, 50f - x), Steel);
            c.Fill(PCanvas.BoxSdf(2, 4, 12, 12, 1), new Color(0.75f, 0.2f, 0.15f));
        }

        private static void PaintSlash(PCanvas c)
        {
            // Crescent around +X: radius 0.55..1.0 of 128px, -65..65 degrees, thicker in the middle.
            c.Fill((x, y) =>
            {
                float dx = x - 128f, dy = y - 128f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float ang = Mathf.Abs(Mathf.Atan2(dy, dx) * Mathf.Rad2Deg);
                if (ang > 65f) return 4f;
                float k = 1f - ang / 65f;
                float inner = Mathf.Lerp(126f, 82f, Mathf.Sqrt(k));
                return Mathf.Max(inner - r, r - 127f);
            }, Color.white);
        }

        private static void PaintThrust(PCanvas c)
        {
            c.Fill((x, y) =>
            {
                float t = Mathf.InverseLerp(40f, 256f, x);
                float half = Mathf.Lerp(3f, 14f, Mathf.Sin(t * Mathf.PI));
                return x < 40f ? 4f : Mathf.Abs(y - 32f) - half;
            }, Color.white);
        }
    }
}
