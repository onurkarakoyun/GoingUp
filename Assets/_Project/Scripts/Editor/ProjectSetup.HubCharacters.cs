using Elevator.Hub;
using UnityEditor;
using UnityEngine;
using static Elevator.EditorTools.FoundationSetup;

namespace Elevator.EditorTools
{
    /// <summary>Hub extras: wall-space mapping for the panel, hover outlines, the operator and the player.</summary>
    public static partial class ProjectSetup
    {
        // =============================================================== wall mapping

        /// <summary>
        /// Builds parent -> Skew -> Face so that Face's local layout space (layoutW x layoutH,
        /// centered) lands on the left-wall art rectangle [u0,u1] x [v0,v1] with the wall's
        /// perspective (least-squares affine of the 4 projected corners, split into
        /// rotation * scale * rotation so Unity can represent the skew).
        /// </summary>
        private static Transform MapOntoLeftWall(Transform root, float layoutW, float layoutH,
                                                 float u0, float u1, float v0, float v1)
        {
            Vector2[] local =
            {
                new Vector2(-layoutW * 0.5f, layoutH * 0.5f), new Vector2(layoutW * 0.5f, layoutH * 0.5f),
                new Vector2(layoutW * 0.5f, -layoutH * 0.5f), new Vector2(-layoutW * 0.5f, -layoutH * 0.5f)
            };
            Vector2[] screen =
            {
                ProjectToScreen(LeftWallArtPoint(u0, v0)), ProjectToScreen(LeftWallArtPoint(u1, v0)),
                ProjectToScreen(LeftWallArtPoint(u1, v1)), ProjectToScreen(LeftWallArtPoint(u0, v1))
            };

            Vector2 t = (screen[0] + screen[1] + screen[2] + screen[3]) * 0.25f;
            Vector2 colX = Vector2.zero, colY = Vector2.zero;
            float sxx = 0f, syy = 0f;
            for (int i = 0; i < 4; i++)
            {
                Vector2 d = screen[i] - t;
                colX += d * local[i].x;
                colY += d * local[i].y;
                sxx += local[i].x * local[i].x;
                syy += local[i].y * local[i].y;
            }
            colX /= sxx;
            colY /= syy;

            // The panel lies in the left wall's plane, so its root carries the wall's real yaw
            // (Y rotation). With the orthographic camera a Y rotation only narrows X by cos(yaw),
            // so that factor is taken out before fitting the remaining perspective skew:
            // M = diag(cos yaw, 1) * R(phi) * diag(sx, sy) * R(theta)
            float yaw = LeftWallYawDegrees;
            float cosYaw = Mathf.Cos(yaw * Mathf.Deg2Rad);
            colX.x /= cosYaw;
            colY.x /= cosYaw;
            float a = colX.x, b = colY.x, c = colX.y, dd = colY.y;
            float e = (a + dd) * 0.5f, f = (a - dd) * 0.5f, g = (c + b) * 0.5f, h = (c - b) * 0.5f;
            float q = Mathf.Sqrt(e * e + h * h), r = Mathf.Sqrt(f * f + g * g);
            float a1 = Mathf.Atan2(g, f), a2 = Mathf.Atan2(h, e);
            float theta = (a2 - a1) * 0.5f, phi = (a2 + a1) * 0.5f;

            root.localPosition = t;
            // Unity applies Euler Z first, then Y: rotation = Ry(yaw) * Rz(phi).
            root.localRotation = Quaternion.Euler(0f, yaw, phi * Mathf.Rad2Deg);
            var skew = new GameObject("Skew").transform;
            skew.SetParent(root, false);
            skew.localScale = new Vector3(q + r, q - r, 1f);
            var face = new GameObject("Face").transform;
            face.SetParent(skew, false);
            face.localRotation = Quaternion.Euler(0f, 0f, theta * Mathf.Rad2Deg);
            return face;
        }

        /// <summary>
        /// The left wall as a Unity Y rotation: a camera-facing plane turned by this angle has the
        /// wall's orientation (front wall = 0, interior angle 140 -> -40).
        /// </summary>
        private static float LeftWallYawDegrees => -(180f - SideWallAngle);

        // =============================================================== hover outlines

        private static Material GetSilhouetteMaterial()
        {
            string path = $"{Generated}/Mat_SpriteSilhouette.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            Shader shader = Shader.Find("Elevator/SpriteSilhouette");
            if (shader == null)
            {
                Debug.LogWarning("[Elevator] Elevator/SpriteSilhouette shader not found; outlines fall back to unlit sprites.");
                shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            }
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static SpriteRenderer CreateOutlineRenderer(Transform parent, string name, Sprite sprite, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = GetSilhouetteMaterial();
            sr.sortingOrder = order;
            sr.enabled = false;
            return sr;
        }

        private static void SetOutlines(WorldHoverOutline outline, params Renderer[] renderers)
        {
            var so = new SerializedObject(outline);
            SerializedProperty arr = so.FindProperty("outlines");
            arr.arraySize = renderers.Length;
            for (int i = 0; i < renderers.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // =============================================================== people in the cabin

        private const float PersonHeight = 0.95f; // cabin is 1.38 tall in box units

        private static GameObject BuildHubCharacters(Transform cabin)
        {
            var root = new GameObject("People").transform;
            root.SetParent(cabin, false);

            Sprite operatorSprite = PaintSprite("Hub_Operator", new IconCanvas(256, 512), PaintOperator, new Vector2(0.5f, 0f));
            Sprite playerSprite = PaintSprite("Hub_Player_Back", new IconCanvas(256, 512), PaintPlayerBack, new Vector2(0.5f, 0f));

            // Operator stands by the panel wall, the player in front of the mirror, slightly right.
            GameObject op = PlacePerson(root, "Operator", operatorSprite, new Vector3(-0.62f, 0f, 2.05f), 20);
            PlacePerson(root, "Player", playerSprite, new Vector3(0.52f, 0f, 1.78f), 21);
            if (!AttachOperatorSheet(op)) AttachOperatorRig(op);
            // Close hub framing: people a bit bigger and lower, so the waist sits just above the bottom edge.
            foreach (Transform t in root)
            {
                t.localScale *= HubPeopleScale;
                t.localPosition += new Vector3(0f, HubPeopleDrop, 0f);
            }
            return op;
        }

        private static GameObject PlacePerson(Transform parent, string name, Sprite sprite, Vector3 feet3D, int order)
        {
            feet3D.y = -BoxHalfHeight;
            Vector2 feet = ProjectToScreen(feet3D);
            float size = Focal * PersonHeight / feet3D.z;

            var shadowGo = new GameObject(name + "_Shadow");
            shadowGo.transform.SetParent(parent, false);
            shadowGo.transform.localPosition = feet + new Vector2(0f, size * 0.01f);
            shadowGo.transform.localScale = new Vector3(size * 0.34f, size * 0.07f, 1f);
            var shadow = shadowGo.AddComponent<SpriteRenderer>();
            shadow.sprite = GetCircleSprite();
            shadow.color = new Color(0f, 0f, 0f, 0.45f);
            shadow.sortingOrder = order - 1;

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = feet;
            go.transform.localScale = Vector3.one * size;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            go.AddComponent<HubCharacterIdle>();
            return go;
        }

        // ------------------------------------------------------------------ painters (256x512, y up)

        private static readonly Color Ink = new Color(0.08f, 0.055f, 0.045f);
        private const float InkW = 4f;

        private static void InkBox(IconCanvas c, float x0, float y0, float x1, float y1, float r, Color col) =>
            c.Inked(IconCanvas.BoxSdf(x0, y0, x1, y1, r), col, InkW, Ink);

        private static void InkCircle(IconCanvas c, float x, float y, float r, Color col) =>
            c.Inked(IconCanvas.CircleSdf(x, y, r), col, InkW, Ink);

        private static void InkLine(IconCanvas c, float x0, float y0, float x1, float y1, float w, Color col) =>
            c.Inked(IconCanvas.LineSdf(x0, y0, x1, y1, w), col, InkW, Ink);

        private static void Shade(IconCanvas c, float x0, float y0, float x1, float y1, float r, float alpha) =>
            c.Fill(IconCanvas.BoxSdf(x0, y0, x1, y1, r), new Color(0f, 0f, 0f, alpha));

        /// <summary>Elevator operator, facing the camera: burgundy uniform, gold trim, cap.</summary>
        private static void PaintOperator(IconCanvas c)
        {
            var coat = new Color(0.43f, 0.09f, 0.1f);
            var coatDark = new Color(0.3f, 0.06f, 0.07f);
            var gold = new Color(0.86f, 0.64f, 0.26f);
            var skin = new Color(0.86f, 0.67f, 0.53f);
            var skinShade = new Color(0.7f, 0.5f, 0.39f);
            var trousers = new Color(0.12f, 0.11f, 0.14f);
            var shirt = new Color(0.9f, 0.87f, 0.8f);
            var hair = new Color(0.22f, 0.16f, 0.12f);

            // shoes + legs
            InkBox(c, 76, 6, 124, 28, 9, new Color(0.06f, 0.05f, 0.05f));
            InkBox(c, 132, 6, 180, 28, 9, new Color(0.06f, 0.05f, 0.05f));
            InkBox(c, 90, 22, 126, 206, 6, trousers);
            InkBox(c, 130, 22, 166, 206, 6, trousers);
            c.Fill(IconCanvas.LineSdf(94, 30, 94, 200, 3), gold);
            c.Fill(IconCanvas.LineSdf(162, 30, 162, 200, 3), gold);

            // arms + hands
            InkBox(c, 48, 206, 82, 352, 15, coat);
            InkBox(c, 174, 206, 208, 352, 15, coat);
            InkBox(c, 48, 202, 82, 216, 4, gold);
            InkBox(c, 174, 202, 208, 216, 4, gold);
            InkCircle(c, 65, 190, 15, skin);
            InkCircle(c, 191, 190, 15, skin);

            // jacket
            InkBox(c, 72, 186, 184, 370, 22, coat);
            Shade(c, 132, 190, 182, 366, 18, 0.25f);
            InkBox(c, 112, 318, 144, 368, 4, shirt);
            c.Fill(IconCanvas.LineSdf(102, 370, 128, 316, 11), coatDark);
            c.Fill(IconCanvas.LineSdf(154, 370, 128, 316, 11), coatDark);
            InkCircle(c, 119, 357, 7, Ink);
            InkCircle(c, 137, 357, 7, Ink);
            foreach (float y in new[] { 222f, 254f, 286f }) InkCircle(c, 128, y, 5, gold);
            InkBox(c, 70, 350, 98, 364, 4, gold);
            InkBox(c, 158, 350, 186, 364, 4, gold);
            InkBox(c, 74, 186, 182, 200, 6, coatDark);

            // neck, ears, head, face
            InkBox(c, 114, 362, 142, 386, 6, skin);
            InkCircle(c, 88, 412, 9, skin);
            InkCircle(c, 168, 412, 9, skin);
            InkCircle(c, 128, 414, 40, skin);
            c.Fill(IconCanvas.CircleSdf(140, 406, 34), new Color(skinShade.r, skinShade.g, skinShade.b, 0.25f));
            c.Fill(IconCanvas.BoxSdf(88, 418, 98, 446, 3), hair);
            c.Fill(IconCanvas.BoxSdf(158, 418, 168, 446, 3), hair);
            c.Circle(113, 416, 4.5f, Ink);
            c.Circle(143, 416, 4.5f, Ink);
            c.Fill(IconCanvas.LineSdf(104, 428, 121, 426, 3.5f), hair);
            c.Fill(IconCanvas.LineSdf(135, 426, 152, 428, 3.5f), hair);
            c.Fill(IconCanvas.LineSdf(128, 412, 124, 399, 3f), skinShade);
            InkBox(c, 108, 386, 148, 395, 4, hair);

            // cap
            InkBox(c, 86, 442, 170, 482, 9, coat);
            c.Fill(IconCanvas.BoxSdf(88, 442, 168, 452, 2), gold);
            InkBox(c, 82, 434, 174, 445, 5, Ink);
            InkCircle(c, 128, 466, 6, gold);
        }

        /// <summary>The player, seen from behind (facing the mirror): teal jacket, jeans, boots.</summary>
        private static void PaintPlayerBack(IconCanvas c)
        {
            var jacket = new Color(0.15f, 0.29f, 0.29f);
            var jacketDark = new Color(0.1f, 0.2f, 0.2f);
            var hood = new Color(0.12f, 0.24f, 0.24f);
            var jeans = new Color(0.17f, 0.21f, 0.31f);
            var boots = new Color(0.22f, 0.14f, 0.08f);
            var skin = new Color(0.82f, 0.62f, 0.48f);
            var hair = new Color(0.17f, 0.1f, 0.06f);
            var hairLight = new Color(0.3f, 0.19f, 0.11f);

            InkBox(c, 78, 6, 124, 34, 9, boots);
            InkBox(c, 132, 6, 178, 34, 9, boots);
            InkBox(c, 88, 28, 126, 214, 8, jeans);
            InkBox(c, 130, 28, 168, 214, 8, jeans);
            c.Fill(IconCanvas.LineSdf(110, 40, 110, 200, 2), new Color(0f, 0f, 0f, 0.2f));
            c.Fill(IconCanvas.LineSdf(148, 40, 148, 200, 2), new Color(0f, 0f, 0f, 0.2f));

            InkBox(c, 50, 204, 84, 354, 15, jacket);
            InkBox(c, 172, 204, 206, 354, 15, jacket);
            InkCircle(c, 67, 194, 14, skin);
            InkCircle(c, 189, 194, 14, skin);

            InkBox(c, 72, 196, 184, 374, 22, jacket);
            InkBox(c, 74, 196, 182, 216, 6, jacketDark);
            Shade(c, 132, 200, 182, 370, 18, 0.22f);
            c.Fill(IconCanvas.LineSdf(128, 218, 128, 346, 2.5f), jacketDark);
            InkBox(c, 90, 350, 166, 390, 18, hood);
            Shade(c, 96, 354, 160, 372, 10, 0.2f);

            InkBox(c, 116, 372, 140, 394, 6, skin);
            InkCircle(c, 90, 416, 9, skin);
            InkCircle(c, 166, 416, 9, skin);
            InkCircle(c, 128, 420, 40, hair);
            c.Fill(IconCanvas.BoxSdf(100, 386, 156, 412, 12), hair);
            c.Fill(IconCanvas.LineSdf(108, 440, 140, 450, 4f), hairLight);
            c.Fill(IconCanvas.LineSdf(118, 428, 148, 436, 3f), hairLight);
        }
    }
}
