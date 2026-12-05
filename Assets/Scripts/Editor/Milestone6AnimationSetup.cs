#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace SeekingForJade.Editor
{
    public static class Milestone6AnimationSetup
    {
        private const string AnimRoot = "Assets/Blink/Art/Animations/Animations_Starter_Pack";
        private const string UpperBodyMaskPath = "Assets/Settings/UpperBodyMask.mask";
        private const string PlayerControllerPath = "Assets/Settings/PlayerAnimatorController.controller";
        private const string TraderControllerPath = "Assets/Models/Characters/Trader_Character/TraderAnimatorController.controller";

        [MenuItem("SeekingForJade/Setup Milestone 6 (Build Animator Assets)")]
        public static void BuildAnimatorAssetsMenu()
        {
            BuildAnimatorAssets();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("<color=green><b>[SeekingForJade]</b></color> Built UpperBodyMask, PlayerAnimatorController, and TraderAnimatorController cleanly!");
        }

        public static void BuildAnimatorAssets()
        {
            AvatarMask upperMask = BuildUpperBodyMask();
            BuildPlayerAnimatorController(upperMask);
            BuildTraderAnimatorController();
        }

        private static AvatarMask BuildUpperBodyMask()
        {
            AvatarMask mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(UpperBodyMaskPath);
            if (mask == null)
            {
                mask = new AvatarMask();
                AssetDatabase.CreateAsset(mask, UpperBodyMaskPath);
            }

            // Enable torso, head, and arms; leave root and legs free for Base Layer locomotion
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Root, false);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Body, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Head, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftLeg, false);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightLeg, false);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFingers, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFingers, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFootIK, false);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFootIK, false);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftHandIK, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightHandIK, true);

            EditorUtility.SetDirty(mask);
            return mask;
        }

        private static void BuildPlayerAnimatorController(AvatarMask upperMask)
        {
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(PlayerControllerPath);

            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("MoveX", AnimatorControllerParameterType.Float);
            controller.AddParameter("MoveZ", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsSprinting", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsCarrying", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsWorking", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Mining", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Throw", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Interact", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("EmoteCelebrate", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("EmotePoint", AnimatorControllerParameterType.Trigger);

            AnimatorControllerParameter[] paramArray = controller.parameters;
            for (int i = 0; i < paramArray.Length; i++)
            {
                if (paramArray[i].name == "IsGrounded")
                {
                    paramArray[i].defaultBool = true;
                }
            }
            controller.parameters = paramArray;

            // --- Layer 0: Base Locomotion, Jump & Actions ---
            AnimatorStateMachine baseSm = controller.layers[0].stateMachine;
            AnimatorState locomotionState = controller.CreateBlendTreeInController("Locomotion", out BlendTree locTree, 0);
            locTree.name = "LocomotionBlendTree";
            locTree.blendType = BlendTreeType.FreeformDirectional2D;
            locTree.blendParameter = "MoveX";
            locTree.blendParameterY = "MoveZ";

            AnimationClip idleClip = LoadFbxClip($"{AnimRoot}/Movement/Idle.fbx", "Idle");
            AnimationClip runFwdClip = LoadFbxClip($"{AnimRoot}/Movement/RunForward.fbx", "RunForward");
            AnimationClip sprintClip = LoadFbxClip($"{AnimRoot}/Movement/Sprint.fbx", "Sprint");
            AnimationClip runBackClip = LoadFbxClip($"{AnimRoot}/Movement/RunBackward.fbx", "RunBackward");
            AnimationClip strafeLeftClip = LoadFbxClip($"{AnimRoot}/Movement/StrafeLeft.fbx", "StrafeLeft");
            AnimationClip strafeRightClip = LoadFbxClip($"{AnimRoot}/Movement/StrafeRight.fbx", "StrafeRight");

            AddMotionIfNotNull(locTree, idleClip, new Vector2(0f, 0f));
            AddMotionIfNotNull(locTree, runFwdClip, new Vector2(0f, 1f));
            AddMotionIfNotNull(locTree, sprintClip, new Vector2(0f, 1.6f));
            AddMotionIfNotNull(locTree, runBackClip, new Vector2(0f, -1f));
            AddMotionIfNotNull(locTree, strafeLeftClip, new Vector2(-1f, 0f));
            AddMotionIfNotNull(locTree, strafeRightClip, new Vector2(1f, 0f));

            baseSm.defaultState = locomotionState;

            // Jump & Fall loop
            AnimationClip jumpUpClip = LoadFbxClip($"{AnimRoot}/Movement/Jumps.fbx", "Jump_Up");
            AnimationClip fallingClip = LoadFbxClip($"{AnimRoot}/Movement/FallingLoop.fbx", "FallingLoop");

            AnimatorState jumpState = baseSm.AddState("JumpStart", new Vector3(480f, -40f, 0f));
            jumpState.motion = jumpUpClip != null ? jumpUpClip : fallingClip;

            AnimatorState fallState = baseSm.AddState("Falling", new Vector3(480f, 50f, 0f));
            fallState.motion = fallingClip;

            AnimatorStateTransition locToJump = locomotionState.AddTransition(jumpState);
            locToJump.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGrounded");
            locToJump.hasExitTime = false;
            locToJump.duration = 0.08f;

            AnimatorStateTransition jumpToFall = jumpState.AddTransition(fallState);
            jumpToFall.hasExitTime = true;
            jumpToFall.exitTime = 0.72f;
            jumpToFall.duration = 0.12f;

            AnimatorStateTransition jumpToLoc = jumpState.AddTransition(locomotionState);
            jumpToLoc.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
            jumpToLoc.hasExitTime = false;
            jumpToLoc.duration = 0.12f;

            AnimatorStateTransition fallToLoc = fallState.AddTransition(locomotionState);
            fallToLoc.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
            fallToLoc.hasExitTime = false;
            fallToLoc.duration = 0.12f;

            // AnyState triggered action & emote one-shots
            AddOneShotTriggerState(baseSm, locomotionState, "Mining", "Mining", LoadFbxClip($"{AnimRoot}/Gathering/MiningLoop.fbx", "MiningLoop"), 1.15f, new Vector3(240f, 150f, 0f));
            AddOneShotTriggerState(baseSm, locomotionState, "Throw", "Throw", LoadFbxClip($"{AnimRoot}/Combat/MeleeAttack_OneHanded.fbx", "MeleeAttack_OneHanded"), 1.25f, new Vector3(240f, 215f, 0f));
            AddOneShotTriggerState(baseSm, locomotionState, "Interact", "Interact", LoadFbxClip($"{AnimRoot}/Gathering/Gathering.fbx", "Gathering"), 1.55f, new Vector3(240f, 280f, 0f));
            AddOneShotTriggerState(baseSm, locomotionState, "EmoteCelebrate", "EmoteCelebrate", LoadFbxClip($"{AnimRoot}/Combat/Buff.fbx", "Buff"), 1.1f, new Vector3(240f, 345f, 0f));
            AddOneShotTriggerState(baseSm, locomotionState, "EmotePoint", "EmotePoint", LoadFbxClip($"{AnimRoot}/Combat/SpellCast.fbx", "SpellCast"), 1.0f, new Vector3(240f, 410f, 0f));

            // --- Layer 1: UpperBody Sustained Poses (Carry & Workstation Hold) ---
            AnimatorStateMachine upperSm = new AnimatorStateMachine
            {
                name = "UpperBody",
                hideFlags = HideFlags.HideInHierarchy
            };
            AssetDatabase.AddObjectToAsset(upperSm, PlayerControllerPath);

            AnimatorControllerLayer upperLayer = new AnimatorControllerLayer
            {
                name = "UpperBody",
                avatarMask = upperMask,
                blendingMode = AnimatorLayerBlendingMode.Override,
                defaultWeight = 1f,
                stateMachine = upperSm
            };
            controller.AddLayer(upperLayer);

            AnimatorState emptyUpper = upperSm.AddState("Empty", new Vector3(200f, 40f, 0f));
            emptyUpper.motion = null;
            upperSm.defaultState = emptyUpper;

            AnimatorState carryingState = upperSm.AddState("Carrying", new Vector3(460f, -20f, 0f));
            carryingState.motion = LoadFbxClip($"{AnimRoot}/Combat/BlockingLoop.fbx", "BlockingLoop");

            AnimatorState workingState = upperSm.AddState("Working", new Vector3(460f, 100f, 0f));
            workingState.motion = LoadFbxClip($"{AnimRoot}/Combat/CastingLoop.fbx", "CastingLoop");

            AnimatorStateTransition emptyToCarry = emptyUpper.AddTransition(carryingState);
            emptyToCarry.AddCondition(AnimatorConditionMode.If, 0f, "IsCarrying");
            emptyToCarry.hasExitTime = false;
            emptyToCarry.duration = 0.14f;

            AnimatorStateTransition carryToEmpty = carryingState.AddTransition(emptyUpper);
            carryToEmpty.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsCarrying");
            carryToEmpty.hasExitTime = false;
            carryToEmpty.duration = 0.14f;

            AnimatorStateTransition emptyToWork = emptyUpper.AddTransition(workingState);
            emptyToWork.AddCondition(AnimatorConditionMode.If, 0f, "IsWorking");
            emptyToWork.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsCarrying");
            emptyToWork.hasExitTime = false;
            emptyToWork.duration = 0.15f;

            AnimatorStateTransition workToEmpty = workingState.AddTransition(emptyUpper);
            workToEmpty.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsWorking");
            workToEmpty.hasExitTime = false;
            workToEmpty.duration = 0.15f;

            AnimatorStateTransition workToCarry = workingState.AddTransition(carryingState);
            workToCarry.AddCondition(AnimatorConditionMode.If, 0f, "IsCarrying");
            workToCarry.hasExitTime = false;
            workToCarry.duration = 0.12f;

            EditorUtility.SetDirty(controller);
        }

        private static void BuildTraderAnimatorController()
        {
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(TraderControllerPath);

            controller.AddParameter("Greet", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Appraise", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Celebrate", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;

            AnimatorState idleState = sm.AddState("Idle", new Vector3(220f, 40f, 0f));
            idleState.motion = LoadFbxClip($"{AnimRoot}/Movement/Idle.fbx", "Idle");
            sm.defaultState = idleState;

            AddOneShotTriggerState(sm, idleState, "Greet", "Greet", LoadFbxClip($"{AnimRoot}/Combat/SpellCast.fbx", "SpellCast"), 1.05f, new Vector3(480f, -20f, 0f));
            AddOneShotTriggerState(sm, idleState, "Appraise", "Appraise", LoadFbxClip($"{AnimRoot}/Gathering/Gathering.fbx", "Gathering"), 1.20f, new Vector3(480f, 60f, 0f));
            AddOneShotTriggerState(sm, idleState, "Celebrate", "Celebrate", LoadFbxClip($"{AnimRoot}/Combat/Buff.fbx", "Buff"), 1.05f, new Vector3(480f, 140f, 0f));

            EditorUtility.SetDirty(controller);
        }

        private static void AddOneShotTriggerState(
            AnimatorStateMachine sm,
            AnimatorState returnState,
            string stateName,
            string triggerName,
            AnimationClip clip,
            float speed,
            Vector3 nodePos)
        {
            AnimatorState state = sm.AddState(stateName, nodePos);
            state.motion = clip;
            state.speed = speed;

            AnimatorStateTransition anyToState = sm.AddAnyStateTransition(state);
            anyToState.AddCondition(AnimatorConditionMode.If, 0f, triggerName);
            anyToState.hasExitTime = false;
            anyToState.canTransitionToSelf = true;
            anyToState.duration = 0.10f;

            AnimatorStateTransition backToIdle = state.AddTransition(returnState);
            backToIdle.hasExitTime = true;
            backToIdle.exitTime = 0.86f;
            backToIdle.duration = 0.18f;
        }

        private static void AddMotionIfNotNull(BlendTree tree, AnimationClip clip, Vector2 pos)
        {
            if (clip != null)
            {
                tree.AddChild(clip, pos);
            }
        }

        private static AnimationClip LoadFbxClip(string fbxPath, string preferredClipName)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            AnimationClip fallback = null;
            for (int i = 0; i < assets.Length; i++)
            {
                AnimationClip clip = assets[i] as AnimationClip;
                if (clip == null || clip.name.StartsWith("__preview__")) continue;
                if (clip.name == "tpose") continue;

                if (fallback == null) fallback = clip;
                if (clip.name == preferredClipName) return clip;
            }
            return fallback;
        }
    }
}
#endif
