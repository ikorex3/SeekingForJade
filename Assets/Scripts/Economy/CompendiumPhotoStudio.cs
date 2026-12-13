using System;
using System.Collections.Generic;
using System.IO;
using SeekingForJade.Jade;
using SeekingForJade.Slicing;
using UnityEngine;

namespace SeekingForJade.Economy
{
    [Serializable]
    public class CompendiumGalleryEntry
    {
        public string entryId;
        public int rockSeed;
        public string rockDataName;
        public string title;
        public BoulderOrigin origin;
        public JadeRarity rarity;
        public CraftedForm form;
        public ushort modifiers;
        public JadeDeityRelic relicType;
        public float polishLevel;
        public float translucency;
        public float purity;
        public float crackSeverity;
        public Color primaryColor;
        public Color veinColor;
        public bool isSliced;
        public Vector3 sliceLocalPoint;
        public Vector3 sliceLocalNormal;
        public bool isPositiveSide = true;
        public int price;
        public bool isShowcased;
        public string photoFileName;
    }

    /// <summary>
    /// Off-world 256x256 RenderTexture portrait renderer & disk cache for Illustrated Collector's Compendium entries.
    /// Captures deterministic 3D snapshots from RockNetworkState metadata without transmitting PNG bytes over NGO.
    /// </summary>
    public static class CompendiumPhotoStudio
    {
        public const int PortraitResolution = 256;
        private const string PortraitFilePrefix = "v3_";

        private static readonly Vector3 StudioAnchorPos = new Vector3(0f, -120f, 0f);
        private static readonly Color VelvetBackdropColor = new Color(0.063f, 0.106f, 0.086f, 1f);
        private static readonly Dictionary<string, Texture2D> MemoryCache = new Dictionary<string, Texture2D>();
        private static Material cachedJadeInternalMat;

        public static void ClearMemoryCache()
        {
            foreach (KeyValuePair<string, Texture2D> kv in MemoryCache)
            {
                if (kv.Value != null)
                {
                    UnityEngine.Object.Destroy(kv.Value);
                }
            }
            MemoryCache.Clear();
        }

        public static void DeleteSlotPhotos(string slotId)
        {
            if (string.IsNullOrEmpty(slotId)) return;

            string dir = GetSlotPhotoDirectory(slotId);
            if (Directory.Exists(dir))
            {
                try
                {
                    Directory.Delete(dir, true);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[CompendiumPhotoStudio] Failed deleting photo folder '{dir}': {ex.Message}");
                }
            }
        }

        public static Texture2D CaptureOrLoadSnapshot(CompendiumGalleryEntry entry, string saveSlotId)
        {
            if (entry == null || string.IsNullOrEmpty(entry.entryId)) return null;

            string slotFolder = string.IsNullOrWhiteSpace(saveSlotId) ? "session_temp" : saveSlotId;
            string cacheKey = $"{slotFolder}/{entry.entryId}";
            if (MemoryCache.TryGetValue(cacheKey, out Texture2D cached) && cached != null)
            {
                return cached;
            }

            string fileName = PortraitFilePrefix + (string.IsNullOrEmpty(entry.photoFileName) ? $"{entry.entryId}.png" : entry.photoFileName);
            string dir = GetSlotPhotoDirectory(slotFolder);
            string fullPath = Path.Combine(dir, fileName);

            if (File.Exists(fullPath))
            {
                try
                {
                    byte[] bytes = File.ReadAllBytes(fullPath);
                    Texture2D loaded = new Texture2D(PortraitResolution, PortraitResolution, TextureFormat.RGBA32, false);
                    if (loaded.LoadImage(bytes))
                    {
                        loaded.wrapMode = TextureWrapMode.Clamp;
                        MemoryCache[cacheKey] = loaded;
                        return loaded;
                    }
                    UnityEngine.Object.Destroy(loaded);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[CompendiumPhotoStudio] Could not load PNG '{fullPath}': {ex.Message}");
                }
            }

            Texture2D rendered = RenderStudioSnapshot(entry);
            if (rendered != null)
            {
                MemoryCache[cacheKey] = rendered;
                try
                {
                    Directory.CreateDirectory(dir);
                    byte[] png = ImageConversion.EncodeToPNG(rendered);
                    if (png != null && png.Length > 0)
                    {
                        File.WriteAllBytes(fullPath, png);
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[CompendiumPhotoStudio] Could not save PNG '{fullPath}': {ex.Message}");
                }
            }

            return rendered;
        }

        private static string GetSlotPhotoDirectory(string slotFolder)
        {
            return Path.Combine(Application.persistentDataPath, "Saves", "Photos", slotFolder);
        }

        private static Texture2D RenderStudioSnapshot(CompendiumGalleryEntry entry)
        {
            GameObject subject = new GameObject("StudioPhotoSubject");
            GameObject keyLightObj = new GameObject("StudioKeyLight");
            GameObject rimLightObj = new GameObject("StudioRimLight");
            GameObject camObj = new GameObject("StudioPhotoCam");

            RenderTexture rt = new RenderTexture(PortraitResolution, PortraitResolution, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 2;

            try
            {
                subject.transform.position = StudioAnchorPos;
                subject.transform.rotation = Quaternion.Euler(14f, -32f, 6f);

                MeshFilter mf = subject.AddComponent<MeshFilter>();
                MeshRenderer mr = subject.AddComponent<MeshRenderer>();
                Material jadeMat = LoadJadeInternalMaterial();
                bool isSolidJade = CraftedFormUtility.IsSolidJadeForm(entry.form);

                RockNetworkState state = new RockNetworkState
                {
                    RockSeed = entry.rockSeed,
                    WeightKg = 2.0f,
                    Rarity = entry.rarity,
                    Translucency = entry.translucency > 0.01f ? entry.translucency : 0.65f,
                    Purity = entry.purity > 0.01f ? entry.purity : 0.72f,
                    CrackSeverity = entry.crackSeverity,
                    PrimaryColor = entry.primaryColor.a > 0.01f
                        ? entry.primaryColor
                        : JadeQuality.Generate(entry.rarity, entry.rockSeed != 0 ? entry.rockSeed : 104729).primaryColor,
                    VeinColor = entry.veinColor.a > 0.01f ? entry.veinColor : new Color(0.85f, 0.96f, 0.88f, 1f),
                    BasePricePerKg = 100f,
                    IsInitialized = true,
                    IsSliced = entry.isSliced,
                    PolishLevel = entry.polishLevel,
                    CraftedForm = entry.form,
                    Origin = entry.origin,
                    Modifiers = (JadeModifier)entry.modifiers,
                    RelicType = entry.relicType,
                    SliceLocalPoint = entry.sliceLocalPoint,
                    SliceLocalNormal = entry.sliceLocalNormal,
                    IsPositiveSide = entry.isPositiveSide
                };

                bool tintMat0 = isSolidJade;
                if (isSolidJade)
                {
                    mf.sharedMesh = LapidaryMeshGenerator.GenerateForForm(entry.form, entry.relicType);
                    mr.sharedMaterial = jadeMat;
                }
                else
                {
                    mf.sharedMesh = ProceduralRockGenerator.GenerateMeshForSeed(entry.rockSeed != 0 ? entry.rockSeed : 104729);
                    RockData data = !string.IsNullOrEmpty(entry.rockDataName)
                        ? ProceduralRockGenerator.GetRockDataByName(entry.rockDataName)
                        : null;
                    Material crustMat = data != null && data.crustMaterial != null ? data.crustMaterial : jadeMat;
                    mr.sharedMaterial = crustMat;
                    tintMat0 = crustMat == jadeMat;

                    if (entry.isSliced && entry.sliceLocalNormal != Vector3.zero)
                    {
                        MeshSlicer.SliceSingleSideLocal(subject, entry.sliceLocalPoint, entry.sliceLocalNormal, jadeMat, entry.isPositiveSide);
                        if (subject.TryGetComponent<Collider>(out var col))
                        {
                            UnityEngine.Object.DestroyImmediate(col);
                        }
                    }
                }

                MaterialPropertyBlock block = new MaterialPropertyBlock();
                ProceduralRock.ApplyJadeMaterialProperties(mr, 0, state, setBaseColor: tintMat0, block);
                if (!isSolidJade && mr.sharedMaterials != null && mr.sharedMaterials.Length > 1)
                {
                    ProceduralRock.ApplyJadeMaterialProperties(mr, 1, state, setBaseColor: true, block);
                }

                // Tighter 3/4 studio framing so pieces fill 70-80% of the portrait cleanly
                Bounds bounds = mr.bounds;
                Vector3 center = bounds.center;
                float maxExtent = Mathf.Max(bounds.extents.x, bounds.extents.y, bounds.extents.z);
                float radius = Mathf.Max(0.16f, maxExtent);
                float dist = Mathf.Max(0.45f, (radius / Mathf.Tan(15f * Mathf.Deg2Rad)) * 1.25f);

                camObj.transform.position = center + new Vector3(0.26f, 0.34f, -1f).normalized * dist;
                camObj.transform.LookAt(center, Vector3.up);

                Camera cam = camObj.AddComponent<Camera>();
                cam.enabled = false;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = VelvetBackdropColor;
                cam.fieldOfView = 30f;
                cam.nearClipPlane = 0.05f;
                cam.farClipPlane = 25f;
                cam.targetTexture = rt;

                // Two balanced soft fill lights
                keyLightObj.transform.position = center + new Vector3(1.5f, 2.2f, -1.8f);
                Light keyLight = keyLightObj.AddComponent<Light>();
                keyLight.type = LightType.Point;
                keyLight.range = 8f;
                keyLight.intensity = 3.2f;
                keyLight.color = new Color(1.0f, 0.96f, 0.88f, 1f);
                keyLight.shadows = LightShadows.None;

                rimLightObj.transform.position = center + new Vector3(-1.4f, 0.8f, 1.6f);
                Light rimLight = rimLightObj.AddComponent<Light>();
                rimLight.type = LightType.Point;
                rimLight.range = 7f;
                rimLight.intensity = entry.relicType != JadeDeityRelic.None ? 2.6f : 1.8f;
                rimLight.color = entry.relicType != JadeDeityRelic.None
                    ? JadeRelicUtility.GetAuraLightColor(entry.relicType)
                    : new Color(0.45f, 0.92f, 0.72f, 1f);
                rimLight.shadows = LightShadows.None;

                cam.Render();

                RenderTexture prevActive = RenderTexture.active;
                RenderTexture.active = rt;
                Texture2D snapshot = new Texture2D(PortraitResolution, PortraitResolution, TextureFormat.RGBA32, false);
                snapshot.ReadPixels(new Rect(0, 0, PortraitResolution, PortraitResolution), 0, 0);
                snapshot.Apply();
                snapshot.wrapMode = TextureWrapMode.Clamp;
                RenderTexture.active = prevActive;
                cam.targetTexture = null;

                return snapshot;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CompendiumPhotoStudio] Studio snapshot capture failed: {ex.Message}");
                return null;
            }
            finally
            {
                if (rt != null)
                {
                    rt.Release();
                    UnityEngine.Object.DestroyImmediate(rt);
                }
                if (camObj != null) UnityEngine.Object.DestroyImmediate(camObj);
                if (keyLightObj != null) UnityEngine.Object.DestroyImmediate(keyLightObj);
                if (rimLightObj != null) UnityEngine.Object.DestroyImmediate(rimLightObj);
                if (subject != null) UnityEngine.Object.DestroyImmediate(subject);
            }
        }

        private static Material LoadJadeInternalMaterial()
        {
            if (cachedJadeInternalMat == null)
            {
                cachedJadeInternalMat = SeekingForJade.Core.RuntimeAssetRegistry.GetJadeInternalMaterial();
                if (cachedJadeInternalMat == null)
                {
#if UNITY_EDITOR
                    cachedJadeInternalMat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/M_Jade_Internal.mat");
#else
                    cachedJadeInternalMat = Resources.Load<Material>("M_Jade_Internal");
#endif
                }
                if (cachedJadeInternalMat == null)
                {
                    Shader s = SeekingForJade.Core.RuntimeAssetRegistry.GetShader("SeekingForJade/JadeInternalURP")
                        ?? SeekingForJade.Core.RuntimeAssetRegistry.GetShader("Universal Render Pipeline/Lit");
                    cachedJadeInternalMat = new Material(s);
                }
            }
            return cachedJadeInternalMat;
        }
    }
}
