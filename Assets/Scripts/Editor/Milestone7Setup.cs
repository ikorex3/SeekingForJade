#if UNITY_EDITOR
using SeekingForJade.Economy;
using SeekingForJade.Player;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SeekingForJade.Editor
{
    /// <summary>
    /// Editor utility that configures Milestone 7 assets and scene objects:
    /// wires ShopCameraController onto Player.prefab and builds the low-poly QuestBoardStation in SampleScene.
    /// </summary>
    public static class Milestone7Setup
    {
        [MenuItem("SeekingForJade/Setup Milestone 7 (Shop Camera & Quest Board)")]
        public static void SetupMilestone7AndAudio()
        {
            SetupMilestone7();
            AudioAssetGenerator.GenerateAndWireAllAudio();

            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.IsValid())
            {
                EditorSceneManager.MarkSceneDirty(activeScene);
                EditorSceneManager.SaveScene(activeScene);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("<color=green><b>[SeekingForJade]</b></color> Milestone 7 ShopCameraController & QuestBoardStation configured!");
        }

        public static void SetupMilestone7()
        {
            EnsureShopCameraOnPlayerPrefab();

            Material woodMat = LoadMaterial("Assets/Materials/M_Stylized_Wood.mat", new Color(0.42f, 0.28f, 0.18f), 0.22f, 0f);
            Material darkWoodMat = LoadMaterial("Assets/Materials/M_Dark_Floor.mat", new Color(0.27f, 0.18f, 0.13f), 0.20f, 0f);
            Material roofMat = LoadMaterial("Assets/Materials/M_Stylized_Roof.mat", new Color(0.52f, 0.26f, 0.16f), 0.20f, 0f);
            Material brassMat = LoadMaterial("Assets/Materials/M_Stylized_Gold.mat", new Color(0.55f, 0.46f, 0.04f), 0.58f, 0.55f);
            Material canopyMat = LoadMaterial("Assets/Materials/M_Stylized_EmeraldCanopy.mat", new Color(0.10f, 0.29f, 0.21f), 0.26f, 0f);
            Material lanternMat = LoadMaterial("Assets/Materials/M_Stylized_Lantern.mat", new Color(0.80f, 0.58f, 0.24f), 0.35f, 0.10f);
            Material parchmentMat = EnsureUrpLitMaterial("Assets/Materials/M_QuestParchment.mat", new Color(0.74f, 0.66f, 0.48f), 0.15f, 0f);

            BuildQuestBoardStation(
                new Vector3(-5.85f, 0f, -2.95f),
                Quaternion.Euler(0f, 52f, 0f),
                woodMat,
                darkWoodMat,
                roofMat,
                brassMat,
                canopyMat,
                lanternMat,
                parchmentMat
            );
        }

        private static void EnsureShopCameraOnPlayerPrefab()
        {
            const string playerPath = "Assets/Player.prefab";
            GameObject playerRoot = PrefabUtility.LoadPrefabContents(playerPath);
            if (playerRoot == null)
            {
                Debug.LogWarning("[Milestone7Setup] Could not load Assets/Player.prefab.");
                return;
            }

            if (playerRoot.GetComponent<ShopCameraController>() == null)
            {
                playerRoot.AddComponent<ShopCameraController>();
            }

            PrefabUtility.SaveAsPrefabAsset(playerRoot, playerPath);
            PrefabUtility.UnloadPrefabContents(playerRoot);
        }

        private static void BuildQuestBoardStation(
            Vector3 pos,
            Quaternion rot,
            Material woodMat,
            Material darkWoodMat,
            Material roofMat,
            Material brassMat,
            Material canopyMat,
            Material lanternMat,
            Material parchmentMat)
        {
            GameObject existing = GameObject.Find("QuestBoardStation");
            if (existing != null) Object.DestroyImmediate(existing);

            GameObject root = new GameObject("QuestBoardStation");
            root.transform.position = pos;
            root.transform.rotation = rot;

            // Ground sill beams & brass anchor collars
            CreatePart(PrimitiveType.Cube, "BaseSill_Main", root.transform, new Vector3(0f, 0.08f, 0f), Quaternion.identity, new Vector3(1.96f, 0.16f, 0.48f), darkWoodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "PostCollar_L", root.transform, new Vector3(-0.84f, 0.22f, 0f), Quaternion.identity, new Vector3(0.22f, 0.14f, 0.22f), brassMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "PostCollar_R", root.transform, new Vector3(0.84f, 0.22f, 0f), Quaternion.identity, new Vector3(0.22f, 0.14f, 0.22f), brassMat, removeCollider: true);

            // Sturdy timber posts & cross-beams
            CreatePart(PrimitiveType.Cube, "Post_L", root.transform, new Vector3(-0.84f, 1.24f, 0f), Quaternion.identity, new Vector3(0.15f, 2.32f, 0.15f), woodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "Post_R", root.transform, new Vector3(0.84f, 1.24f, 0f), Quaternion.identity, new Vector3(0.15f, 2.32f, 0.15f), woodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "CrossBeam_Bottom", root.transform, new Vector3(0f, 0.86f, 0f), Quaternion.identity, new Vector3(1.62f, 0.10f, 0.12f), darkWoodMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "CrossBeam_Top", root.transform, new Vector3(0f, 2.02f, 0f), Quaternion.identity, new Vector3(1.86f, 0.12f, 0.16f), darkWoodMat, removeCollider: true);

            // Notice board backing panel & emerald trim
            CreatePart(PrimitiveType.Cube, "BoardBacking", root.transform, new Vector3(0f, 1.44f, 0f), Quaternion.identity, new Vector3(1.54f, 1.06f, 0.08f), darkWoodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "BoardCorkFace", root.transform, new Vector3(0f, 1.44f, 0.03f), Quaternion.identity, new Vector3(1.40f, 0.92f, 0.04f), woodMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "GuildHeaderBanner", root.transform, new Vector3(0f, 1.98f, 0.07f), Quaternion.identity, new Vector3(0.92f, 0.14f, 0.06f), canopyMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "GuildHeaderTrim", root.transform, new Vector3(0f, 2.05f, 0.07f), Quaternion.identity, new Vector3(0.96f, 0.03f, 0.07f), brassMat, removeCollider: true);

            // Pinned parchment notices & brass tacks + emerald wax seal
            CreatePart(PrimitiveType.Cube, "Notice_Exam", root.transform, new Vector3(-0.36f, 1.48f, 0.06f), Quaternion.Euler(0f, 0f, -3.5f), new Vector3(0.46f, 0.56f, 0.02f), parchmentMat, removeCollider: true);
            CreatePart(PrimitiveType.Cylinder, "Tack_Exam", root.transform, new Vector3(-0.36f, 1.72f, 0.08f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.05f, 0.02f, 0.05f), brassMat, removeCollider: true);
            CreatePart(PrimitiveType.Cylinder, "Seal_Exam", root.transform, new Vector3(-0.24f, 1.28f, 0.078f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.09f, 0.015f, 0.09f), canopyMat, removeCollider: true);

            CreatePart(PrimitiveType.Cube, "Notice_Order", root.transform, new Vector3(0.28f, 1.52f, 0.06f), Quaternion.Euler(0f, 0f, 4.0f), new Vector3(0.48f, 0.50f, 0.02f), parchmentMat, removeCollider: true);
            CreatePart(PrimitiveType.Cylinder, "Tack_Order", root.transform, new Vector3(0.28f, 1.74f, 0.08f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.05f, 0.02f, 0.05f), brassMat, removeCollider: true);

            CreatePart(PrimitiveType.Cube, "Notice_Market", root.transform, new Vector3(0.02f, 1.18f, 0.065f), Quaternion.Euler(0f, 0f, -1.5f), new Vector3(0.38f, 0.28f, 0.02f), parchmentMat, removeCollider: true);
            CreatePart(PrimitiveType.Cylinder, "Tack_Market", root.transform, new Vector3(0.02f, 1.29f, 0.085f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.045f, 0.02f, 0.045f), brassMat, removeCollider: true);

            // Cozy pitched cedar shingle roof & ridge beam
            CreatePart(PrimitiveType.Cube, "RoofSlope_Front", root.transform, new Vector3(0f, 2.34f, 0.22f), Quaternion.Euler(26f, 0f, 0f), new Vector3(2.14f, 0.07f, 0.62f), roofMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "RoofSlope_Back", root.transform, new Vector3(0f, 2.34f, -0.22f), Quaternion.Euler(-26f, 0f, 0f), new Vector3(2.14f, 0.07f, 0.62f), roofMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "RoofRidgeBeam", root.transform, new Vector3(0f, 2.48f, 0f), Quaternion.identity, new Vector3(2.22f, 0.09f, 0.14f), brassMat, removeCollider: true);

            // Hanging bazaar brass lantern + calibrated warm point light (no blowout)
            CreatePart(PrimitiveType.Cylinder, "LanternBracket", root.transform, new Vector3(0.95f, 2.12f, 0.24f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.04f, 0.24f, 0.04f), darkWoodMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "LanternBody", root.transform, new Vector3(0.95f, 1.94f, 0.42f), Quaternion.identity, new Vector3(0.16f, 0.22f, 0.16f), lanternMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "LanternCap", root.transform, new Vector3(0.95f, 2.08f, 0.42f), Quaternion.identity, new Vector3(0.22f, 0.05f, 0.22f), brassMat, removeCollider: true);

            GameObject lightObj = new GameObject("BoardWarmLanternLight");
            lightObj.transform.SetParent(root.transform, false);
            lightObj.transform.localPosition = new Vector3(0.88f, 1.88f, 0.48f);
            Light lamp = lightObj.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = new Color(1.0f, 0.82f, 0.56f);
            lamp.intensity = 3.2f;
            lamp.range = 5.0f;
            lamp.shadows = LightShadows.None;

            // Player interaction collider + NGO NetworkObject + QuestManager
            BoxCollider interactCol = root.AddComponent<BoxCollider>();
            interactCol.center = new Vector3(0f, 1.25f, 0f);
            interactCol.size = new Vector3(2.15f, 2.35f, 0.85f);

            root.AddComponent<NetworkObject>();
            AudioSource audioSrc = root.AddComponent<AudioSource>();
            QuestManager questManager = root.AddComponent<QuestManager>();

            SerializedObject so = new SerializedObject(questManager);
            so.FindProperty("audioSource").objectReferenceValue = audioSrc;
            so.ApplyModifiedProperties();
        }

        private static GameObject CreatePart(
            PrimitiveType type,
            string name,
            Transform parent,
            Vector3 localPos,
            Quaternion localRot,
            Vector3 localScale,
            Material mat,
            bool removeCollider)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;

            if (removeCollider && go.TryGetComponent<Collider>(out Collider col))
            {
                Object.DestroyImmediate(col);
            }

            if (mat != null && go.TryGetComponent<Renderer>(out Renderer r))
            {
                r.sharedMaterial = mat;
            }

            return go;
        }

        private static Material LoadMaterial(string path, Color fallbackColor, float smoothness, float metallic)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            return EnsureUrpLitMaterial(path, fallbackColor, smoothness, metallic);
        }

        private static Material EnsureUrpLitMaterial(string path, Color baseColor, float smoothness, float metallic)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;

            Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (litShader == null) litShader = Shader.Find("Standard");

            mat = new Material(litShader);
            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }
    }
}
#endif
