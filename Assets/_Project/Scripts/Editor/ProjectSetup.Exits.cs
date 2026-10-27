using Elevator.Rooms;
using TMPro;
using UnityEditor;
using UnityEngine;
using static Elevator.EditorTools.FoundationSetup;

namespace Elevator.EditorTools
{
    /// <summary>Walk-in elevator doors that take the player back to the hub (practice range).</summary>
    public static partial class ProjectSetup
    {
        /// <summary>Elevator doors standing against a wall; stepping in front of them rides back to the hub.</summary>
        private static void BuildReturnDoor(Transform parent, Vector2 basePos, Assets a)
        {
            const float h = 2.2f, leafW = 0.7f;
            var root = new GameObject("ElevatorReturnDoor");
            root.transform.SetParent(parent, false);
            root.transform.position = basePos;

            Sprite white = GetWhiteSprite();
            SpriteRenderer Quad(string name, Vector2 local, Vector2 size, Color color, int order)
            {
                var go = new GameObject(name);
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = local;
                go.transform.localScale = new Vector3(size.x, size.y, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = white;
                sr.color = color;
                sr.sortingOrder = order;
                return sr;
            }
            Quad("Frame", new Vector2(0f, h * 0.5f + 0.05f), new Vector2(leafW * 2f + 0.36f, h + 0.3f), new Color(0.42f, 0.32f, 0.16f), -36);
            Quad("Shaft", new Vector2(0f, h * 0.5f), new Vector2(leafW * 2f + 0.1f, h), new Color(0.04f, 0.03f, 0.03f), -35);

            void Leaf(string name, string file, float x)
            {
                var go = new GameObject(name);
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = new Vector3(x, h * 0.5f, 0f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtOverrides}/Mirror/{file}.png");
                sr.sortingOrder = -34;
                if (sr.sprite == null)
                {
                    sr.sprite = white;
                    sr.color = new Color(0.35f, 0.33f, 0.3f);
                }
                FitSprite(sr, leafW, h);
            }
            Leaf("DoorLeft", "Mirror_DoorL", -leafW * 0.5f - 0.02f);
            Leaf("DoorRight", "Mirror_DoorR", leafW * 0.5f + 0.02f);

            var label = new GameObject("Label");
            label.transform.SetParent(root.transform, false);
            label.transform.localPosition = new Vector3(0f, h + 0.45f, 0f);
            var tmp = label.AddComponent<TextMeshPro>();
            tmp.text = "ELEVATOR";
            tmp.fontSize = 3.2f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 0.8f, 0.45f, 0.9f);
            tmp.rectTransform.sizeDelta = new Vector2(4f, 0.8f);
            tmp.sortingOrder = -33;
            Localize(tmp, "room.exit_door");

            var trigger = new GameObject("Trigger");
            trigger.transform.SetParent(root.transform, false);
            trigger.transform.localPosition = new Vector3(0f, -0.25f, 0f);
            var col = trigger.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.4f, 0.6f);
            var exit = trigger.AddComponent<TutorialExit>();
            Set(exit, "reachedElevator", a.ElevatorRequested);
        }
    }
}
