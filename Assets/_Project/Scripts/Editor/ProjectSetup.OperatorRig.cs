using System;
using System.Collections.Generic;
using System.IO;
using Elevator.Core.Puppets;
using Elevator.Hub;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using static Elevator.EditorTools.FoundationSetup;
using Object = UnityEngine.Object;

namespace Elevator.EditorTools
{
    /// <summary>
    /// Cut-out rig of the elevator operator, built from Art/AI/Operator (parts + Operator_Rig.json; body from
    /// a T-pose drawing so raised arms uncover a full torso, arms from a matching arms-down drawing),
    /// with its Animator clips (Idle, Talk, Wave, Pull). Part names: L/R are screen left/right.
    /// </summary>
    public static partial class ProjectSetup
    {
        private const string OperatorArt = ArtOverrides + "/Operator";
        private const string OperatorAnimDir = Root + "/Animation/Operator";
        private const string OperatorRigPrefab = Root + "/Prefabs/Hub/Operator_Rig.prefab";

        [Serializable] private sealed class RigPart { public string name; public float[] pivot; public int[] size; public string parent; public int[] joint; public int order; }
        [Serializable] private sealed class RigFile { public float pixelsPerUnit; public int[] feet; public RigPart[] parts; }

        // Rest pose (T-pose -> arms down) and bone paths under the rig root.
        private const float ArmDown = 0f, ForearmDown = 0f; // parts are drawn arms-down
        private static readonly string[] OperatorBones =
        {
            "Legs", "Legs/Torso", "Legs/Torso/Head",
            "Legs/Torso/UpperArmL", "Legs/Torso/UpperArmL/ForearmL",
            "Legs/Torso/UpperArmR", "Legs/Torso/UpperArmR/ForearmR",
        };

        private static RigFile LoadOperatorRig()
        {
            string path = OperatorArt + "/Operator_Rig.json";
            return File.Exists(path) ? JsonUtility.FromJson<RigFile>(File.ReadAllText(path)) : null;
        }

        /// <summary>Builds (or rebuilds) the rig prefab; null when the art is missing.</summary>
        private static GameObject CreateOperatorRigPrefab()
        {
            RigFile rig = LoadOperatorRig();
            if (rig == null) return null;
            EnsureFolder(Root + "/Prefabs/Hub");
            EnsureFolder(OperatorAnimDir);

            float ppu = rig.pixelsPerUnit;
            var byName = new Dictionary<string, RigPart>();
            foreach (RigPart p in rig.parts) byName[p.name] = p;
            Sprite Part(string name)
            {
                RigPart p = byName[name];
                return LoadAiSprite("Operator/Operator_" + name, p.size[1] / ppu, new Vector2(p.pivot[0], p.pivot[1]));
            }
            Vector3 Offset(int[] from, int[] to) => new Vector3((to[0] - from[0]) / ppu, -(to[1] - from[1]) / ppu, 0f);

            var root = new GameObject("Operator_Rig");
            var group = root.AddComponent<SortingGroup>();
            var bones = new Dictionary<string, Transform>();
            SpriteRenderer head = null;
            foreach (RigPart p in rig.parts)
            {
                if (p.name.StartsWith("Head_")) continue; // face variants, swapped at runtime
                var go = new GameObject(p.name);
                bool top = string.IsNullOrEmpty(p.parent);
                go.transform.SetParent(top ? root.transform : bones[p.parent], false);
                go.transform.localPosition = Offset(top ? rig.feet : byName[p.parent].joint, p.joint);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = Part(p.name);
                sr.sortingOrder = p.order;
                bones[p.name] = go.transform;
                if (p.name == "Head") head = sr;
            }
            ApplyRestPose(bones);

            var animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = CreateOperatorController();
            var puppet = root.AddComponent<OperatorPuppet>();
            Set(puppet, "animator", animator);
            Set(puppet, "head", head);
            Set(puppet, "headOpen", head != null ? head.sprite : null);
            Set(puppet, "headBlink", byName.ContainsKey("Head_Blink") ? Part("Head_Blink") : null);
            Set(puppet, "headTalk", byName.ContainsKey("Head_Talk") ? Part("Head_Talk") : null);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, OperatorRigPrefab);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void ApplyRestPose(Dictionary<string, Transform> bones)
        {
            void Z(string n, float z) { if (bones.TryGetValue(n, out Transform t)) t.localRotation = Quaternion.Euler(0f, 0f, z); }
            Z("UpperArmL", ArmDown); Z("ForearmL", ForearmDown);
            Z("UpperArmR", -ArmDown); Z("ForearmR", -ForearmDown);
        }

        /// <summary>
        /// Puts the rig on a cabin person in place of its flat sprite. The sprite stays (disabled) so
        /// colliders, outline silhouettes and the dialogue portrait keep working.
        /// </summary>
        private static OperatorPuppet AttachOperatorRig(GameObject person)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(OperatorRigPrefab);
            if (prefab == null) return null;
            var flat = person.GetComponent<SpriteRenderer>();
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(prefab, person.transform);
            rig.transform.localPosition = Vector3.zero;
            rig.transform.localScale = Vector3.one;
            rig.GetComponent<SortingGroup>().sortingOrder = flat != null ? flat.sortingOrder : 0;
            if (flat != null) flat.enabled = false;
            var idle = person.GetComponent<HubCharacterIdle>();
            if (idle != null) Object.DestroyImmediate(idle); // the rig breathes on its own
            return rig.GetComponent<OperatorPuppet>();
        }

        // =============================================================== clips

        private delegate void Pose(float t, Dictionary<string, float> z, ref float breath);

        private static AnimatorController CreateOperatorController()
        {
            AnimationClip idle = BakeClip("Operator_Idle", 4f, true, (float t, Dictionary<string, float> z, ref float b) =>
            {
                float s = Mathf.Sin(t / 4f * Mathf.PI * 2f);
                b = Mathf.Sin(t / 2f * Mathf.PI * 2f);
                z["Legs/Torso"] = s * 1.2f;
                z["Legs/Torso/Head"] = Mathf.Sin(t / 4f * Mathf.PI * 2f + 1f) * 2f;
                z["Legs/Torso/UpperArmL"] = ArmDown + s * 1.5f;
                z["Legs/Torso/UpperArmR"] = -ArmDown + s * 1.5f;
                z["Legs/Torso/UpperArmL/ForearmL"] = ForearmDown + b * 1.5f;
                z["Legs/Torso/UpperArmR/ForearmR"] = -ForearmDown + b * 1.5f;
            });

            AnimationClip talk = BakeClip("Operator_Talk", 2f, true, (float t, Dictionary<string, float> z, ref float b) =>
            {
                float s = Mathf.Sin(t / 2f * Mathf.PI * 2f);
                float fast = Mathf.Sin(t / 0.5f * Mathf.PI * 2f);
                b = Mathf.Sin(t / 2f * Mathf.PI * 2f) * 0.6f;
                z["Legs/Torso"] = s * 1.5f;
                z["Legs/Torso/Head"] = fast * 2.5f - s * 1.5f;
                // Screen-left hand gestures outward and back; the other arm shifts a little.
                z["Legs/Torso/UpperArmL"] = ArmDown - 12f - s * 6f;
                z["Legs/Torso/UpperArmL/ForearmL"] = -24f - fast * 10f;
                z["Legs/Torso/UpperArmR"] = -ArmDown + 6f + s * 3f;
                z["Legs/Torso/UpperArmR/ForearmR"] = -ForearmDown;
            });

            AnimationClip wave = BakeClip("Operator_Wave", 2f, false, (float t, Dictionary<string, float> z, ref float b) =>
            {
                float up = Ease01(t / 0.35f) * (1f - Ease01((t - 1.6f) / 0.4f));
                float wag = Mathf.Sin((t - 0.35f) / 0.42f * Mathf.PI * 2f) * up;
                z["Legs/Torso"] = 2f * up;
                z["Legs/Torso/Head"] = -5f * up;
                z["Legs/Torso/UpperArmL"] = ArmDown;
                z["Legs/Torso/UpperArmL/ForearmL"] = ForearmDown;
                z["Legs/Torso/UpperArmR"] = Mathf.Lerp(-ArmDown, 146f, up);
                z["Legs/Torso/UpperArmR/ForearmR"] = Mathf.Lerp(-ForearmDown, 49f, up) + wag * 22f;
            });

            // Reaches right for the lever, yanks it down, settles.
            AnimationClip pull = BakeClip("Operator_Pull", 1.1f, false, (float t, Dictionary<string, float> z, ref float b) =>
            {
                float reach = Ease01(t / 0.25f);
                float yank = Ease01((t - 0.3f) / 0.2f);
                float back = Ease01((t - 0.75f) / 0.35f);
                float arm = Mathf.Lerp(-ArmDown, 12f, reach);
                arm = Mathf.Lerp(arm, 22f, yank);
                arm = Mathf.Lerp(arm, -ArmDown, back);
                z["Legs/Torso"] = Mathf.Lerp(0f, -4f, reach) * (1f - back) - 2f * yank * (1f - back);
                z["Legs/Torso/Head"] = 3f * yank * (1f - back);
                z["Legs/Torso/UpperArmL"] = ArmDown - 4f * reach * (1f - back);
                z["Legs/Torso/UpperArmL/ForearmL"] = ForearmDown;
                z["Legs/Torso/UpperArmR"] = arm;
                z["Legs/Torso/UpperArmR/ForearmR"] = Mathf.Lerp(-ForearmDown, 10f, reach * (1f - back));
            });

            string path = OperatorAnimDir + "/Operator.controller";
            AssetDatabase.DeleteAsset(path);
            AnimatorController c = AnimatorController.CreateAnimatorControllerAtPath(path);
            c.AddParameter("Wave", AnimatorControllerParameterType.Trigger);
            c.AddParameter("Pull", AnimatorControllerParameterType.Trigger);
            c.AddParameter("Talking", AnimatorControllerParameterType.Bool);
            AnimatorStateMachine sm = c.layers[0].stateMachine;
            AnimatorState sIdle = sm.AddState("Idle"); sIdle.motion = idle;
            AnimatorState sTalk = sm.AddState("Talk"); sTalk.motion = talk;
            AnimatorState sWave = sm.AddState("Wave"); sWave.motion = wave;
            AnimatorState sPull = sm.AddState("Pull"); sPull.motion = pull;
            sm.defaultState = sIdle;

            AnimatorStateTransition T(AnimatorState from, AnimatorState to, float duration, bool exit)
            {
                AnimatorStateTransition tr = from.AddTransition(to);
                tr.duration = duration;
                tr.hasExitTime = exit;
                tr.exitTime = 0.95f;
                return tr;
            }
            T(sIdle, sTalk, 0.2f, false).AddCondition(AnimatorConditionMode.If, 0f, "Talking");
            T(sTalk, sIdle, 0.25f, false).AddCondition(AnimatorConditionMode.IfNot, 0f, "Talking");
            T(sWave, sIdle, 0.15f, true);
            T(sPull, sIdle, 0.15f, true);
            foreach ((string trigger, AnimatorState state) in new[] { ("Wave", sWave), ("Pull", sPull) })
            {
                AnimatorStateTransition any = sm.AddAnyStateTransition(state);
                any.duration = 0.12f;
                any.canTransitionToSelf = false;
                any.AddCondition(AnimatorConditionMode.If, 0f, trigger);
            }
            EditorUtility.SetDirty(c);
            return c;
        }

        private static float Ease01(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }

        /// <summary>Samples a pose function into Z-rotation curves for every bone (+ torso breathing scale).</summary>
        private static AnimationClip BakeClip(string name, float length, bool loop, Pose pose)
        {
            string path = $"{OperatorAnimDir}/{name}.anim";
            AssetDatabase.DeleteAsset(path);
            var clip = new AnimationClip { name = name, frameRate = 30f };
            const float step = 1f / 15f;
            int samples = Mathf.CeilToInt(length / step);
            var curves = new Dictionary<string, AnimationCurve>();
            foreach (string b in OperatorBones) curves[b] = new AnimationCurve();
            var breathX = new AnimationCurve();
            var breathY = new AnimationCurve();
            var z = new Dictionary<string, float>();
            for (int i = 0; i <= samples; i++)
            {
                float t = Mathf.Min(i * step, length);
                if (loop && i == samples) t = 0f; // last key matches the first so the loop is seamless
                z.Clear();
                float breath = 0f;
                pose(t, z, ref breath);
                float time = Mathf.Min(i * step, length);
                foreach (string b in OperatorBones) curves[b].AddKey(time, z.TryGetValue(b, out float v) ? v : 0f);
                breathX.AddKey(time, 1f - breath * 0.005f);
                breathY.AddKey(time, 1f + breath * 0.012f);
            }
            void Bind(string bone, string prop, AnimationCurve curve)
            {
                for (int k = 0; k < curve.length; k++) curve.SmoothTangents(k, 0f);
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(bone, typeof(Transform), prop), curve);
            }
            foreach (string b in OperatorBones)
            {
                Bind(b, "localEulerAnglesRaw.x", AnimationCurve.Constant(0f, length, 0f));
                Bind(b, "localEulerAnglesRaw.y", AnimationCurve.Constant(0f, length, 0f));
                Bind(b, "localEulerAnglesRaw.z", curves[b]);
            }
            Bind("Legs/Torso", "m_LocalScale.x", breathX);
            Bind("Legs/Torso", "m_LocalScale.y", breathY);
            Bind("Legs/Torso", "m_LocalScale.z", AnimationCurve.Constant(0f, length, 1f));

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }
    }
}
