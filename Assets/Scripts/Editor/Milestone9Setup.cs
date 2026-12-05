#if UNITY_EDITOR
using System.IO;
using SeekingForJade.Economy;
using SeekingForJade.Environment;
using SeekingForJade.Player;
using SeekingForJade.VFX;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SeekingForJade.Editor
{
    /// <summary>
    /// Builds Milestone 9 co-op gold sinks cleanly into SampleScene.unity and Player.prefab:
    /// - Wires PlayerToysController onto Assets/Player.prefab
    /// - Constructs stylized CuriositiesStall (Elixirs, Brass Megaphone, Fireworks, Handcart unlock, Costumes)
    /// - Constructs pushable 5-Boulder BazaarHandcart with spoked wheels & passenger seat anchor
    /// - Synthesizes and wires all Milestone 9 audio assets
    /// </summary>
    public static class Milestone9Setup
    {
        [MenuItem("SeekingForJade/Setup Milestone 9 (Curiosities, Toys & Handcart)")]
        public static void SetupMilestone9()
        {
            Material woodMat = LoadMaterial("Assets/Materials/M_Stylized_Wood.mat", new Color(0.42f, 0.28f, 0.18f), 0.22f, 0f);
            Material darkWoodMat = LoadMaterial("Assets/Materials/M_Dark_Floor.mat", new Color(0.27f, 0.18f, 0.13f), 0.20f, 0f);
            Material metalMat = LoadMaterial("Assets/Materials/M_Stylized_Metal.mat", new Color(0.28f, 0.30f, 0.32f), 0.58f, 0.78f);
            Material brassMat = LoadMaterial("Assets/Materials/M_Stylized_Gold.mat", new Color(0.55f, 0.46f, 0.04f), 0.58f, 0.55f);
            Material canopyMat = LoadMaterial("Assets/Materials/M_Stylized_EmeraldCanopy.mat", new Color(0.10f, 0.29f, 0.21f), 0.26f, 0f);
            Material roofMat = LoadMaterial("Assets/Materials/M_Stylized_Roof.mat", new Color(0.52f, 0.26f, 0.16f), 0.20f, 0f);
            Material lanternMat = LoadMaterial("Assets/Materials/M_Stylized_Lantern.mat", new Color(0.80f, 0.58f, 0.24f), 0.35f, 0.10f);
            Material hardhatMat = LoadMaterial("Assets/Materials/M_HardhatYellow.mat", new Color(0.78f, 0.62f, 0.14f), 0.48f, 0.05f);

            Material elixirPinkMat = EnsureUrpLitMaterial("Assets/Materials/M_ElixirPink.mat", new Color(0.78f, 0.30f, 0.52f), 0.72f, 0.05f, new Color(0.40f, 0.12f, 0.24f));
            Material elixirBlueMat = EnsureUrpLitMaterial("Assets/Materials/M_ElixirBlue.mat", new Color(0.24f, 0.48f, 0.78f), 0.72f, 0.05f, new Color(0.10f, 0.24f, 0.44f));
            Material loupeGlassMat = EnsureUrpLitMaterial("Assets/Materials/M_Glass_Loupe.mat", new Color(0.56f, 0.88f, 0.85f), 0.82f, 0.10f);
            Material tycoonRobeMat = EnsureUrpLitMaterial("Assets/Materials/M_TycoonRobe.mat", new Color(0.06f, 0.35f, 0.07f), 0.26f, 0f);

            WirePlayerPrefab();

            Vector3 stallPos = new Vector3(4.2f, 0f, 12.6f);
            BuildCuriositiesStall(
                stallPos,
                FaceCourtyardCenter(stallPos, frontIsNegativeZ: true),
                woodMat,
                darkWoodMat,
                brassMat,
                canopyMat,
                roofMat,
                lanternMat,
                hardhatMat,
                elixirPinkMat,
                elixirBlueMat,
                loupeGlassMat,
                tycoonRobeMat
            );

            Vector3 cartPos = new Vector3(-7.2f, 0f, -7.8f);
            BuildBazaarHandcart(
                cartPos,
                FaceCourtyardCenter(cartPos, frontIsNegativeZ: false),
                woodMat,
                darkWoodMat,
                metalMat,
                brassMat
            );

            AudioAssetGenerator.GenerateAndWireAllAudio();

            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.IsValid())
            {
                EditorSceneManager.MarkSceneDirty(activeScene);
                EditorSceneManager.SaveScene(activeScene);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("<color=#52D98F><b>[SeekingForJade]</b></color> Milestone 9 (Curiosities Stall, Toys, Costumes & 5-Boulder Handcart) built cleanly!");
        }

        private static Quaternion FaceCourtyardCenter(Vector3 pos, bool frontIsNegativeZ)
        {
            Vector3 outward = new Vector3(pos.x, 0f, pos.z);
            if (outward.sqrMagnitude < 0.01f) outward = Vector3.forward;
            outward.Normalize();
            return Quaternion.LookRotation(frontIsNegativeZ ? outward : -outward, Vector3.up);
        }

        private static void WirePlayerPrefab()
        {
            const string playerPath = "Assets/Player.prefab";
            GameObject playerRoot = PrefabUtility.LoadPrefabContents(playerPath);
            if (playerRoot == null) return;

            if (playerRoot.GetComponent<PlayerToysController>() == null)
            {
                playerRoot.AddComponent<PlayerToysController>();
            }

            PrefabUtility.SaveAsPrefabAsset(playerRoot, playerPath);
            PrefabUtility.UnloadPrefabContents(playerRoot);
        }

        private static void BuildCuriositiesStall(
            Vector3 pos,
            Quaternion rot,
            Material woodMat,
            Material darkWoodMat,
            Material brassMat,
            Material canopyMat,
            Material roofMat,
            Material lanternMat,
            Material hardhatMat,
            Material elixirPinkMat,
            Material elixirBlueMat,
            Material loupeGlassMat,
            Material tycoonRobeMat)
        {
            GameObject existing = GameObject.Find("CuriositiesStall");
            if (existing != null) Object.DestroyImmediate(existing);

            GameObject stall = new GameObject("CuriositiesStall");
            stall.transform.position = pos;
            stall.transform.rotation = rot;

            // Main hit box around the stall counter so looking at the stall or display items interacts cleanly
            BoxCollider col = stall.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.15f, 0f);
            col.size = new Vector3(2.85f, 2.3f, 1.55f);

            // Flagstone plinth & wooden counter frame
            CreatePart(PrimitiveType.Cube, "Plinth", stall.transform, new Vector3(0f, 0.06f, 0f), Quaternion.identity, new Vector3(2.9f, 0.12f, 1.5f), darkWoodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "CounterBody", stall.transform, new Vector3(0f, 0.50f, 0f), Quaternion.identity, new Vector3(2.45f, 0.76f, 0.92f), woodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "CounterTop", stall.transform, new Vector3(0f, 0.92f, 0f), Quaternion.identity, new Vector3(2.60f, 0.10f, 1.06f), darkWoodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "GoldTrimF", stall.transform, new Vector3(0f, 0.90f, -0.54f), Quaternion.identity, new Vector3(2.62f, 0.04f, 0.04f), brassMat, removeCollider: true);

            // Corner posts & striped emerald/terracotta awning
            CreatePart(PrimitiveType.Cube, "Post_FL", stall.transform, new Vector3(-1.20f, 1.45f, -0.45f), Quaternion.identity, new Vector3(0.12f, 2.8f, 0.12f), darkWoodMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "Post_FR", stall.transform, new Vector3(1.20f, 1.45f, -0.45f), Quaternion.identity, new Vector3(0.12f, 2.8f, 0.12f), darkWoodMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "Post_BL", stall.transform, new Vector3(-1.20f, 1.58f, 0.48f), Quaternion.identity, new Vector3(0.12f, 3.05f, 0.12f), darkWoodMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "Post_BR", stall.transform, new Vector3(1.20f, 1.58f, 0.48f), Quaternion.identity, new Vector3(0.12f, 3.05f, 0.12f), darkWoodMat, removeCollider: true);

            GameObject awning = new GameObject("StripedAwning");
            awning.transform.SetParent(stall.transform, false);
            awning.transform.localPosition = new Vector3(0f, 2.86f, 0f);
            awning.transform.localRotation = Quaternion.Euler(11f, 0f, 0f);
            for (int i = 0; i < 5; i++)
            {
                float sx = Mathf.Lerp(-1.12f, 1.12f, i / 4f);
                CreatePart(PrimitiveType.Cube, $"AwningStrip_{i}", awning.transform, new Vector3(sx, 0f, 0f), Quaternion.identity, new Vector3(0.55f, 0.10f, 1.52f), i % 2 == 0 ? canopyMat : roofMat, removeCollider: true);
            }
            CreatePart(PrimitiveType.Cube, "SignBoard", stall.transform, new Vector3(0f, 2.48f, -0.50f), Quaternion.identity, new Vector3(1.85f, 0.28f, 0.08f), brassMat, removeCollider: true);

            // Warm hanging curiosity lantern
            CreatePart(PrimitiveType.Cube, "StallLantern", stall.transform, new Vector3(-1.05f, 2.38f, -0.52f), Quaternion.identity, new Vector3(0.22f, 0.28f, 0.22f), lanternMat, removeCollider: true);
            GameObject lightObj = new GameObject("StallLanternLight");
            lightObj.transform.SetParent(stall.transform, false);
            lightObj.transform.localPosition = new Vector3(-1.05f, 2.22f, -0.62f);
            Light stallLight = lightObj.AddComponent<Light>();
            stallLight.type = LightType.Point;
            stallLight.color = new Color(1.0f, 0.80f, 0.44f);
            stallLight.intensity = 3.2f;
            stallLight.range = 8.5f;
            stallLight.shadows = LightShadows.None;

            // Tabletop Props Showcase:
            // 1. Shrink & Giant Elixirs
            CreatePart(PrimitiveType.Sphere, "ShrinkElixirFlask", stall.transform, new Vector3(-0.92f, 1.11f, -0.10f), Quaternion.identity, new Vector3(0.18f, 0.22f, 0.18f), elixirPinkMat, removeCollider: true);
            CreatePart(PrimitiveType.Cylinder, "ShrinkCork", stall.transform, new Vector3(-0.92f, 1.24f, -0.10f), Quaternion.identity, new Vector3(0.07f, 0.05f, 0.07f), woodMat, removeCollider: true);

            CreatePart(PrimitiveType.Sphere, "GiantElixirFlask", stall.transform, new Vector3(-0.56f, 1.15f, -0.12f), Quaternion.identity, new Vector3(0.24f, 0.30f, 0.24f), elixirBlueMat, removeCollider: true);
            CreatePart(PrimitiveType.Cylinder, "GiantCork", stall.transform, new Vector3(-0.56f, 1.32f, -0.12f), Quaternion.identity, new Vector3(0.08f, 0.06f, 0.08f), woodMat, removeCollider: true);

            // 2. Brass Megaphone Prop
            GameObject hornProp = new GameObject("MegaphoneProp");
            hornProp.transform.SetParent(stall.transform, false);
            hornProp.transform.localPosition = new Vector3(-0.14f, 1.12f, -0.12f);
            hornProp.transform.localRotation = Quaternion.Euler(-12f, -25f, 0f);
            CreatePart(PrimitiveType.Cylinder, "HornCone", hornProp.transform, Vector3.zero, Quaternion.Euler(90f, 0f, 0f), new Vector3(0.14f, 0.12f, 0.14f), brassMat, removeCollider: true);
            CreatePart(PrimitiveType.Cylinder, "HornFlare", hornProp.transform, new Vector3(0f, 0f, 0.13f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.22f, 0.05f, 0.22f), brassMat, removeCollider: true);

            // 3. Firework Rocket Bundle
            for (int f = 0; f < 3; f++)
            {
                float fx = 0.26f + f * 0.10f;
                Material rMat = f == 0 ? canopyMat : (f == 1 ? roofMat : brassMat);
                CreatePart(PrimitiveType.Cylinder, $"RocketTube_{f}", stall.transform, new Vector3(fx, 1.15f, -0.10f + (f % 2) * 0.06f), Quaternion.Euler(10f, 0f, -6f + f * 6f), new Vector3(0.065f, 0.20f, 0.065f), rMat, removeCollider: true);
            }

            // 4. Costume Hat & Loupe Displays
            CreatePart(PrimitiveType.Cylinder, "DisplaySilkCap", stall.transform, new Vector3(0.72f, 1.07f, -0.10f), Quaternion.identity, new Vector3(0.24f, 0.08f, 0.24f), tycoonRobeMat, removeCollider: true);
            CreatePart(PrimitiveType.Sphere, "DisplayHardhat", stall.transform, new Vector3(1.02f, 1.08f, -0.10f), Quaternion.identity, new Vector3(0.26f, 0.18f, 0.28f), hardhatMat, removeCollider: true);
            CreatePart(PrimitiveType.Cylinder, "DisplayLoupe", stall.transform, new Vector3(0.86f, 1.04f, -0.32f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.12f, 0.025f, 0.12f), loupeGlassMat, removeCollider: true);

            // 5. Moving Selection Marker Ring on tabletop front
            GameObject highlight = CreatePart(PrimitiveType.Cube, "SelectionHighlightMarker", stall.transform, new Vector3(-0.92f, 0.99f, -0.44f), Quaternion.identity, new Vector3(0.20f, 0.04f, 0.06f), lanternMat, removeCollider: true);

            if (!stall.TryGetComponent<NetworkObject>(out _)) stall.AddComponent<NetworkObject>();
            CuriositiesShop shopComp = stall.GetComponent<CuriositiesShop>() ?? stall.AddComponent<CuriositiesShop>();
            JadeFireworkLauncher fwLauncher = stall.GetComponent<JadeFireworkLauncher>() ?? stall.AddComponent<JadeFireworkLauncher>();

            SerializedObject soShop = new SerializedObject(shopComp);
            soShop.FindProperty("selectionHighlightMarker").objectReferenceValue = highlight.transform;
            soShop.ApplyModifiedProperties();

            // Silence unused warning cleanly
            if (fwLauncher == null) Debug.LogWarning("[Milestone9Setup] JadeFireworkLauncher missing on CuriositiesStall.");
        }

        private static void BuildBazaarHandcart(
            Vector3 pos,
            Quaternion rot,
            Material woodMat,
            Material darkWoodMat,
            Material metalMat,
            Material brassMat)
        {
            GameObject existing = GameObject.Find("BazaarHandcart");
            if (existing != null) Object.DestroyImmediate(existing);

            GameObject cart = new GameObject("BazaarHandcart");
            cart.transform.position = pos;
            cart.transform.rotation = rot;

            BoxCollider col = cart.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.56f, 0f);
            col.size = new Vector3(1.55f, 1.15f, 2.25f);

            // Slatted timber cargo bed & gold corner reinforcements
            CreatePart(PrimitiveType.Cube, "BedFloor", cart.transform, new Vector3(0f, 0.42f, 0.05f), Quaternion.identity, new Vector3(1.26f, 0.10f, 1.78f), woodMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "SideWall_L", cart.transform, new Vector3(-0.62f, 0.66f, 0.05f), Quaternion.identity, new Vector3(0.08f, 0.40f, 1.78f), darkWoodMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "SideWall_R", cart.transform, new Vector3(0.62f, 0.66f, 0.05f), Quaternion.identity, new Vector3(0.08f, 0.40f, 1.78f), darkWoodMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "FrontWall", cart.transform, new Vector3(0f, 0.66f, 0.92f), Quaternion.identity, new Vector3(1.32f, 0.40f, 0.08f), darkWoodMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "RearTailgate", cart.transform, new Vector3(0f, 0.58f, -0.82f), Quaternion.identity, new Vector3(1.32f, 0.24f, 0.08f), darkWoodMat, removeCollider: true);

            CreatePart(PrimitiveType.Cube, "GoldCorner_FL", cart.transform, new Vector3(-0.64f, 0.68f, 0.93f), Quaternion.identity, new Vector3(0.11f, 0.42f, 0.11f), brassMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "GoldCorner_FR", cart.transform, new Vector3(0.64f, 0.68f, 0.93f), Quaternion.identity, new Vector3(0.11f, 0.42f, 0.11f), brassMat, removeCollider: true);

            // Push shafts + crossbar grip
            CreatePart(PrimitiveType.Cube, "HandleShaft_L", cart.transform, new Vector3(-0.48f, 0.72f, -1.18f), Quaternion.Euler(-16f, 0f, 0f), new Vector3(0.08f, 0.08f, 0.85f), woodMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "HandleShaft_R", cart.transform, new Vector3(0.48f, 0.72f, -1.18f), Quaternion.Euler(-16f, 0f, 0f), new Vector3(0.08f, 0.08f, 0.85f), woodMat, removeCollider: true);
            CreatePart(PrimitiveType.Cylinder, "PushGripBar", cart.transform, new Vector3(0f, 0.84f, -1.56f), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.07f, 0.54f, 0.07f), metalMat, removeCollider: true);

            // Axle & Twin Spoked Wheels (radius = 0.38m -> Y = 0.38m)
            CreatePart(PrimitiveType.Cylinder, "Axle", cart.transform, new Vector3(0f, 0.38f, 0.10f), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.09f, 0.78f, 0.09f), metalMat, removeCollider: true);
            Transform leftWheel = BuildCartWheel(cart.transform, "LeftWheel", new Vector3(-0.74f, 0.38f, 0.10f), woodMat, metalMat);
            Transform rightWheel = BuildCartWheel(cart.transform, "RightWheel", new Vector3(0.74f, 0.38f, 0.10f), woodMat, metalMat);

            // 5 Bed Boulder Slot Anchors
            Transform[] slotAnchors = new Transform[BazaarHandcart.MaxCapacity];
            Vector3[] slotOffsets =
            {
                new Vector3(-0.28f, 0.64f, 0.46f),
                new Vector3(0.28f, 0.64f, 0.46f),
                new Vector3(0.00f, 0.68f, 0.02f),
                new Vector3(-0.28f, 0.64f, -0.38f),
                new Vector3(0.28f, 0.64f, -0.38f)
            };
            for (int i = 0; i < BazaarHandcart.MaxCapacity; i++)
            {
                GameObject anchor = new GameObject($"CartSlot_{i}");
                anchor.transform.SetParent(cart.transform, false);
                anchor.transform.localPosition = slotOffsets[i];
                slotAnchors[i] = anchor.transform;
            }

            // Shrunken Teammate Seat Anchor
            GameObject seat = new GameObject("PassengerSeatAnchor");
            seat.transform.SetParent(cart.transform, false);
            seat.transform.localPosition = new Vector3(0f, 0.56f, 0.05f);

            if (!cart.TryGetComponent<NetworkObject>(out _)) cart.AddComponent<NetworkObject>();
            if (!cart.TryGetComponent<Unity.Netcode.Components.NetworkTransform>(out _))
            {
                cart.AddComponent<Unity.Netcode.Components.NetworkTransform>();
            }
            BazaarHandcart cartComp = cart.GetComponent<BazaarHandcart>() ?? cart.AddComponent<BazaarHandcart>();

            SerializedObject so = new SerializedObject(cartComp);
            SerializedProperty slotsProp = so.FindProperty("rockSlotAnchors");
            slotsProp.arraySize = BazaarHandcart.MaxCapacity;
            for (int i = 0; i < BazaarHandcart.MaxCapacity; i++)
            {
                slotsProp.GetArrayElementAtIndex(i).objectReferenceValue = slotAnchors[i];
            }
            so.FindProperty("leftWheel").objectReferenceValue = leftWheel;
            so.FindProperty("rightWheel").objectReferenceValue = rightWheel;
            so.FindProperty("passengerSeatAnchor").objectReferenceValue = seat.transform;
            so.FindProperty("homePosition").vector3Value = pos;
            so.FindProperty("homeYaw").floatValue = rot.eulerAngles.y;
            so.ApplyModifiedProperties();
        }

        private static Transform BuildCartWheel(Transform parent, string name, Vector3 localPos, Material woodMat, Material metalMat)
        {
            GameObject wheel = new GameObject(name);
            wheel.transform.SetParent(parent, false);
            wheel.transform.localPosition = localPos;

            CreatePart(PrimitiveType.Cylinder, "Rim", wheel.transform, Vector3.zero, Quaternion.Euler(0f, 0f, 90f), new Vector3(0.76f, 0.07f, 0.76f), woodMat, removeCollider: true);
            CreatePart(PrimitiveType.Cylinder, "Hub", wheel.transform, Vector3.zero, Quaternion.Euler(0f, 0f, 90f), new Vector3(0.20f, 0.10f, 0.20f), metalMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "Spoke_V", wheel.transform, Vector3.zero, Quaternion.identity, new Vector3(0.09f, 0.70f, 0.07f), metalMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "Spoke_H", wheel.transform, Vector3.zero, Quaternion.identity, new Vector3(0.09f, 0.07f, 0.70f), metalMat, removeCollider: true);
            return wheel.transform;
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
            if (removeCollider && go.TryGetComponent<Collider>(out var col))
            {
                Object.DestroyImmediate(col);
            }
            if (go.TryGetComponent<MeshRenderer>(out var mr) && mat != null)
            {
                mr.sharedMaterial = mat;
            }
            return go;
        }

        private static Material LoadMaterial(string path, Color fallbackColor, float smoothness, float metallic)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            return EnsureUrpLitMaterial(path, fallbackColor, smoothness, metallic);
        }

        private static Material EnsureUrpLitMaterial(string path, Color color, float smoothness, float metallic, Color? emission = null)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(lit);
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.SetColor("_BaseColor", color);
            mat.SetColor("_Color", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);

            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
#endif
