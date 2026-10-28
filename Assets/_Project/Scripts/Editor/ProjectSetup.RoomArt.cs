using System.Collections.Generic;
using System.IO;
using Elevator.Core.Audio;
using Elevator.Rooms;
using UnityEditor;
using UnityEngine;
using static Elevator.EditorTools.FoundationSetup;

namespace Elevator.EditorTools
{
    /// <summary>
    /// Isaac-style rooms: one painted picture per room (perspective walls on all four sides) replaces
    /// the tiled floor and the flat wall strips. Colliders stay where they were; the picture was
    /// remapped so its floor sits exactly on the walkable area. Doorways are painted on top.
    /// </summary>
    public static partial class ProjectSetup
    {
        // World rect the picture covers, relative to the room centre (it overlaps the wall strips
        // and spills a little past the room box, into the dark between rooms).
        private const float ArtX0 = -9.6f, ArtX1 = 9.6f, ArtY0 = -5.4f, ArtY1 = 5.3f;

        /// <summary>Art theme for the floor being built ("Floor1", "Floor2"...). Set by the floor builder.</summary>
        private static string _roomTheme = "Floor1";

        private static Sprite RoomBackground(string theme, int variant)
        {
            string name = $"Rooms/{theme}_Room{variant}";
            if (!File.Exists($"{ArtOverrides}/{name}.png")) name = $"Rooms/{theme}_Room0";
            if (!File.Exists($"{ArtOverrides}/{name}.png")) return null;
            return LoadAiSprite(name, ArtY1 - ArtY0, new Vector2(0.5f, 0.5f));
        }

        /// <summary>Swap the room's floor + wall strips for the painted room, then add doorways.</summary>
        private static void ApplyRoomArt(RoomController room, IEnumerable<Side> doors, int variant, IList<RoomDoor> roomDoors = null,
                                         string theme = null)
        {
            Sprite bg = RoomBackground(theme ?? _roomTheme, variant);
            if (bg == null) return;

            Transform t = room.transform;
            var floor = t.Find("Floor").GetComponent<SpriteRenderer>();
            floor.drawMode = SpriteDrawMode.Simple;
            floor.sprite = bg;
            floor.transform.localScale = Vector3.one; // LoadAiSprite already sized it (height = ArtY1 - ArtY0)
            float w = bg.bounds.size.x;
            floor.transform.localScale = new Vector3((ArtX1 - ArtX0) / w, 1f, 1f);
            floor.transform.localPosition = new Vector3((ArtX0 + ArtX1) / 2f, (ArtY0 + ArtY1) / 2f, 0f);

            // The painting has the walls: hide the flat strips (keep their colliders).
            foreach (SpriteRenderer sr in t.GetComponentsInChildren<SpriteRenderer>(true))
                if (sr.gameObject.name.StartsWith("Wall_")) sr.enabled = false;

            Sprite doorway = LoadAiSprite("Rooms/Doorway", 1.9f, new Vector2(0.5f, 0f));
            if (doorway == null) return;
            float sx = 3.6f / doorway.bounds.size.x; // wide and squat like Isaac's doors; opening ~ the door gap
            foreach (Side side in doors)
            {
                var go = new GameObject($"Doorway_{side}");
                go.transform.SetParent(t, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = doorway;
                sr.sortingOrder = -95;
                // Base of the arch on the floor edge, top reaching into the wall band; rotated like Isaac.
                switch (side)
                {
                    case Side.North:
                        go.transform.localPosition = new Vector3(0f, RoomH / 2f - WallT - WallFaceHeight - 0.05f, 0f);
                        go.transform.localScale = new Vector3(sx, 1f, 1f);
                        break;
                    case Side.South:
                        go.transform.localPosition = new Vector3(0f, -RoomH / 2f + WallT + 0.05f, 0f);
                        go.transform.localRotation = Quaternion.Euler(0f, 0f, 180f);
                        go.transform.localScale = new Vector3(sx, 0.6f, 1f);
                        break;
                    case Side.East:
                        go.transform.localPosition = new Vector3(RoomW / 2f - WallT - 0.05f, 0f, 0f);
                        go.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
                        go.transform.localScale = new Vector3(sx, 0.7f, 1f);
                        break;
                    default:
                        go.transform.localPosition = new Vector3(-RoomW / 2f + WallT + 0.05f, 0f, 0f);
                        go.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                        go.transform.localScale = new Vector3(sx, 0.7f, 1f);
                        break;
                }
                if (roomDoors != null) AddDoorLeaves(go.transform, doorway, roomDoors);
            }
        }

        // Black opening of Rooms/Doorway.png in its pixels (615 x 771, pivot bottom-centre).
        private const float DoorwayPxW = 615f, DoorwayPxH = 771f;
        private const float DoorOpenX0 = 128f, DoorOpenX1 = 488f, DoorOpenTop = 64f, DoorOpenBottom = 700f;

        /// <summary>Wooden hotel double door in this doorway, driven by the RoomDoor that sits in it (replaces the iron bars).</summary>
        private static void AddDoorLeaves(Transform doorway, Sprite doorwaySprite, IList<RoomDoor> roomDoors)
        {
            RoomDoor door = null;
            float best = 3f;
            foreach (RoomDoor d in roomDoors)
            {
                if (d == null) continue;
                float dist = Vector2.Distance(d.transform.position, doorway.position);
                if (dist < best) { best = dist; door = d; }
            }
            if (door == null) return;

            float ppu = DoorwayPxH / doorwaySprite.bounds.size.y;
            float h = (DoorOpenBottom - DoorOpenTop) / ppu;
            float halfW = (DoorOpenX1 - DoorOpenX0) * 0.5f / ppu;
            float y = (DoorwayPxH - DoorOpenBottom) / ppu;
            Sprite left = LoadAiSprite("Rooms/Door_Leaf_L", h, new Vector2(0f, 0f));
            Sprite right = LoadAiSprite("Rooms/Door_Leaf_R", h, new Vector2(1f, 0f));
            if (left == null || right == null) return;

            Transform bars = door.transform.Find("Bars");
            Color tint = Color.white;
            if (bars != null)
            {
                var barsSr = bars.GetComponent<SpriteRenderer>();
                if (barsSr != null && barsSr.color != Color.white) tint = Color.Lerp(Color.white, barsSr.color, 0.35f);
                if (barsSr != null) barsSr.enabled = false;
            }
            Set(door, "bars", null);
            Set(door, "barsRenderer", null);
            AudioSetup.SetCue(door, "moveSound", SoundId.DoorSlam);

            Transform Leaf(string name, Sprite sprite, float x)
            {
                var go = new GameObject(name);
                go.transform.SetParent(doorway, false);
                go.transform.localPosition = new Vector3(x, y, 0f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.color = tint;
                sr.sortingOrder = -94;
                go.transform.localScale = new Vector3(halfW / sprite.bounds.size.x, 1f, 1f);
                return go.transform;
            }
            Transform l = Leaf("Door_Leaf_L", left, (DoorOpenX0 - DoorwayPxW * 0.5f) / ppu);
            Transform r = Leaf("Door_Leaf_R", right, (DoorOpenX1 - DoorwayPxW * 0.5f) / ppu);

            var so = new SerializedObject(door);
            SerializedProperty arr = so.FindProperty("leaves");
            int n = arr.arraySize;
            arr.arraySize = n + 2;
            arr.GetArrayElementAtIndex(n).objectReferenceValue = l;
            arr.GetArrayElementAtIndex(n + 1).objectReferenceValue = r;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
