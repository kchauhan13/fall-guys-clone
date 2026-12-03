using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Tumble.Editor
{
    // Authors the air poses as humanoid .anim clips straight from muscle values (SPEC-012, SPEC-013).
    // Each pose starts from the Idle clip's first frame, so root height, hands and fingers match the rest
    // of the set, and only the listed body muscles change. Muscle signs, measured on SK_Runner:
    // Arm Down-Up +1 raises the arm, Arm Front-Back -1 swings it forward, Forearm/Lower Leg Stretch -1 bends,
    // Upper Leg Front-Back -1 lifts the knee forward, Upper Leg In-Out +1 spreads the legs.
    // An FBX clip with real curves always wins over these, so a better download replaces them.
    public static class RunnerPoseClips
    {
        const float ClipLength = 0.5f;

        static readonly Dictionary<string, Dictionary<string, float>> Poses =
            new Dictionary<string, Dictionary<string, float>>
            {
                // Springing up: one arm punches the sky, the lead knee drives up, the other leg trails.
                ["JumpRise"] = new Dictionary<string, float>
                {
                    ["Left Arm Down-Up"] = 0.9f, ["Left Arm Front-Back"] = -0.3f, ["Left Forearm Stretch"] = 0.8f,
                    ["Right Arm Down-Up"] = 0.2f, ["Right Arm Front-Back"] = 0.5f, ["Right Forearm Stretch"] = 0.3f,
                    ["Left Upper Leg Front-Back"] = -0.9f, ["Left Lower Leg Stretch"] = -0.9f,
                    ["Right Upper Leg Front-Back"] = 0.3f, ["Right Lower Leg Stretch"] = 0.6f,
                },
                // Hanging at the top: arms out for balance, both knees lightly tucked.
                ["JumpApex"] = new Dictionary<string, float>
                {
                    ["Left Arm Down-Up"] = 0.5f, ["Left Arm Front-Back"] = 0f, ["Left Forearm Stretch"] = 0.5f,
                    ["Right Arm Down-Up"] = 0.5f, ["Right Arm Front-Back"] = 0f, ["Right Forearm Stretch"] = 0.5f,
                    ["Left Upper Leg Front-Back"] = -0.5f, ["Left Lower Leg Stretch"] = -0.6f, ["Left Upper Leg In-Out"] = 0.3f,
                    ["Right Upper Leg Front-Back"] = -0.5f, ["Right Lower Leg Stretch"] = -0.6f, ["Right Upper Leg In-Out"] = 0.3f,
                },
                // Coming down: arms up, legs reaching for the ground.
                ["JumpFall"] = new Dictionary<string, float>
                {
                    ["Left Arm Down-Up"] = 0.8f, ["Left Arm Front-Back"] = -0.2f, ["Left Forearm Stretch"] = 0.6f,
                    ["Right Arm Down-Up"] = 0.8f, ["Right Arm Front-Back"] = -0.2f, ["Right Forearm Stretch"] = 0.6f,
                    ["Left Upper Leg Front-Back"] = -0.15f, ["Left Lower Leg Stretch"] = 0.4f, ["Left Upper Leg In-Out"] = 0.4f,
                    ["Right Upper Leg Front-Back"] = -0.15f, ["Right Lower Leg Stretch"] = 0.4f, ["Right Upper Leg In-Out"] = 0.4f,
                },
                // Triple jump tuck: balled up, arms hugging the knees.
                ["Flip"] = new Dictionary<string, float>
                {
                    ["Left Arm Down-Up"] = -0.1f, ["Left Arm Front-Back"] = -0.8f, ["Left Forearm Stretch"] = -0.9f,
                    ["Right Arm Down-Up"] = -0.1f, ["Right Arm Front-Back"] = -0.8f, ["Right Forearm Stretch"] = -0.9f,
                    ["Left Upper Leg Front-Back"] = -1f, ["Left Lower Leg Stretch"] = -1f, ["Left Upper Leg In-Out"] = 0.2f,
                    ["Right Upper Leg Front-Back"] = -1f, ["Right Lower Leg Stretch"] = -1f, ["Right Upper Leg In-Out"] = 0.2f,
                },
            };

        [MenuItem("Tumble/Author Runner Air Poses")]
        public static void AuthorAll()
        {
            AnimationClip idle = AssetDatabase.LoadAllAssetsAtPath(RunnerAssetPostprocessor.ClipPath("Idle"))
                .OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
            if (idle == null)
            {
                Debug.LogError("[Tumble] A_Runner_Idle.fbx is needed as the base pose for the air poses.");
                return;
            }

            // Every Animator-typed curve on Idle: root position and rotation plus every muscle.
            var baseValues = new Dictionary<string, float>();
            foreach (EditorCurveBinding b in AnimationUtility.GetCurveBindings(idle))
            {
                if (b.type != typeof(Animator) || !string.IsNullOrEmpty(b.path))
                    continue;
                AnimationCurve curve = AnimationUtility.GetEditorCurve(idle, b);
                if (curve != null)
                    baseValues[b.propertyName] = curve.Evaluate(0f);
            }

            var known = new HashSet<string>(HumanTrait.MuscleName);
            foreach (var pose in Poses)
            {
                foreach (string muscle in pose.Value.Keys)
                {
                    if (!known.Contains(muscle))
                    {
                        Debug.LogError($"[Tumble] Unknown muscle '{muscle}' in pose {pose.Key}.");
                        return;
                    }
                }
                Write(pose.Key, baseValues, pose.Value);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[Tumble] Authored air poses: {string.Join(", ", Poses.Keys)} ({baseValues.Count} curves each).");
        }

        static void Write(string name, Dictionary<string, float> baseValues, Dictionary<string, float> overrides)
        {
            string path = RunnerAssetPostprocessor.AnimPath(name);
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip { name = "A_Runner_" + name };
                AssetDatabase.CreateAsset(clip, path);
            }
            clip.ClearCurves();

            foreach (var kv in baseValues)
            {
                float value = overrides.TryGetValue(kv.Key, out float v) ? v : kv.Value;
                var binding = EditorCurveBinding.FloatCurve("", typeof(Animator), kv.Key);
                AnimationUtility.SetEditorCurve(clip, binding, AnimationCurve.Constant(0f, ClipLength, value));
            }

            // Same root rules as the imported clips: rotation and height baked, travel discarded.
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            settings.loopBlendOrientation = true;
            settings.keepOriginalOrientation = false;
            settings.loopBlendPositionY = true;
            settings.keepOriginalPositionY = true;
            settings.loopBlendPositionXZ = false;
            settings.keepOriginalPositionXZ = false;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
        }
    }
}
