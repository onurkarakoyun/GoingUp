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

        internal static Sprites Create()
        {
            var bodyPivot = new Vector2(0.5f, 0.3f);
            return new Sprites
            {
                Down = ProjectSetup.PaintSprite("Player_Down", new PCanvas(128, 128), PaintDown, bodyPivot),
                Up = ProjectSetup.PaintSprite("Player_Up", new PCanvas(128, 128), PaintUp, bodyPivot),
                Side = ProjectSetup.PaintSprite("Player_Side", new PCanvas(128, 128), PaintSide, bodyPivot),
                // 1 unit long blade sprite, pivot at the grip.
                Sword = ProjectSetup.PaintSprite("Player_Sword", new PCanvas(128, 32), PaintSword, new Vector2(0.1f, 0.5f), 128f),
                // Crescent with outer radius 1 unit (scaled to the strike range at runtime).
                Slash = ProjectSetup.PaintSprite("Player_Slash", new PCanvas(256, 256), PaintSlash, new Vector2(0.5f, 0.5f), 128f),
                // Streak 1 unit long from the pivot forward.
                Thrust = ProjectSetup.PaintSprite("Player_Thrust", new PCanvas(256, 64), PaintThrust, new Vector2(0f, 0.5f), 256f)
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
