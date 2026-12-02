using System.Collections.Generic;
using Elevator.Core.Animation;
using Elevator.Core.Puppets;
using Elevator.Hub;
using Elevator.Menu;
using UnityEditor;
using UnityEngine;
using static Elevator.EditorTools.FoundationSetup;

namespace Elevator.EditorTools
{
    /// <summary>
    /// Main menu elevator, all sprite sheets: the painted elevator entrance (idle lamp flicker,
    /// power down), the operator inside (idle / wave / pull / talk) and the folding gate in front
    /// (open idle, close, open). Every clip of an animator starts on the same rest frame.
    /// </summary>
    public static partial class ProjectSetup
    {
        private const string MenuArt = "Menu";
        // Menu_Elevator art is 765 x 1024; the cabin opening is px (195..570, 280..895).
        private const float MenuArtHeight = 9.6f;
        private const float MenuArtPxW = 765f, MenuArtPxH = 1024f;

        internal sealed class MenuWorld
        {
            public Transform Root;
            public SpriteSheetAnimator Elevator;
            public SpriteSheetAnimator Gate;
            public OperatorPuppet Operator;
            public MenuLight CageLight;
            public MenuLight MirrorGlow;
            public Transform ZoomTarget;
        }

        private static Vector2 MenuPx(float px, float py) =>
            new Vector2((px - MenuArtPxW / 2f) * MenuArtHeight / MenuArtPxH, (MenuArtPxH / 2f - py) * MenuArtHeight / MenuArtPxH);

        private static Sprite[] MenuFrames(string prefix, float worldHeight, Vector2 pivot) => LoadArtFrames($"{MenuArt}/{prefix}", worldHeight, pivot);

        private static void SetClips(SpriteSheetAnimator anim, string defaultClip,
                                     params (string name, Sprite[] frames, float fps, bool loop, bool hold)[] clips)
        {
            var so = new SerializedObject(anim);
            SerializedProperty arr = so.FindProperty("clips");
            var kept = new List<(string, Sprite[], float, bool, bool)>();
            foreach (var c in clips) if (c.frames != null && c.frames.Length > 0) kept.Add(c);
            arr.arraySize = kept.Count;
            for (int i = 0; i < kept.Count; i++)
            {
                var (name, frames, fps, loop, hold) = kept[i];
                SerializedProperty e = arr.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("Name").stringValue = name;
                e.FindPropertyRelative("Fps").floatValue = fps;
                e.FindPropertyRelative("Loop").boolValue = loop;
                e.FindPropertyRelative("HoldLast").boolValue = hold;
                SerializedProperty fr = e.FindPropertyRelative("Frames");
                fr.arraySize = frames.Length;
                for (int k = 0; k < frames.Length; k++) fr.GetArrayElementAtIndex(k).objectReferenceValue = frames[k];
            }
            so.FindProperty("defaultClip").stringValue = defaultClip;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static T[] Reverse<T>(T[] a)
        {
            var r = (T[])a.Clone();
            System.Array.Reverse(r);
            return r;
        }

        /// <summary>Null when the menu art is missing (the old procedural elevator is used then).</summary>
        private static MenuWorld BuildMenuElevator(Transform world, Vector2 center)
        {
            Sprite[] idle = MenuFrames("Elevator_Idle", MenuArtHeight, new Vector2(0.5f, 0.5f));
            if (idle.Length == 0) return null;
            Sprite[] powerDown = MenuFrames("Elevator_PowerDown", MenuArtHeight, new Vector2(0.5f, 0.5f));
            var w = new MenuWorld();

            var root = new GameObject("Menu_Elevator").transform;
            root.SetParent(world, false);
            root.localPosition = center;
            w.Root = root;

            // ---- painted entrance (back)
            var bgGo = new GameObject("Elevator");
            bgGo.transform.SetParent(root, false);
            var bg = bgGo.AddComponent<SpriteRenderer>();
            bg.sprite = idle[0];
            bg.sortingOrder = -80;
            w.Elevator = bgGo.AddComponent<SpriteSheetAnimator>();
            SetClips(w.Elevator, "Idle",
                ("Idle", idle, 5f, true, false),
                ("PowerDown", powerDown, 6f, false, true));

            // ---- operator inside the cabin (stands on the cabin floor, left of the lever)
            Vector2 opening = MenuPx(382f, 587f);
            float openW = (570f - 195f) * MenuArtHeight / MenuArtPxH, openH = (895f - 280f) * MenuArtHeight / MenuArtPxH;
            Sprite[] opIdle = MenuFrames("Operator_Idle", 3.9f, new Vector2(0.5f, 0f));
            if (opIdle.Length > 0)
            {
                var opGo = new GameObject("Operator");
                opGo.transform.SetParent(root, false);
                opGo.transform.localPosition = MenuPx(355f, 862f);
                var sr = opGo.AddComponent<SpriteRenderer>();
                sr.sprite = opIdle[0];
                sr.sortingOrder = -78;
                var anim = opGo.AddComponent<SpriteSheetAnimator>();
                SetClips(anim, "Idle",
                    ("Idle", opIdle, 4f, true, false),
                    ("Wave", MenuFrames("Operator_Wave", 3.9f, new Vector2(0.5f, 0f)), 6f, false, false),
                    ("Pull", MenuFrames("Operator_Pull", 3.9f, new Vector2(0.5f, 0f)), 7f, false, false),
                    ("Talk", MenuFrames("Operator_Talk", 3.9f, new Vector2(0.5f, 0f)), 7f, true, false));
                var puppet = opGo.AddComponent<OperatorPuppet>();
                Set(puppet, "sheet", anim);
                w.Operator = puppet;
            }

            // ---- folding gate (front of the cabin)
            Sprite[] gateOpen = MenuFrames("Gate_Open", openH, new Vector2(0.5f, 0.5f)); // 0 = shut ... last = folded open
            if (gateOpen.Length > 0)
            {
                var gateGo = new GameObject("Gate");
                gateGo.transform.SetParent(root, false);
                gateGo.transform.localPosition = opening;
                var gsr = gateGo.AddComponent<SpriteRenderer>();
                gsr.sprite = gateOpen[gateOpen.Length - 1];
                gsr.sortingOrder = -70;
                float gw = gateOpen[0].bounds.size.x;
                gateGo.transform.localScale = new Vector3(openW / gw, 1f, 1f);
                w.Gate = gateGo.AddComponent<SpriteSheetAnimator>();
                Sprite[] open = gateOpen;
                Sprite[] close = Reverse(gateOpen);
                SetClips(w.Gate, "Idle",
                    ("Idle", new[] { open[open.Length - 1] }, 1f, true, false),
                    ("Close", close, 14f, false, true),
                    ("Open", open, 12f, false, false));
            }

            // ---- lights (the lamp and mirror are painted; these add the glow and die on QUIT)
            Sprite disc = GetSoftDiscSprite();
            MenuLight Glow(string name, Vector2 pos, Color color, float radius, float intensity, Vector2 haloSize, float haloAlpha)
            {
                var go = new GameObject(name);
                go.transform.SetParent(root, false);
                go.transform.localPosition = pos;
                var halo = new GameObject("Halo").AddComponent<SpriteRenderer>();
                halo.transform.SetParent(go.transform, false);
                halo.sprite = disc;
                halo.color = new Color(color.r, color.g, color.b, haloAlpha);
                halo.sortingOrder = -69;
                halo.transform.localScale = new Vector3(haloSize.x / disc.bounds.size.x, haloSize.y / disc.bounds.size.y, 1f);
                var lightGo = new GameObject("Light2D");
                lightGo.transform.SetParent(go.transform, false);
                var l = lightGo.AddComponent<UnityEngine.Rendering.Universal.Light2D>();
                l.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point;
                l.color = color;
                l.intensity = intensity;
                l.pointLightOuterRadius = radius;
                l.pointLightInnerRadius = 0.25f;
                var ml = go.AddComponent<MenuLight>();
                Set(ml, "glowSprite", halo);
                Set(ml, "light2D", l);
                return ml;
            }
            w.CageLight = Glow("Cage_Light", MenuPx(382f, 325f), Amber, 5f, 1.4f, new Vector2(1.4f, 0.9f), 0.25f);
            w.MirrorGlow = Glow("Mirror_Glow", MenuPx(382f, 488f), Turquoise, 2.2f, 0.7f, new Vector2(2f, 2.2f), 0.06f);
            Set(w.MirrorGlow, "idleFlickerAmount", 0.12f);

            var zoom = new GameObject("Zoom_Target");
            zoom.transform.SetParent(root, false);
            zoom.transform.localPosition = MenuPx(382f, 488f);
            w.ZoomTarget = zoom.transform;
            return w;
        }

        /// <summary>Hub operator: the same sprite-sheet operator as the menu, at the painted figure's size.</summary>
        private static bool AttachOperatorSheet(GameObject person)
        {
            var sr = person.GetComponent<SpriteRenderer>();
            float h = sr != null && sr.sprite != null ? sr.sprite.bounds.size.y : 1f;
            const float sheetH = 3.9f; // one import size for the frames (the menu uses it as is)
            Sprite[] idle = MenuFrames("Operator_Idle", sheetH, new Vector2(0.5f, 0f));
            if (idle.Length == 0) return false;
            sr.sprite = idle[0];
            person.transform.localScale *= h / sheetH;
            var anim = person.AddComponent<SpriteSheetAnimator>();
            SetClips(anim, "Idle",
                ("Idle", idle, 4f, true, false),
                ("Wave", MenuFrames("Operator_Wave", sheetH, new Vector2(0.5f, 0f)), 6f, false, false),
                ("Pull", MenuFrames("Operator_Pull", sheetH, new Vector2(0.5f, 0f)), 7f, false, false),
                ("Talk", MenuFrames("Operator_Talk", sheetH, new Vector2(0.5f, 0f)), 7f, true, false));
            var puppet = person.AddComponent<OperatorPuppet>();
            Set(puppet, "sheet", anim);
            var idleBob = person.GetComponent<HubCharacterIdle>();
            if (idleBob != null) Object.DestroyImmediate(idleBob); // the sheet breathes on its own
            return true;
        }
    }
}
