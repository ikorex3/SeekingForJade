#if UNITY_EDITOR
using SeekingForJade.VFX;
using SeekingForJade.Workstations;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SeekingForJade.Editor
{
    public static class LapidaryStationsSetup
    {
        [MenuItem("SeekingForJade/Setup Milestone 4 Lapidary Stations")]
        public static void SetupLapidaryStationsAndAudio()
        {
            SetupLapidaryStations();
            AudioAssetGenerator.GenerateAndWireAllAudio();

            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.IsValid())
            {
                EditorSceneManager.MarkSceneDirty(activeScene);
                EditorSceneManager.SaveScene(activeScene);
            }

            Debug.Log("<color=green><b>[SeekingForJade]</b></color> Milestone 4 Lapidary Stations built and wired with workshop audio!");
        }

        public static void SetupLapidaryStations()
        {
            Material woodMat = LoadMaterial("Assets/Materials/M_Stylized_Wood.mat", new Color(0.42f, 0.28f, 0.18f));
            Material metalMat = LoadMaterial("Assets/Materials/M_Stylized_Metal.mat", new Color(0.28f, 0.30f, 0.32f));
            Material brassMat = LoadMaterial("Assets/Materials/M_Stylized_Gold.mat", new Color(0.78f, 0.62f, 0.24f));
            Material accentClothMat = LoadMaterial("Assets/Materials/M_Stylized_MerchantSilk.mat", new Color(0.12f, 0.28f, 0.22f));

            BuildWindowGrindingStation(new Vector3(-3.2f, 0f, -1.6f), Quaternion.Euler(0f, 35f, 0f), woodMat, metalMat, brassMat);
            BuildBuffingWheelStation(new Vector3(-1.0f, 0f, -2.8f), Quaternion.Euler(0f, 15f, 0f), woodMat, metalMat, brassMat, accentClothMat);
            BuildCoreDrillingStation(new Vector3(1.6f, 0f, -2.6f), Quaternion.Euler(0f, -20f, 0f), woodMat, metalMat, brassMat);
            BuildCarvingLatheStation(new Vector3(3.8f, 0f, -1.3f), Quaternion.Euler(0f, -42f, 0f), woodMat, metalMat, brassMat);
        }

        private static void BuildWindowGrindingStation(Vector3 pos, Quaternion rot, Material woodMat, Material metalMat, Material brassMat)
        {
            GameObject existing = GameObject.Find("WindowGrindingStation");
            if (existing != null) Object.DestroyImmediate(existing);

            GameObject root = BuildBenchFrame("WindowGrindingStation", pos, rot, new Vector3(1.45f, 0.85f, 0.95f), woodMat, brassMat);

            // Stone cradle
            CreatePart(PrimitiveType.Cylinder, "StoneCradle", root.transform, new Vector3(0f, 0.91f, 0f), Quaternion.identity, new Vector3(0.45f, 0.03f, 0.45f), metalMat, removeCollider: true);

            GameObject mount = new GameObject("RockMountPoint");
            mount.transform.SetParent(root.transform, false);
            mount.transform.localPosition = new Vector3(0f, 1.15f, 0f);

            // Overhead swivel post
            CreatePart(PrimitiveType.Cube, "SwivelPost", root.transform, new Vector3(0.50f, 1.32f, 0f), Quaternion.identity, new Vector3(0.10f, 0.85f, 0.10f), metalMat, removeCollider: false);

            GameObject arm = new GameObject("GrinderArm");
            arm.transform.SetParent(root.transform, false);
            arm.transform.localPosition = new Vector3(0f, 1.66f, 0f);

            CreatePart(PrimitiveType.Cube, "ArmBeam", arm.transform, new Vector3(0.25f, 0f, 0f), Quaternion.identity, new Vector3(0.55f, 0.07f, 0.08f), metalMat, removeCollider: true);
            CreatePart(PrimitiveType.Cylinder, "MotorHousing", arm.transform, new Vector3(0f, -0.06f, 0f), Quaternion.identity, new Vector3(0.14f, 0.09f, 0.14f), brassMat, removeCollider: true);

            GameObject burr = CreatePart(PrimitiveType.Cylinder, "BurrTip", arm.transform, new Vector3(0f, -0.22f, 0f), Quaternion.identity, new Vector3(0.06f, 0.10f, 0.06f), metalMat, removeCollider: true);

            ParticleSystem sparks = CreateStationFX(arm.transform, "VFX_GrindSparks", new Vector3(0f, -0.32f, 0f), new Color(1.0f, 0.85f, 0.45f, 0.85f));

            root.AddComponent<NetworkObject>();
            AudioSource src = root.AddComponent<AudioSource>();
            WindowGrindingStation station = root.AddComponent<WindowGrindingStation>();

            SerializedObject so = new SerializedObject(station);
            so.FindProperty("rockMountPoint").objectReferenceValue = mount.transform;
            so.FindProperty("grinderArm").objectReferenceValue = arm.transform;
            so.FindProperty("burrTip").objectReferenceValue = burr.transform;
            so.FindProperty("grindingSparkFx").objectReferenceValue = sparks;
            so.FindProperty("audioSource").objectReferenceValue = src;
            so.ApplyModifiedProperties();
        }

        private static void BuildCoreDrillingStation(Vector3 pos, Quaternion rot, Material woodMat, Material metalMat, Material brassMat)
        {
            GameObject existing = GameObject.Find("CoreDrillingStation");
            if (existing != null) Object.DestroyImmediate(existing);

            GameObject root = BuildBenchFrame("CoreDrillingStation", pos, rot, new Vector3(1.55f, 0.85f, 0.95f), woodMat, brassMat);

            // Drill bed & output coaster
            CreatePart(PrimitiveType.Cube, "DrillBed", root.transform, new Vector3(-0.08f, 0.91f, 0f), Quaternion.identity, new Vector3(0.58f, 0.05f, 0.50f), metalMat, removeCollider: true);
            CreatePart(PrimitiveType.Cylinder, "CoreOutputTray", root.transform, new Vector3(0.46f, 0.90f, 0f), Quaternion.identity, new Vector3(0.32f, 0.02f, 0.32f), brassMat, removeCollider: true);

            GameObject mount = new GameObject("SlabMountPoint");
            mount.transform.SetParent(root.transform, false);
            mount.transform.localPosition = new Vector3(-0.08f, 1.12f, 0f);

            GameObject output = new GameObject("CoreOutputPoint");
            output.transform.SetParent(root.transform, false);
            output.transform.localPosition = new Vector3(0.46f, 1.08f, 0f);

            // Drill press column
            CreatePart(PrimitiveType.Cylinder, "PressColumn", root.transform, new Vector3(-0.08f, 1.38f, 0.32f), Quaternion.identity, new Vector3(0.11f, 0.52f, 0.11f), metalMat, removeCollider: false);

            GameObject head = new GameObject("DrillHead");
            head.transform.SetParent(root.transform, false);
            head.transform.localPosition = new Vector3(-0.08f, 1.72f, 0f);

            CreatePart(PrimitiveType.Cube, "HeadHousing", head.transform, new Vector3(0f, 0.05f, 0.14f), Quaternion.identity, new Vector3(0.24f, 0.22f, 0.38f), metalMat, removeCollider: true);
            CreatePart(PrimitiveType.Cylinder, "BrassCollar", head.transform, new Vector3(0f, -0.09f, 0f), Quaternion.identity, new Vector3(0.13f, 0.04f, 0.13f), brassMat, removeCollider: true);
            GameObject bit = CreatePart(PrimitiveType.Cylinder, "HollowCoreBit", head.transform, new Vector3(0f, -0.24f, 0f), Quaternion.identity, new Vector3(0.11f, 0.14f, 0.11f), metalMat, removeCollider: true);

            ParticleSystem slurry = CreateStationFX(head.transform, "VFX_CoreSlurry", new Vector3(0f, -0.38f, 0f), new Color(0.80f, 0.92f, 0.95f, 0.78f));

            root.AddComponent<NetworkObject>();
            AudioSource src = root.AddComponent<AudioSource>();
            CoreDrillingStation station = root.AddComponent<CoreDrillingStation>();

            SerializedObject so = new SerializedObject(station);
            so.FindProperty("slabMountPoint").objectReferenceValue = mount.transform;
            so.FindProperty("coreOutputPoint").objectReferenceValue = output.transform;
            so.FindProperty("drillHead").objectReferenceValue = head.transform;
            so.FindProperty("drillBit").objectReferenceValue = bit.transform;
            so.FindProperty("slurryFx").objectReferenceValue = slurry;
            so.FindProperty("audioSource").objectReferenceValue = src;
            so.ApplyModifiedProperties();
        }

        private static void BuildCarvingLatheStation(Vector3 pos, Quaternion rot, Material woodMat, Material metalMat, Material brassMat)
        {
            GameObject existing = GameObject.Find("CarvingLatheStation");
            if (existing != null) Object.DestroyImmediate(existing);

            GameObject root = BuildBenchFrame("CarvingLatheStation", pos, rot, new Vector3(1.65f, 0.85f, 0.95f), woodMat, brassMat);

            // Lathe bed rails & headstock/tailstock
            CreatePart(PrimitiveType.Cube, "LatheBed", root.transform, new Vector3(0f, 0.91f, 0f), Quaternion.identity, new Vector3(1.20f, 0.06f, 0.34f), metalMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "Headstock", root.transform, new Vector3(-0.46f, 1.08f, 0f), Quaternion.identity, new Vector3(0.22f, 0.28f, 0.28f), metalMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "Tailstock", root.transform, new Vector3(0.46f, 1.05f, 0f), Quaternion.identity, new Vector3(0.16f, 0.22f, 0.22f), metalMat, removeCollider: true);

            GameObject rotor = CreatePart(PrimitiveType.Cylinder, "SpindleRotor", root.transform, new Vector3(-0.28f, 1.09f, 0f), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.16f, 0.08f, 0.16f), brassMat, removeCollider: true);

            GameObject mount = new GameObject("ChuckMountPoint");
            mount.transform.SetParent(root.transform, false);
            mount.transform.localPosition = new Vector3(0f, 1.12f, 0f);

            // Chisel rest & oscillating chisel tool
            CreatePart(PrimitiveType.Cube, "ToolRest", root.transform, new Vector3(0f, 0.98f, -0.22f), Quaternion.identity, new Vector3(0.55f, 0.06f, 0.05f), brassMat, removeCollider: true);
            GameObject chisel = CreatePart(PrimitiveType.Cube, "ChiselTool", root.transform, new Vector3(0f, 1.08f, -0.25f), Quaternion.Euler(22f, 0f, 0f), new Vector3(0.05f, 0.04f, 0.34f), brassMat, removeCollider: true);

            ParticleSystem dust = CreateStationFX(root.transform, "VFX_LatheDust", new Vector3(0f, 1.12f, 0f), new Color(0.68f, 0.92f, 0.78f, 0.75f));

            root.AddComponent<NetworkObject>();
            AudioSource src = root.AddComponent<AudioSource>();
            CarvingLatheStation station = root.AddComponent<CarvingLatheStation>();

            SerializedObject so = new SerializedObject(station);
            so.FindProperty("chuckMountPoint").objectReferenceValue = mount.transform;
            so.FindProperty("spindleRotor").objectReferenceValue = rotor.transform;
            so.FindProperty("chiselTool").objectReferenceValue = chisel.transform;
            so.FindProperty("carvingDustFx").objectReferenceValue = dust;
            so.FindProperty("audioSource").objectReferenceValue = src;
            so.ApplyModifiedProperties();
        }

        private static void BuildBuffingWheelStation(Vector3 pos, Quaternion rot, Material woodMat, Material metalMat, Material brassMat, Material feltMat)
        {
            GameObject existing = GameObject.Find("BuffingWheelStation");
            if (existing != null) Object.DestroyImmediate(existing);

            GameObject root = BuildBenchFrame("BuffingWheelStation", pos, rot, new Vector3(1.40f, 0.85f, 0.90f), woodMat, brassMat);

            // Pedestal motor & spinning felt buffing wheel
            CreatePart(PrimitiveType.Cube, "MotorBase", root.transform, new Vector3(0f, 0.98f, 0.15f), Quaternion.identity, new Vector3(0.32f, 0.20f, 0.26f), metalMat, removeCollider: true);
            GameObject wheel = CreatePart(PrimitiveType.Cylinder, "BuffWheel", root.transform, new Vector3(0f, 1.16f, -0.02f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.40f, 0.08f, 0.40f), feltMat, removeCollider: true);
            CreatePart(PrimitiveType.Cylinder, "WheelHub", wheel.transform, Vector3.zero, Quaternion.identity, new Vector3(0.32f, 1.25f, 0.32f), brassMat, removeCollider: true);

            // Cushion tray for piece being polished
            CreatePart(PrimitiveType.Cylinder, "RestPad", root.transform, new Vector3(0f, 0.90f, -0.22f), Quaternion.identity, new Vector3(0.38f, 0.02f, 0.38f), brassMat, removeCollider: true);
            GameObject mount = new GameObject("PieceMountPoint");
            mount.transform.SetParent(root.transform, false);
            mount.transform.localPosition = new Vector3(0f, 1.12f, -0.22f);

            ParticleSystem sparkle = CreateStationFX(root.transform, "VFX_PolishSparkle", new Vector3(0f, 1.14f, -0.14f), new Color(0.95f, 0.96f, 0.72f, 0.85f));

            root.AddComponent<NetworkObject>();
            AudioSource src = root.AddComponent<AudioSource>();
            BuffingWheelStation station = root.AddComponent<BuffingWheelStation>();

            SerializedObject so = new SerializedObject(station);
            so.FindProperty("pieceMountPoint").objectReferenceValue = mount.transform;
            so.FindProperty("buffWheel").objectReferenceValue = wheel.transform;
            so.FindProperty("sparkleFx").objectReferenceValue = sparkle;
            so.FindProperty("audioSource").objectReferenceValue = src;
            so.ApplyModifiedProperties();
        }

        private static GameObject BuildBenchFrame(string name, Vector3 pos, Quaternion rot, Vector3 tableSize, Material woodMat, Material brassMat)
        {
            GameObject root = new GameObject(name);
            root.transform.position = pos;
            root.transform.rotation = rot;

            // Tabletop
            CreatePart(PrimitiveType.Cube, "TableTop", root.transform, new Vector3(0f, tableSize.y, 0f), Quaternion.identity, new Vector3(tableSize.x, 0.10f, tableSize.z), woodMat, removeCollider: false);

            // Front brass nameplate trim
            CreatePart(PrimitiveType.Cube, "BrassTrim", root.transform, new Vector3(0f, tableSize.y, -tableSize.z * 0.5f - 0.01f), Quaternion.identity, new Vector3(tableSize.x * 0.75f, 0.05f, 0.02f), brassMat, removeCollider: true);

            // 4 legs
            float lx = tableSize.x * 0.5f - 0.12f;
            float lz = tableSize.z * 0.5f - 0.12f;
            Vector3[] legCoords =
            {
                new Vector3(-lx, tableSize.y * 0.5f - 0.02f, -lz),
                new Vector3( lx, tableSize.y * 0.5f - 0.02f, -lz),
                new Vector3(-lx, tableSize.y * 0.5f - 0.02f,  lz),
                new Vector3( lx, tableSize.y * 0.5f - 0.02f,  lz)
            };
            for (int i = 0; i < legCoords.Length; i++)
            {
                CreatePart(PrimitiveType.Cube, $"Leg_{i}", root.transform, legCoords[i], Quaternion.identity, new Vector3(0.11f, tableSize.y - 0.04f, 0.11f), woodMat, removeCollider: false);
            }

            return root;
        }

        private static GameObject CreatePart(PrimitiveType type, string name, Transform parent, Vector3 localPos, Quaternion localRot, Vector3 scale, Material mat, bool removeCollider)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = scale;
            if (mat != null)
            {
                go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            }
            if (removeCollider && go.TryGetComponent<Collider>(out var col))
            {
                Object.DestroyImmediate(col);
            }
            return go;
        }

        private static ParticleSystem CreateStationFX(Transform parent, string name, Vector3 localPos, Color color)
        {
            GameObject fxHost = new GameObject(name);
            fxHost.transform.SetParent(parent, false);
            fxHost.transform.localPosition = localPos;

            ParticleSystem ps = fxHost.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystemRenderer psr = fxHost.GetComponent<ParticleSystemRenderer>();
            psr.material = RockVFXManager.GetParticleMaterial();

            var main = ps.main;
            main.duration = 0.6f;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.45f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.0f, 2.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.08f);
            main.startColor = color;
            main.gravityModifier = 0.6f;
            main.playOnAwake = false;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 26f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.06f;

            return ps;
        }

        private static Material LoadMaterial(string path, Color fallbackColor)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            mat = new Material(urpLit);
            mat.SetColor("_BaseColor", fallbackColor);
            return mat;
        }
    }
}
#endif
