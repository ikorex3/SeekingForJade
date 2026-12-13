using System;
using System.Collections.Generic;
using SeekingForJade.Jade;
using UnityEngine;

namespace SeekingForJade.Core
{
    /// <summary>
    /// Serialized runtime registry stored in Assets/Resources/RuntimeAssetRegistry.asset.
    /// Ensures standalone player builds can resolve canonical prefabs, materials, RockData assets,
    /// audio clips, and URP shaders without duplicating prefabs or breaking NGO GlobalObjectIdHash values.
    /// </summary>
    public sealed class RuntimeAssetRegistry : ScriptableObject
    {
        private const string ResourcePath = "RuntimeAssetRegistry";

        [Header("Core Prefabs & Materials")]
        [SerializeField] private GameObject proceduralRockNetworkPrefab;
        [SerializeField] private Material jadeInternalMaterial;
        [SerializeField] private AudioClip rockImpactSmashClip;

        [Header("Boulder Data")]
        [SerializeField] private RockData[] rockDataEntries = Array.Empty<RockData>();

        [Header("Runtime Shaders")]
        [SerializeField] private Shader urpLitShader;
        [SerializeField] private Shader urpUnlitShader;
        [SerializeField] private Shader urpParticlesUnlitShader;
        [SerializeField] private Shader jadeInternalShader;

        private static RuntimeAssetRegistry cachedInstance;
        private static bool hasAttemptedLoad;
        private static Dictionary<string, RockData> rockDataLookup;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            cachedInstance = null;
            hasAttemptedLoad = false;
            rockDataLookup = null;
        }

        public static RuntimeAssetRegistry Instance
        {
            get
            {
                if (!hasAttemptedLoad && cachedInstance == null)
                {
                    hasAttemptedLoad = true;
                    cachedInstance = Resources.Load<RuntimeAssetRegistry>(ResourcePath);
                }
                return cachedInstance;
            }
        }

        public static GameObject GetProceduralRockNetworkPrefab()
        {
            RuntimeAssetRegistry registry = Instance;
            return registry != null ? registry.proceduralRockNetworkPrefab : null;
        }

        public static Material GetJadeInternalMaterial()
        {
            RuntimeAssetRegistry registry = Instance;
            return registry != null ? registry.jadeInternalMaterial : null;
        }

        public static AudioClip GetRockImpactSmashClip()
        {
            RuntimeAssetRegistry registry = Instance;
            return registry != null ? registry.rockImpactSmashClip : null;
        }

        public static RockData[] GetAllRockData()
        {
            RuntimeAssetRegistry registry = Instance;
            if (registry == null || registry.rockDataEntries == null)
            {
                return Array.Empty<RockData>();
            }
            return registry.rockDataEntries;
        }

        public static RockData GetRockDataByName(string rockDataName)
        {
            if (string.IsNullOrEmpty(rockDataName)) return null;

            if (rockDataLookup == null)
            {
                rockDataLookup = new Dictionary<string, RockData>(StringComparer.Ordinal);
                RockData[] entries = GetAllRockData();
                for (int i = 0; i < entries.Length; i++)
                {
                    RockData entry = entries[i];
                    if (entry != null && !rockDataLookup.ContainsKey(entry.name))
                    {
                        rockDataLookup.Add(entry.name, entry);
                    }
                }
            }

            return rockDataLookup.TryGetValue(rockDataName, out RockData result) ? result : null;
        }

        public static Shader GetShader(string shaderName)
        {
            RuntimeAssetRegistry registry = Instance;
            if (registry != null && !string.IsNullOrEmpty(shaderName))
            {
                switch (shaderName)
                {
                    case "Universal Render Pipeline/Lit":
                        if (registry.urpLitShader != null) return registry.urpLitShader;
                        break;
                    case "Universal Render Pipeline/Unlit":
                        if (registry.urpUnlitShader != null) return registry.urpUnlitShader;
                        break;
                    case "Universal Render Pipeline/Particles/Unlit":
                        if (registry.urpParticlesUnlitShader != null) return registry.urpParticlesUnlitShader;
                        break;
                    case "SeekingForJade/JadeInternalURP":
                        if (registry.jadeInternalShader != null) return registry.jadeInternalShader;
                        break;
                }
            }

            Shader found = !string.IsNullOrEmpty(shaderName) ? Shader.Find(shaderName) : null;
            if (found != null) return found;

            return registry != null ? registry.urpLitShader : null;
        }

#if UNITY_EDITOR
        public void PopulateInEditor(
            GameObject rockPrefab,
            Material jadeMat,
            AudioClip smashClip,
            RockData[] rockEntries,
            Shader litShader,
            Shader unlitShader,
            Shader particlesUnlitShader,
            Shader jadeShader)
        {
            proceduralRockNetworkPrefab = rockPrefab;
            jadeInternalMaterial = jadeMat;
            rockImpactSmashClip = smashClip;
            rockDataEntries = rockEntries ?? Array.Empty<RockData>();
            urpLitShader = litShader;
            urpUnlitShader = unlitShader;
            urpParticlesUnlitShader = particlesUnlitShader;
            jadeInternalShader = jadeShader;
            rockDataLookup = null;
        }
#endif
    }
}
