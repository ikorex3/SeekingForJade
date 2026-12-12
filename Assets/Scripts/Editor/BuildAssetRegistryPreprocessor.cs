using System;
using System.Collections.Generic;
using SeekingForJade.Core;
using SeekingForJade.Jade;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SeekingForJade.Editor
{
    /// <summary>
    /// Automatically populates Assets/Resources/RuntimeAssetRegistry.asset before player builds
    /// and verifies critical standalone multiplayer settings.
    /// </summary>
    public sealed class BuildAssetRegistryPreprocessor : IPreprocessBuildWithReport
    {
        private const string ResourcesFolder = "Assets/Resources";
        private const string RegistryAssetPath = "Assets/Resources/RuntimeAssetRegistry.asset";
        private const string RockPrefabPath = "Assets/ProceduralRockNetwork.prefab";
        private const string JadeMaterialPath = "Assets/Materials/M_Jade_Internal.mat";
        private const string SmashClipPath = "Assets/Audio/SFX_RockImpactSmash.wav";
        private const string JadeShaderPath = "Assets/Shaders/JadeInternalURP.shader";

        public int callbackOrder => 0;

        [MenuItem("SeekingForJade/Build/Refresh Runtime Asset Registry")]
        public static void RefreshRegistryMenu()
        {
            RuntimeAssetRegistry registry = EnsureRegistryPopulated(failOnMissing: false);
            if (registry != null)
            {
                Selection.activeObject = registry;
                Debug.Log("[BuildAssetRegistry] Refreshed Assets/Resources/RuntimeAssetRegistry.asset successfully.");
            }
        }

        public static RuntimeAssetRegistry EnsureRegistryPopulated(bool failOnMissing)
        {
            if (!AssetDatabase.IsValidFolder(ResourcesFolder))
            {
                AssetDatabase.CreateFolder("Assets", "Resources");
            }

            RuntimeAssetRegistry registry = AssetDatabase.LoadAssetAtPath<RuntimeAssetRegistry>(RegistryAssetPath);
            if (registry == null)
            {
                registry = ScriptableObject.CreateInstance<RuntimeAssetRegistry>();
                AssetDatabase.CreateAsset(registry, RegistryAssetPath);
            }

            GameObject rockPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RockPrefabPath);
            Material jadeMat = AssetDatabase.LoadAssetAtPath<Material>(JadeMaterialPath);
            AudioClip smashClip = AssetDatabase.LoadAssetAtPath<AudioClip>(SmashClipPath);

            string[] rockGuids = AssetDatabase.FindAssets("t:RockData");
            List<RockData> rockList = new List<RockData>(rockGuids.Length);
            for (int i = 0; i < rockGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(rockGuids[i]);
                RockData data = AssetDatabase.LoadAssetAtPath<RockData>(path);
                if (data != null)
                {
                    rockList.Add(data);
                }
            }
            rockList.Sort((a, b) => string.CompareOrdinal(a.name, b.name));

            Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            Shader particlesUnlitShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            Shader jadeShader = AssetDatabase.LoadAssetAtPath<Shader>(JadeShaderPath);
            if (jadeShader == null)
            {
                jadeShader = Shader.Find("SeekingForJade/JadeInternalURP");
            }

            if (failOnMissing)
            {
                if (rockPrefab == null)
                {
                    throw new BuildFailedException($"[BuildAssetRegistry] Missing required prefab at '{RockPrefabPath}'.");
                }
                if (jadeMat == null)
                {
                    throw new BuildFailedException($"[BuildAssetRegistry] Missing required material at '{JadeMaterialPath}'.");
                }
                if (rockList.Count == 0)
                {
                    throw new BuildFailedException("[BuildAssetRegistry] No RockData assets found in the project.");
                }
            }

            registry.PopulateInEditor(
                rockPrefab,
                jadeMat,
                smashClip,
                rockList.ToArray(),
                litShader,
                unlitShader,
                particlesUnlitShader,
                jadeShader);

            EditorUtility.SetDirty(registry);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return registry;
        }

        public void OnPreprocessBuild(BuildReport report)
        {
            EnsureRegistryPopulated(failOnMissing: true);

            if (!PlayerSettings.runInBackground)
            {
                Debug.LogWarning("[BuildAssetRegistry] PlayerSettings.runInBackground is false. Enabling it is strongly recommended for NGO/Vivox multiplayer.");
            }
        }
    }
}
