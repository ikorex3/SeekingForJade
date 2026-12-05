#if UNITY_EDITOR
using SeekingForJade.Economy;
using SeekingForJade.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace SeekingForJade.Editor
{
    public static class Milestone6AnimationSetup
    {
        private const string AnimRoot = "Assets/Blink/Art/Animations/Animations_Starter_Pack";
        private const string UpperBodyMaskPath = "Assets/Settings/UpperBodyMask.mask";
        private const string PlayerControllerPath = "Assets/Settings/PlayerAnimatorController.controller";
        private const string TraderControllerPath = "Assets/Models/Characters/Trader_Character/TraderAnimatorController.controller";
        private const string TorchConeMaterialPath = "Assets/Materials/M_TorchBeamCone.mat";

        [MenuItem("SeekingForJade/Setup Milestone 6 (Multiplayer Animations & Master Chen)")]
        public static void SetupMilestone6Menu()
        {
            SetupMilestone6();
            AudioAssetGenerator.GenerateAndWireAllAudio();

            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.IsValid())
            {
                EditorSceneManager.MarkSceneDirty(activeScene);
                EditorSceneManager.SaveScene(activeScene);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("<color=green><b>[SeekingForJade]</b></color> Milestone 6 animations, third-person torch beam, and Master Chen NPC configured!");
        }

        public static void SetupMilestone6()
        {
            BuildAnimatorAssets();
            WirePlayerPrefabVisuals();
            WireMasterChenInScene();
        }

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

        private static void WirePlayerPrefabVisuals()
        {
            const string playerPath = "Assets/Player.prefab";
            GameObject playerRoot = PrefabUtility.LoadPrefabContents(playerPath);
            if (playerRoot == null) return;

            RuntimeAnimatorController playerCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(PlayerControllerPath);
            Transform thirdPersonTf = playerRoot.transform.Find("ThirdPersonAvatar");
            if (thirdPersonTf != null)
            {
                Animator anim = thirdPersonTf.GetComponentInChildren<Animator>(true);
                if (anim != null && playerCtrl != null)
                {
                    anim.runtimeAnimatorController = playerCtrl;
                    anim.applyRootMotion = false;
                    EditorUtility.SetDirty(anim);
                }

                Transform rightHand = (anim != null && anim.isHuman)
                    ? anim.GetBoneTransform(HumanBodyBones.RightHand)
                    : FindChildRecursive(thirdPersonTf, "RightHand");

                if (rightHand != null)
                {
                    Transform existingTorch = rightHand.Find("ThirdPersonTorch");
                    if (existingTorch != null)
                    {
                        Object.DestroyImmediate(existingTorch.gameObject);
                    }

                    GameObject torchRoot = new GameObject("ThirdPersonTorch");
                    torchRoot.transform.SetParent(rightHand, false);
                    torchRoot.transform.localPosition = new Vector3(0f, 0.06f, 0.03f);
                    torchRoot.transform.localRotation = Quaternion.identity;

                    Material metalMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/M_Stylized_Metal.mat");
                    Material brassMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/M_Stylized_Gold.mat");
                    Material coneMat = EnsureTorchConeMaterial();

                    // Compact steel body & brass bezel protruding along palm forward
                    GameObject barrel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    barrel.name = "TorchBody";
                    barrel.transform.SetParent(torchRoot.transform, false);
                    barrel.transform.localPosition = new Vector3(0f, 0.04f, 0.05f);
                    barrel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    barrel.transform.localScale = new Vector3(0.045f, 0.085f, 0.045f);
                    RemoveCollider(barrel);
                    if (metalMat != null) barrel.GetComponent<MeshRenderer>().sharedMaterial = metalMat;

                    GameObject bezel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    bezel.name = "TorchBezel";
                    bezel.transform.SetParent(torchRoot.transform, false);
                    bezel.transform.localPosition = new Vector3(0f, 0.04f, 0.13f);
                    bezel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    bezel.transform.localScale = new Vector3(0.058f, 0.022f, 0.058f);
                    RemoveCollider(bezel);
                    if (brassMat != null) bezel.GetComponent<MeshRenderer>().sharedMaterial = brassMat;

                    GameObject lightObj = new GameObject("ThirdPersonTorchSpot");
                    lightObj.transform.SetParent(torchRoot.transform, false);
                    lightObj.transform.localPosition = new Vector3(0f, 0.04f, 0.16f);
                    lightObj.transform.localRotation = Quaternion.identity;
                    Light spot = lightObj.AddComponent<Light>();
                    spot.type = LightType.Spot;
                    spot.range = 5.2f;
                    spot.spotAngle = 32f;
                    spot.innerSpotAngle = 16f;
                    spot.intensity = 3.8f;
                    spot.color = new Color(1f, 0.87f, 0.58f);
                    spot.shadows = LightShadows.None;
                    spot.enabled = false;

                    GameObject coneObj = new GameObject("TorchBeamCone");
                    coneObj.transform.SetParent(torchRoot.transform, false);
                    coneObj.transform.localPosition = new Vector3(0f, 0.04f, 0.16f);
                    coneObj.transform.localRotation = Quaternion.identity;
                    MeshFilter coneMf = coneObj.AddComponent<MeshFilter>();
                    coneMf.sharedMesh = EnsureTorchConeMeshAsset();
                    MeshRenderer coneMr = coneObj.AddComponent<MeshRenderer>();
                    coneMr.sharedMaterial = coneMat;
                    coneMr.shadowCastingMode = ShadowCastingMode.Off;
                    coneMr.receiveShadows = false;
                    coneMr.enabled = false;

                    PlayerVisuals visuals = playerRoot.GetComponent<PlayerVisuals>();
                    if (visuals != null)
                    {
                        SerializedObject so = new SerializedObject(visuals);
                        so.FindProperty("thirdPersonTorchRoot").objectReferenceValue = torchRoot;
                        so.FindProperty("thirdPersonTorchLight").objectReferenceValue = spot;
                        so.FindProperty("thirdPersonTorchConeRenderer").objectReferenceValue = coneMr;
                        so.ApplyModifiedProperties();
                    }
                }
            }

            PrefabUtility.SaveAsPrefabAsset(playerRoot, playerPath);
            PrefabUtility.UnloadPrefabContents(playerRoot);
        }

        private static void WireMasterChenInScene()
        {
            RuntimeAnimatorController traderCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(TraderControllerPath);
            GameObject masterChenObj = GameObject.Find("MasterChenNPC");
            if (masterChenObj == null) return;

            Animator anim = masterChenObj.GetComponentInChildren<Animator>(true);
            if (anim != null && traderCtrl != null)
            {
                anim.runtimeAnimatorController = traderCtrl;
                anim.applyRootMotion = false;
                EditorUtility.SetDirty(anim);
            }

            MasterChenAnimator chenAnim = masterChenObj.GetComponent<MasterChenAnimator>();
            if (chenAnim == null)
            {
                chenAnim = masterChenObj.AddComponent<MasterChenAnimator>();
            }
            EditorUtility.SetDirty(chenAnim);

            JadeTraderNPC traderNpc = Object.FindAnyObjectByType<JadeTraderNPC>();
            if (traderNpc != null)
            {
                SerializedObject so = new SerializedObject(traderNpc);
                so.FindProperty("merchantAnimator").objectReferenceValue = chenAnim;
                so.ApplyModifiedProperties();
            }
        }

        private static Material EnsureTorchConeMaterial()
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(TorchConeMaterialPath);
            if (mat == null)
            {
                Shader particlesUnlit = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (particlesUnlit == null) particlesUnlit = Shader.Find("Universal Render Pipeline/Unlit");
                mat = new Material(particlesUnlit);
                AssetDatabase.CreateAsset(mat, TorchConeMaterialPath);
            }
            else
            {
                Shader particlesUnlit = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (particlesUnlit != null && mat.shader != particlesUnlit)
                {
                    mat.shader = particlesUnlit;
                }
            }

            mat.SetFloat("_Surface", 1f); // Transparent
            mat.SetFloat("_Blend", 2f);   // Additive soft volumetric glow
            mat.SetFloat("_ColorMode", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.One);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_Cull", (float)CullMode.Off);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetColor("_BaseColor", new Color(1.0f, 0.87f, 0.58f, 0.16f));
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = 3000;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Mesh EnsureTorchConeMeshAsset()
        {
            const string meshPath = "Assets/Settings/TorchBeamConeMesh.asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (existing != null)
            {
                AssetDatabase.DeleteAsset(meshPath);
            }

            Mesh created = BuildBeamConeMesh(1.85f, 0.03f, 0.48f, 14);
            AssetDatabase.CreateAsset(created, meshPath);
            AssetDatabase.SaveAssets();
            return created;
        }

        private static Mesh BuildBeamConeMesh(float length, float nearRadius, float farRadius, int segments)
        {
            Mesh mesh = new Mesh { name = "TorchBeamConeMesh" };
            int vertCount = (segments + 1) * 2;
            Vector3[] verts = new Vector3[vertCount];
            Color[] colors = new Color[vertCount];

            for (int i = 0; i <= segments; i++)
            {
                float angle = (float)i / segments * Mathf.PI * 2f;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);

                verts[i] = new Vector3(cos * nearRadius, sin * nearRadius, 0f);
                verts[i + segments + 1] = new Vector3(cos * farRadius, sin * farRadius, length);
                colors[i] = new Color(1f, 1f, 1f, 1f);
                colors[i + segments + 1] = new Color(1f, 1f, 1f, 0f);
            }

            int[] tris = new int[segments * 6];
            int t = 0;
            for (int i = 0; i < segments; i++)
            {
                int a = i;
                int b = i + 1;
                int c = i + segments + 1;
                int d = i + segments + 2;

                tris[t++] = a;
                tris[t++] = c;
                tris[t++] = b;

                tris[t++] = b;
                tris[t++] = c;
                tris[t++] = d;
            }

            mesh.vertices = verts;
            mesh.colors = colors;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            return mesh;
        }

        private static Transform FindChildRecursive(Transform root, string targetName)
        {
            if (root.name == targetName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform hit = FindChildRecursive(root.GetChild(i), targetName);
                if (hit != null) return hit;
            }
            return null;
        }

        private static void RemoveCollider(GameObject go)
        {
            if (go.TryGetComponent<Collider>(out var col))
            {
                Object.DestroyImmediate(col);
            }
        }
    }
}
#endif
