using System;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace SeekingForJade.Jade
{
    public enum CutMethod
    {
        None = 0,
        PrecisionSaw = 1,
        RoughSmash = 2
    }

    [System.Serializable]
    public struct RockNetworkState : INetworkSerializable, IEquatable<RockNetworkState>
    {
        public int RockSeed;
        public FixedString64Bytes RockDataName;
        public float WeightKg;
        public JadeRarity Rarity;
        public float Translucency;
        public float Purity;
        public float CrackSeverity;
        public Color PrimaryColor;
        public Color VeinColor;
        public float BasePricePerKg;
        public bool IsInitialized;
        public bool IsSliced;
        public bool IsTapeWrapped;
        public CutMethod CutMethod;
        public float CutEfficiency;
        public bool IsMarketDisplay;
        public int MarketPrice;
        public Vector3 SliceLocalPoint;
        public Vector3 SliceLocalNormal;
        public bool IsPositiveSide;

        // Milestone 4: Lapidary processing state
        public bool HasWindow;
        public float WindowQuality;
        public float PolishLevel;
        public CraftedForm CraftedForm;
        public float CraftQuality;
        public bool HasCoreDrilled;

        // Milestone 5: Specialized geological origins
        public BoulderOrigin Origin;
        public float OriginValueMultiplier;

        // Milestone 11: Stackable rare modifiers & Relics of the Jade Deity
        public JadeModifier Modifiers;
        public JadeDeityRelic RelicType;
        public bool IsStationMounted;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref RockSeed);
            serializer.SerializeValue(ref RockDataName);
            serializer.SerializeValue(ref WeightKg);
            serializer.SerializeValue(ref Rarity);
            serializer.SerializeValue(ref Translucency);
            serializer.SerializeValue(ref Purity);
            serializer.SerializeValue(ref CrackSeverity);
            serializer.SerializeValue(ref PrimaryColor);
            serializer.SerializeValue(ref VeinColor);
            serializer.SerializeValue(ref BasePricePerKg);
            serializer.SerializeValue(ref IsInitialized);
            serializer.SerializeValue(ref IsSliced);
            serializer.SerializeValue(ref IsTapeWrapped);
            serializer.SerializeValue(ref CutMethod);
            serializer.SerializeValue(ref CutEfficiency);
            serializer.SerializeValue(ref IsMarketDisplay);
            serializer.SerializeValue(ref MarketPrice);

            serializer.SerializeValue(ref SliceLocalPoint.x);
            serializer.SerializeValue(ref SliceLocalPoint.y);
            serializer.SerializeValue(ref SliceLocalPoint.z);

            serializer.SerializeValue(ref SliceLocalNormal.x);
            serializer.SerializeValue(ref SliceLocalNormal.y);
            serializer.SerializeValue(ref SliceLocalNormal.z);

            serializer.SerializeValue(ref IsPositiveSide);

            serializer.SerializeValue(ref HasWindow);
            serializer.SerializeValue(ref WindowQuality);
            serializer.SerializeValue(ref PolishLevel);
            serializer.SerializeValue(ref CraftedForm);
            serializer.SerializeValue(ref CraftQuality);
            serializer.SerializeValue(ref HasCoreDrilled);

            serializer.SerializeValue(ref Origin);
            serializer.SerializeValue(ref OriginValueMultiplier);
            serializer.SerializeValue(ref Modifiers);
            serializer.SerializeValue(ref RelicType);
            serializer.SerializeValue(ref IsStationMounted);
        }

        public bool Equals(RockNetworkState other)
        {
            return RockSeed == other.RockSeed &&
                   RockDataName.Equals(other.RockDataName) &&
                   Mathf.Approximately(WeightKg, other.WeightKg) &&
                   Rarity == other.Rarity &&
                   Mathf.Approximately(Translucency, other.Translucency) &&
                   Mathf.Approximately(Purity, other.Purity) &&
                   Mathf.Approximately(CrackSeverity, other.CrackSeverity) &&
                   PrimaryColor == other.PrimaryColor &&
                   VeinColor == other.VeinColor &&
                   Mathf.Approximately(BasePricePerKg, other.BasePricePerKg) &&
                   IsInitialized == other.IsInitialized &&
                   IsSliced == other.IsSliced &&
                   IsTapeWrapped == other.IsTapeWrapped &&
                   CutMethod == other.CutMethod &&
                   Mathf.Approximately(CutEfficiency, other.CutEfficiency) &&
                   IsMarketDisplay == other.IsMarketDisplay &&
                   MarketPrice == other.MarketPrice &&
                   SliceLocalPoint == other.SliceLocalPoint &&
                   SliceLocalNormal == other.SliceLocalNormal &&
                   IsPositiveSide == other.IsPositiveSide &&
                   HasWindow == other.HasWindow &&
                   Mathf.Approximately(WindowQuality, other.WindowQuality) &&
                   Mathf.Approximately(PolishLevel, other.PolishLevel) &&
                   CraftedForm == other.CraftedForm &&
                   Mathf.Approximately(CraftQuality, other.CraftQuality) &&
                   HasCoreDrilled == other.HasCoreDrilled &&
                   Origin == other.Origin &&
                   Mathf.Approximately(OriginValueMultiplier, other.OriginValueMultiplier) &&
                   Modifiers == other.Modifiers &&
                   RelicType == other.RelicType &&
                   IsStationMounted == other.IsStationMounted;
        }
    }

    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    [RequireComponent(typeof(NetworkObject), typeof(NetworkTransform))]
    public class ProceduralRock : NetworkBehaviour
    {
        [Header("Data Definition")]
        [SerializeField] private RockData rockData;
        [SerializeField] private int rockSeed;

        [Header("Generated Attributes")]
        [SerializeField] private float weightKg;
        [SerializeField] private JadeQuality quality;
        [SerializeField] private BoulderOrigin boulderOrigin = BoulderOrigin.RiverGravel;
        [SerializeField] private float originValueMultiplier = 1.0f;
        [SerializeField] private bool isInitialized = false;
        [SerializeField] private bool isSliced = false;
        [SerializeField] private bool isTapeWrapped = false;

        [Header("Cutting & Valuation")]
        [SerializeField] private CutMethod cutMethod = CutMethod.None;
        [SerializeField] private float cutEfficiency = 1.0f;

        [Header("Lapidary Processing")]
        [SerializeField] private bool hasWindow = false;
        [SerializeField] private float windowQuality = 0f;
        [SerializeField] private float polishLevel = 0f;
        [SerializeField] private CraftedForm craftedForm = CraftedForm.RawBoulder;
        [SerializeField] private float craftQuality = 1f;
        [SerializeField] private bool hasCoreDrilled = false;
        [SerializeField] private JadeModifier modifiers = JadeModifier.None;
        [SerializeField] private JadeDeityRelic relicType = JadeDeityRelic.None;

        [Header("Market Display")]
        [SerializeField] private bool isMarketDisplay = false;
        [SerializeField] private int marketPrice = 0;
        [SerializeField] private bool isStationMounted = false;

        [Header("Slice Synchronization")]
        [SerializeField] private Vector3 sliceLocalPoint = Vector3.zero;
        [SerializeField] private Vector3 sliceLocalNormal = Vector3.zero;
        [SerializeField] private bool isPositiveSide = true;

        [Header("Network State")]
        public NetworkVariable<RockNetworkState> NetState = new(
            writePerm: NetworkVariableWritePermission.Server
        );

        private MeshRenderer meshRenderer;
        private MaterialPropertyBlock propertyBlock;

        private int currentMeshSeed = 0;
        private Vector3 appliedSliceNormal = Vector3.zero;
        private Vector3 appliedSlicePoint = Vector3.zero;
        private bool appliedSliceSide = true;
        private CraftedForm appliedCraftedForm = CraftedForm.RawBoulder;
        private JadeDeityRelic appliedRelicType = JadeDeityRelic.None;

        // Kai Chuang peeking window child visual
        private GameObject windowPatchObj;
        private MeshRenderer windowPatchRenderer;

        // Subsurface optical inspection light
        private GameObject haloObj;
        private Light haloLight;
        private float haloTimer = 0f;

        public RockData Data => rockData;
        public int Seed => rockSeed;
        public float WeightKg => weightKg;
        public JadeQuality Quality => quality;
        public BoulderOrigin Origin => boulderOrigin;
        public float OriginValueMultiplier => originValueMultiplier;
        public bool IsSliced => isSliced;
        public bool IsTapeWrapped => isTapeWrapped;
        public CutMethod Method => cutMethod;
        public float CutEfficiency => cutEfficiency;
        public bool IsMarketDisplay => isMarketDisplay;
        public int MarketPrice => marketPrice;
        public bool IsStationMounted => isStationMounted;

        public bool HasWindow => hasWindow;
        public float WindowQuality => windowQuality;
        public float PolishLevel => polishLevel;
        public CraftedForm Form => craftedForm;
        public float CraftQuality => craftQuality;
        public bool HasCoreDrilled => hasCoreDrilled;
        public JadeModifier Modifiers => modifiers;
        public JadeDeityRelic RelicType => relicType;
        public bool IsDeityRelic => relicType != JadeDeityRelic.None || craftedForm == CraftedForm.DeityRelic;
        public bool HasExposedJade => isSliced || hasWindow || craftedForm != CraftedForm.RawBoulder || IsDeityRelic;

        public override void OnNetworkSpawn()
        {
            NetState.OnValueChanged += OnRockStateChanged;

            if (IsServer)
            {
                if (isSliced && craftedForm == CraftedForm.RawBoulder)
                {
                    craftedForm = CraftedForm.CutSlab;
                }

                if (isInitialized)
                {
                    PushLocalStateToNetwork();
                }
                else if (rockData != null || rockSeed != 0)
                {
                    Initialize(rockData, rockSeed != 0 ? rockSeed : UnityEngine.Random.Range(100000, 999999));
                }
            }
            else
            {
                if (NetState.Value.IsInitialized)
                {
                    ApplyNetworkState(NetState.Value);
                }
            }
        }

        public override void OnNetworkDespawn()
        {
            NetState.OnValueChanged -= OnRockStateChanged;
        }

        private void OnRockStateChanged(RockNetworkState previousValue, RockNetworkState newValue)
        {
            if (!IsServer)
            {
                ApplyNetworkState(newValue);
            }
        }

        public void ApplyNetworkState(RockNetworkState state)
        {
            rockSeed = state.RockSeed;
            weightKg = state.WeightKg;
            quality.rarity = state.Rarity;
            quality.translucency = state.Translucency;
            quality.purity = state.Purity;
            quality.crackSeverity = state.CrackSeverity;
            quality.primaryColor = state.PrimaryColor;
            quality.veinColor = state.VeinColor;
            quality.basePricePerKg = state.BasePricePerKg;
            isInitialized = state.IsInitialized;
            isSliced = state.IsSliced;
            isTapeWrapped = state.IsTapeWrapped;
            cutMethod = state.CutMethod;
            cutEfficiency = state.CutEfficiency;
            isMarketDisplay = state.IsMarketDisplay;
            marketPrice = state.MarketPrice;
            isStationMounted = state.IsStationMounted;
            sliceLocalPoint = state.SliceLocalPoint;
            sliceLocalNormal = state.SliceLocalNormal;
            isPositiveSide = state.IsPositiveSide;

            hasWindow = state.HasWindow;
            windowQuality = state.WindowQuality;
            polishLevel = state.PolishLevel;
            craftedForm = state.CraftedForm;
            craftQuality = state.CraftQuality;
            hasCoreDrilled = state.HasCoreDrilled;
            boulderOrigin = state.Origin;
            originValueMultiplier = state.OriginValueMultiplier > 0.01f ? state.OriginValueMultiplier : 1.0f;
            modifiers = state.Modifiers;
            relicType = state.RelicType;

            if (rockData == null && !state.RockDataName.IsEmpty)
            {
                rockData = ProceduralRockGenerator.GetRockDataByName(state.RockDataName.ToString());
            }

            if (CraftedFormUtility.IsSolidJadeForm(craftedForm))
            {
                ApplyCraftedFormMesh(craftedForm, relicType);
            }
            else
            {
                if (rockData != null && rockData.crustMaterial != null)
                {
                    if (meshRenderer == null) meshRenderer = GetComponent<MeshRenderer>();
                    if (meshRenderer != null)
                    {
                        Material[] mats = meshRenderer.sharedMaterials;
                        if (mats == null || mats.Length <= 1)
                        {
                            if (meshRenderer.sharedMaterial != rockData.crustMaterial)
                            {
                                meshRenderer.sharedMaterial = rockData.crustMaterial;
                            }
                        }
                        else if (mats[0] != rockData.crustMaterial)
                        {
                            mats[0] = rockData.crustMaterial;
                            meshRenderer.sharedMaterials = mats;
                        }
                    }
                }

                if (TryGetComponent<MeshFilter>(out var filter) && rockSeed != 0)
                {
                    if (!isSliced && (currentMeshSeed != rockSeed || filter.sharedMesh == null || appliedCraftedForm != craftedForm))
                    {
                        Mesh generatedMesh = ProceduralRockGenerator.GenerateMeshForSeed(rockSeed);
                        filter.sharedMesh = generatedMesh;

                        if (TryGetComponent<MeshCollider>(out var col))
                        {
                            col.sharedMesh = generatedMesh;
                            col.convex = true;
                        }
                        currentMeshSeed = rockSeed;
                        appliedSliceNormal = Vector3.zero;
                        appliedSlicePoint = Vector3.zero;
                        appliedCraftedForm = craftedForm;
                    }

                    if (isSliced && sliceLocalNormal != Vector3.zero)
                    {
                        if (appliedSliceNormal != sliceLocalNormal || appliedSlicePoint != sliceLocalPoint || appliedSliceSide != isPositiveSide || filter.sharedMesh == null || currentMeshSeed != rockSeed)
                        {
                            if (filter.sharedMesh == null || currentMeshSeed != rockSeed)
                            {
                                Mesh baseMesh = ProceduralRockGenerator.GenerateMeshForSeed(rockSeed);
                                filter.sharedMesh = baseMesh;
                                currentMeshSeed = rockSeed;
                            }

                            Material capMat = LoadJadeInternalMaterial();
                            SeekingForJade.Slicing.MeshSlicer.SliceSingleSideLocal(gameObject, sliceLocalPoint, sliceLocalNormal, capMat, isPositiveSide);
                            appliedSliceNormal = sliceLocalNormal;
                            appliedSlicePoint = sliceLocalPoint;
                            appliedSliceSide = isPositiveSide;
                            appliedCraftedForm = craftedForm;
                        }
                    }
                }
            }

            if (TryGetComponent<Rigidbody>(out var rb))
            {
                bool isCarried = TryGetComponent<NetworkTransform>(out var nt) && !nt.enabled;
                if (!isCarried)
                {
                    rb.isKinematic = isMarketDisplay;
                }
            }

            UpdateWindowPatchVisual();
            ApplyVisualProperties();
        }

        public RockNetworkState CaptureNetworkState()
        {
            FixedString64Bytes dataName = rockData != null ? new FixedString64Bytes(rockData.name) : default;
            return new RockNetworkState
            {
                RockSeed = rockSeed,
                RockDataName = dataName,
                WeightKg = weightKg,
                Rarity = quality.rarity,
                Translucency = quality.translucency,
                Purity = quality.purity,
                CrackSeverity = quality.crackSeverity,
                PrimaryColor = quality.primaryColor,
                VeinColor = quality.veinColor,
                BasePricePerKg = quality.basePricePerKg,
                IsInitialized = isInitialized,
                IsSliced = isSliced,
                IsTapeWrapped = isTapeWrapped,
                CutMethod = cutMethod,
                CutEfficiency = cutEfficiency,
                IsMarketDisplay = isMarketDisplay,
                MarketPrice = marketPrice,
                IsStationMounted = isStationMounted,
                SliceLocalPoint = sliceLocalPoint,
                SliceLocalNormal = sliceLocalNormal,
                IsPositiveSide = isPositiveSide,
                HasWindow = hasWindow,
                WindowQuality = windowQuality,
                PolishLevel = polishLevel,
                CraftedForm = craftedForm,
                CraftQuality = craftQuality,
                HasCoreDrilled = hasCoreDrilled,
                Origin = boulderOrigin,
                OriginValueMultiplier = originValueMultiplier,
                Modifiers = modifiers,
                RelicType = relicType
            };
        }

        public void ServerRestoreSavedState(RockNetworkState state)
        {
            if (IsSpawned && !IsServer) return;

            ApplyNetworkState(state);
            PushLocalStateToNetwork();
        }

        public void PushLocalStateToNetwork()
        {
            if (!IsSpawned || !IsServer) return;

            NetState.Value = CaptureNetworkState();
        }

        public void SetSliceData(Vector3 localPoint, Vector3 localNormal, bool positiveSide)
        {
            isSliced = true;
            if (craftedForm == CraftedForm.RawBoulder)
            {
                craftedForm = CraftedForm.CutSlab;
            }
            sliceLocalPoint = localPoint;
            sliceLocalNormal = localNormal;
            isPositiveSide = positiveSide;
            UpdateWindowPatchVisual();
            PushLocalStateToNetwork();
        }

        public void SetTapeWrapped(bool wrapped)
        {
            isTapeWrapped = wrapped;
            ApplyVisualProperties();
            PushLocalStateToNetwork();
        }

        public void SetMarketDisplay(bool display, int price)
        {
            isMarketDisplay = display;
            marketPrice = price;

            if (TryGetComponent<Rigidbody>(out var rb))
            {
                rb.isKinematic = display;
            }
            PushLocalStateToNetwork();
        }

        public void ServerSetStationMounted(bool mounted)
        {
            if (IsSpawned && !IsServer) return;

            isStationMounted = mounted;
            PushLocalStateToNetwork();
        }

        public void PurchaseFromMarket()
        {
            isMarketDisplay = false;
            if (TryGetComponent<Rigidbody>(out var rb))
            {
                rb.isKinematic = false;
            }
            PushLocalStateToNetwork();
        }

        // --- Milestone 4: Server-Authoritative Lapidary Mutations ---

        public void ServerApplyWindow(float quality01)
        {
            if (IsSpawned && !IsServer) return;

            hasWindow = true;
            windowQuality = Mathf.Clamp01(quality01);
            isTapeWrapped = false; // Window grinding removes outer packing tape
            UpdateWindowPatchVisual();
            ApplyVisualProperties();
            PushLocalStateToNetwork();
        }

        public void ServerMarkCoreDrilled()
        {
            if (IsSpawned && !IsServer) return;

            hasCoreDrilled = true;
            weightKg = Mathf.Max(0.4f, weightKg * 0.60f);
            PushLocalStateToNetwork();
        }

        public void ServerInitializeCraftedPiece(ProceduralRock source, CraftedForm form, float newWeightKg, float craftQuality01)
        {
            if (IsSpawned && !IsServer) return;

            if (source != null)
            {
                rockData = source.rockData;
                rockSeed = source.rockSeed;
                quality = source.quality;
                boulderOrigin = source.boulderOrigin;
                originValueMultiplier = source.originValueMultiplier > 0.01f ? source.originValueMultiplier : 1.0f;
                modifiers = source.modifiers;
                relicType = source.relicType;
            }

            weightKg = Mathf.Max(0.25f, newWeightKg);
            isTapeWrapped = false;
            isSliced = true;
            cutMethod = CutMethod.PrecisionSaw;
            cutEfficiency = 1.0f;
            isMarketDisplay = false;
            marketPrice = 0;
            isStationMounted = false;
            hasWindow = false;
            hasCoreDrilled = false;
            craftedForm = form;
            craftQuality = Mathf.Clamp01(craftQuality01);
            polishLevel = 0.25f;
            isInitialized = true;

            ApplyCraftedFormMesh(form, relicType);
            UpdateWindowPatchVisual();
            ApplyVisualProperties();
            PushLocalStateToNetwork();
        }

        public void ServerApplyCarvedForm(CraftedForm form, float craftQuality01)
        {
            if (IsSpawned && !IsServer) return;

            craftedForm = form;
            craftQuality = Mathf.Clamp01(craftQuality01);
            isSliced = true;
            isTapeWrapped = false;
            hasWindow = false;
            cutMethod = CutMethod.PrecisionSaw;
            cutEfficiency = 1.0f;
            weightKg = Mathf.Max(0.2f, weightKg * CraftedFormUtility.GetWeightRetention(form));

            ApplyCraftedFormMesh(form, relicType);
            UpdateWindowPatchVisual();
            ApplyVisualProperties();
            PushLocalStateToNetwork();
        }

        public void ServerConfigureAsDeityRelic(JadeDeityRelic relic)
        {
            if (IsSpawned && !IsServer) return;
            if (relic == JadeDeityRelic.None) return;

            relicType = relic;
            craftedForm = CraftedForm.DeityRelic;
            isSliced = true;
            isTapeWrapped = false;
            hasWindow = false;
            hasCoreDrilled = false;
            cutMethod = CutMethod.PrecisionSaw;
            cutEfficiency = 1.0f;
            craftQuality = 1.0f;
            polishLevel = 0.80f;
            weightKg = Mathf.Clamp(weightKg, 2.2f, 4.5f);
            isInitialized = true;

            quality.rarity = JadeRarity.CelestialEmerald;
            quality.translucency = 0.98f;
            quality.purity = 0.99f;
            quality.crackSeverity = 0f;
            quality.primaryColor = JadeRelicUtility.GetPrimaryColor(relic);
            quality.veinColor = JadeRelicUtility.GetVeinColor(relic);
            quality.basePricePerKg = JadeRelicUtility.GetBaseValue(relic) / Mathf.Max(1f, weightKg);

            ApplyCraftedFormMesh(CraftedForm.DeityRelic, relic);
            UpdateWindowPatchVisual();
            ApplyVisualProperties();
            PushLocalStateToNetwork();
        }

        public void ServerSetPolishLevel(float polish01)
        {
            if (IsSpawned && !IsServer) return;

            polishLevel = Mathf.Clamp01(polish01);
            ApplyVisualProperties();
            PushLocalStateToNetwork();
        }

        public void ServerAddModifier(JadeModifier extraModifier)
        {
            if (IsSpawned && !IsServer) return;
            if (extraModifier == JadeModifier.None) return;

            modifiers |= extraModifier;
            if ((extraModifier & JadeModifier.FrostCore) != 0)
            {
                quality.translucency = Mathf.Clamp01(quality.translucency + 0.08f);
            }

            ApplyVisualProperties();
            PushLocalStateToNetwork();
        }

        public void ServerClampToProgressionCap(JadeRarity maxRarity, float maxWeightKg)
        {
            if (IsSpawned && !IsServer) return;

            bool changed = false;

            if (JadeRarityUtility.GetTierRank(quality.rarity) > JadeRarityUtility.GetTierRank(maxRarity))
            {
                quality = JadeQuality.Generate(maxRarity, rockSeed ^ 0x51C3);
                changed = true;
            }

            if (maxWeightKg > 0.5f && weightKg > maxWeightKg)
            {
                weightKg = maxWeightKg;
                changed = true;
            }

            if (changed)
            {
                ApplyVisualProperties();
                PushLocalStateToNetwork();
            }
        }

        public void ServerForceRarityForAdmin(JadeRarity rarity, float weightOverride = 4.2f)
        {
            if (IsSpawned && !IsServer) return;

            quality = JadeQuality.Generate(rarity, rockSeed ^ 0xA1D2);
            weightKg = Mathf.Max(1.0f, weightOverride);
            ApplyVisualProperties();
            PushLocalStateToNetwork();
        }

        public void ServerApplyHotspotBonus(bool boostRarity, float extraValueMultiplier)
        {
            ServerApplyHotspotBonus(boostRarity ? 1 : 0, extraValueMultiplier, boostRarity ? 0.35f : 0f, false);
        }

        public void ServerApplyHotspotBonus(int raritySteps, float extraValueMultiplier, float extraModifierLuck, bool guaranteeModifier)
        {
            if (IsSpawned && !IsServer) return;

            for (int step = 0; step < raritySteps; step++)
            {
                if (JadeRarityUtility.GetTierRank(quality.rarity) < JadeRarityUtility.GetTierRank(JadeRarity.CelestialEmerald))
                {
                    quality = JadeQuality.Generate(JadeRarityUtility.GetNextRarityUp(quality.rarity), rockSeed ^ (0x5F3759 + step * 97));
                    if (rockData != null)
                    {
                        quality.translucency = Mathf.Clamp01(quality.translucency + rockData.translucencyBonus);
                        quality.purity = Mathf.Clamp01(quality.purity + rockData.purityBonus);
                        quality.crackSeverity = Mathf.Clamp01(quality.crackSeverity + rockData.crackRiskModifier);
                    }
                }
            }

            if (quality.rarity != JadeRarity.BrickStone && (guaranteeModifier || extraModifierLuck > 0f))
            {
                bool nightActive = SeekingForJade.Environment.DayNightCycleManager.Instance != null &&
                                   SeekingForJade.Environment.DayNightCycleManager.Instance.IsNightMarketActive;
                JadeModifier rolled = JadeModifierUtility.RollModifiers(
                    rockSeed ^ 0x9E3779,
                    boulderOrigin,
                    nightActive,
                    guaranteeModifier ? 1.0f : extraModifierLuck
                );
                if (guaranteeModifier && rolled == JadeModifier.None)
                {
                    rolled = JadeModifierUtility.AllModifiers[Mathf.Abs(rockSeed) % JadeModifierUtility.AllModifiers.Length];
                }
                modifiers |= rolled;
                if ((rolled & JadeModifier.FrostCore) != 0)
                {
                    quality.translucency = Mathf.Clamp01(quality.translucency + 0.08f);
                }
            }

            if (extraValueMultiplier > 1.0f)
            {
                float safeBase = originValueMultiplier > 0.01f ? originValueMultiplier : 1.0f;
                originValueMultiplier = Mathf.Clamp(safeBase * extraValueMultiplier, 0.5f, 3.5f);
            }

            ApplyVisualProperties();
            PushLocalStateToNetwork();
        }

        private void Awake()
        {
            meshRenderer = GetComponent<MeshRenderer>();
            propertyBlock = new MaterialPropertyBlock();

            // Migrate legacy pre-sliced scene rocks to CutSlab so Milestone 4 stations accept them
            if (isSliced && craftedForm == CraftedForm.RawBoulder)
            {
                craftedForm = CraftedForm.CutSlab;
            }

            if (TryGetComponent<MeshFilter>(out var filter))
            {
                if (filter.sharedMesh == null || filter.sharedMesh.name.Contains("Rock Type"))
                {
                    Mesh generatedMesh = ProceduralRockGenerator.GenerateMeshForSeed(123456);
                    filter.sharedMesh = generatedMesh;
                    if (TryGetComponent<MeshCollider>(out var col))
                    {
                        col.sharedMesh = generatedMesh;
                        col.convex = true;
                    }
                }
            }
        }

        private void Start()
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening)
            {
                if (!isInitialized)
                {
                    Initialize(rockData, UnityEngine.Random.Range(100000, 999999));
                }
            }
        }

        private void Update()
        {
            if (haloTimer > 0f)
            {
                haloTimer -= Time.deltaTime;
                if (haloTimer <= 0f && haloLight != null)
                {
                    haloLight.enabled = false;
                }
            }
        }

        public void Initialize(RockData data, int seed)
        {
            rockData = data;
            rockSeed = seed;
            isSliced = false;
            cutMethod = CutMethod.None;
            cutEfficiency = 1.0f;
            isMarketDisplay = false;
            marketPrice = 0;
            isStationMounted = false;
            sliceLocalPoint = Vector3.zero;
            sliceLocalNormal = Vector3.zero;
            isPositiveSide = true;
            hasWindow = false;
            windowQuality = 0f;
            polishLevel = 0f;
            craftedForm = CraftedForm.RawBoulder;
            craftQuality = 1f;
            hasCoreDrilled = false;
            modifiers = JadeModifier.None;
            relicType = JadeDeityRelic.None;
            currentMeshSeed = 0;
            appliedSliceNormal = Vector3.zero;
            appliedSlicePoint = Vector3.zero;
            appliedSliceSide = true;
            appliedCraftedForm = CraftedForm.RawBoulder;
            appliedRelicType = JadeDeityRelic.None;

            if (TryGetComponent<MeshFilter>(out var filter) && rockSeed != 0)
            {
                Mesh generatedMesh = ProceduralRockGenerator.GenerateMeshForSeed(rockSeed);
                filter.sharedMesh = generatedMesh;

                if (TryGetComponent<MeshCollider>(out var col))
                {
                    col.sharedMesh = generatedMesh;
                    col.convex = true;
                }
                currentMeshSeed = rockSeed;
            }

            var rng = new System.Random(seed);
            if (rockData != null)
            {
                weightKg = Mathf.Lerp(rockData.minWeightKg, rockData.maxWeightKg, (float)rng.NextDouble());
                JadeRarity rolledRarity = rockData.RollRarity(seed + 17);
                quality = JadeQuality.Generate(rolledRarity, seed + 99);
                isTapeWrapped = rockData.isTapeWrappedDefault;

                boulderOrigin = rockData.origin;
                originValueMultiplier = Mathf.Max(0.5f, rockData.originValueMultiplier);
                quality.translucency = Mathf.Clamp01(quality.translucency + rockData.translucencyBonus);
                quality.purity = Mathf.Clamp01(quality.purity + rockData.purityBonus);
                quality.crackSeverity = Mathf.Clamp01(quality.crackSeverity + rockData.crackRiskModifier);
            }
            else
            {
                weightKg = 5.0f;
                quality = JadeQuality.Generate(JadeRarity.BeanGreen, seed);
                boulderOrigin = BoulderOrigin.RiverGravel;
                originValueMultiplier = 1.0f;
            }

            if (quality.rarity != JadeRarity.BrickStone)
            {
                float relicLuck = SeekingForJade.Economy.TrophyShowcaseStation.GetRelicModifierLuckBonus();
                float charmLuck = SeekingForJade.Economy.WorkshopUpgradeStation.GetCharmModifierLuckBonus();
                float dataLuck = rockData != null ? rockData.modifierChanceBonus : 0f;
                bool isNightMarket = SeekingForJade.Environment.DayNightCycleManager.Instance != null &&
                                     SeekingForJade.Environment.DayNightCycleManager.Instance.IsNightMarketActive;
                modifiers = JadeModifierUtility.RollModifiers(seed, boulderOrigin, isNightMarket, relicLuck + charmLuck + dataLuck);
                if ((modifiers & JadeModifier.FrostCore) != 0)
                {
                    quality.translucency = Mathf.Clamp01(quality.translucency + 0.08f);
                }
            }

            if (TryGetComponent<RockImpactBreaker>(out var breaker))
            {
                breaker.ResetBreaker();
            }

            UpdateWindowPatchVisual();
            ApplyVisualProperties();
            isInitialized = true;
            PushLocalStateToNetwork();
        }

        public void CopyFromParent(ProceduralRock parent, float sliceWeight)
        {
            rockData = parent.rockData;
            rockSeed = parent.rockSeed;
            quality = parent.quality;
            boulderOrigin = parent.boulderOrigin;
            originValueMultiplier = parent.originValueMultiplier > 0.01f ? parent.originValueMultiplier : 1.0f;
            weightKg = sliceWeight;
            isTapeWrapped = parent.isTapeWrapped;
            isSliced = true;
            cutMethod = parent.cutMethod;
            cutEfficiency = parent.cutEfficiency;
            hasWindow = false;
            windowQuality = 0f;
            polishLevel = parent.polishLevel;
            craftedForm = parent.craftedForm == CraftedForm.RawBoulder ? CraftedForm.CutSlab : parent.craftedForm;
            craftQuality = parent.craftQuality;
            hasCoreDrilled = parent.hasCoreDrilled;
            isStationMounted = false;
            modifiers = parent.modifiers;
            relicType = parent.relicType;
            isInitialized = true;
            sliceLocalPoint = parent.sliceLocalPoint;
            sliceLocalNormal = parent.sliceLocalNormal;
            isPositiveSide = parent.isPositiveSide;
            UpdateWindowPatchVisual();
            ApplyVisualProperties();
            PushLocalStateToNetwork();
        }

        public void MarkAsSawCut(float efficiency = 1.0f)
        {
            isSliced = true;
            if (craftedForm == CraftedForm.RawBoulder)
            {
                craftedForm = CraftedForm.CutSlab;
            }
            cutMethod = CutMethod.PrecisionSaw;
            cutEfficiency = Mathf.Clamp(efficiency, 0.25f, 1.25f);
            UpdateWindowPatchVisual();
            ApplyVisualProperties();
            PushLocalStateToNetwork();
        }

        public void MarkAsSliced()
        {
            isSliced = true;
            if (craftedForm == CraftedForm.RawBoulder)
            {
                craftedForm = CraftedForm.CutSlab;
            }
            if (cutMethod == CutMethod.None)
            {
                cutMethod = CutMethod.PrecisionSaw;
                cutEfficiency = 1.0f;
            }
            UpdateWindowPatchVisual();
            PushLocalStateToNetwork();
        }

        public void ApplyCrudeBreakPenalty()
        {
            isSliced = true;
            if (craftedForm == CraftedForm.RawBoulder)
            {
                craftedForm = CraftedForm.CutSlab;
            }
            cutMethod = CutMethod.RoughSmash;
            cutEfficiency = 0.40f;
            quality.crackSeverity = Mathf.Clamp01(quality.crackSeverity + 0.45f);
            UpdateWindowPatchVisual();
            ApplyVisualProperties();
            PushLocalStateToNetwork();
        }

        /// <summary>
        /// Real-time optical inspection. Projects a subsurface halo through the crust
        /// reflecting internal jade color saturation and translucency depth.
        /// </summary>
        public void InspectWithLight(Vector3 hitPoint, Vector3 hitNormal, Color torchColor, float torchIntensity, int mode, bool highPowerUv = false)
        {
            if (isTapeWrapped && !(highPowerUv && mode == 2))
            {
                if (haloLight != null) haloLight.enabled = false;
                return;
            }

            if (haloObj == null)
            {
                haloObj = new GameObject("SubsurfaceOpticalHalo");
                haloObj.transform.SetParent(transform);
                haloLight = haloObj.AddComponent<Light>();
                haloLight.type = LightType.Point;
                haloLight.shadows = LightShadows.None;
            }

            haloObj.transform.position = hitPoint + hitNormal * 0.14f;

            Color haloColor = Color.Lerp(quality.primaryColor, torchColor, isTapeWrapped ? 0.45f : 0.15f);
            haloLight.color = haloColor;
            float baseRange = Mathf.Lerp(0.35f, 0.95f, quality.translucency);
            float baseIntensity = Mathf.Lerp(0.22f, 1.15f, quality.translucency);
            haloLight.range = highPowerUv ? baseRange * 1.22f : baseRange;
            haloLight.intensity = isTapeWrapped ? baseIntensity * 0.48f : (highPowerUv ? Mathf.Min(1.35f, baseIntensity * 1.18f) : baseIntensity);
            haloLight.enabled = true;

            haloTimer = 0.15f;
        }

        private void ApplyCraftedFormMesh(CraftedForm form, JadeDeityRelic relic = JadeDeityRelic.None)
        {
            if (appliedCraftedForm == form && appliedRelicType == relic && TryGetComponent<MeshFilter>(out var checkFilter) && checkFilter.sharedMesh != null)
            {
                return;
            }

            Mesh craftedMesh = LapidaryMeshGenerator.GenerateForForm(form, relic);
            if (craftedMesh == null) return;

            if (TryGetComponent<MeshFilter>(out var mf))
            {
                mf.sharedMesh = craftedMesh;
            }

            if (meshRenderer == null) meshRenderer = GetComponent<MeshRenderer>();
            Material jadeMat = LoadJadeInternalMaterial();
            if (meshRenderer != null && jadeMat != null)
            {
                meshRenderer.sharedMaterials = new Material[] { jadeMat };
            }

            if (TryGetComponent<MeshCollider>(out var col))
            {
                col.sharedMesh = null;
                col.sharedMesh = craftedMesh;
                col.convex = true;
            }

            appliedCraftedForm = form;
            appliedRelicType = relic;
        }

        private void UpdateWindowPatchVisual()
        {
            bool shouldShow = hasWindow && craftedForm == CraftedForm.RawBoulder && !isSliced;

            if (!shouldShow)
            {
                if (windowPatchObj != null) windowPatchObj.SetActive(false);
                return;
            }

            if (windowPatchObj == null)
            {
                Transform existing = transform.Find("KaiChuangWindow");
                if (existing != null)
                {
                    windowPatchObj = existing.gameObject;
                }
                else
                {
                    windowPatchObj = new GameObject("KaiChuangWindow");
                    windowPatchObj.transform.SetParent(transform, false);
                    windowPatchObj.transform.localPosition = new Vector3(0f, 0.255f, 0f);
                    windowPatchObj.transform.localRotation = Quaternion.identity;

                    MeshFilter wmf = windowPatchObj.AddComponent<MeshFilter>();
                    wmf.sharedMesh = LapidaryMeshGenerator.GenerateWindowPatchMesh();
                    windowPatchRenderer = windowPatchObj.AddComponent<MeshRenderer>();
                    Material jadeMat = LoadJadeInternalMaterial();
                    if (jadeMat != null)
                    {
                        windowPatchRenderer.sharedMaterial = jadeMat;
                    }
                }
            }

            if (windowPatchRenderer == null)
            {
                windowPatchRenderer = windowPatchObj.GetComponent<MeshRenderer>();
            }

            windowPatchObj.SetActive(true);
        }

        public static void ApplyJadeMaterialProperties(MeshRenderer renderer, int submeshIndex, RockNetworkState state, bool setBaseColor, MaterialPropertyBlock blockBuffer = null)
        {
            if (renderer == null) return;

            MaterialPropertyBlock block = blockBuffer ?? new MaterialPropertyBlock();
            float smoothness = Mathf.Lerp(0.45f, 0.98f, state.PolishLevel);

            JadeModifierUtility.GetVisualAccent(state.Modifiers, out Color accentColor, out float shimmerIntensity, out float veinScaleMult);
            float relicStrength = state.RelicType != JadeDeityRelic.None ? 1.0f : 0.0f;
            if (relicStrength > 0.5f && shimmerIntensity < 0.65f)
            {
                shimmerIntensity = 0.65f;
                accentColor = JadeRelicUtility.GetAuraLightColor(state.RelicType);
            }

            if (submeshIndex >= 0) renderer.GetPropertyBlock(block, submeshIndex);
            else renderer.GetPropertyBlock(block);

            if (setBaseColor)
            {
                block.SetColor("_BaseColor", state.PrimaryColor);
                block.SetColor("_Color", state.PrimaryColor);
            }
            block.SetColor("_JadePrimaryColor", state.PrimaryColor);
            block.SetColor("_JadeVeinColor", state.VeinColor);
            block.SetFloat("_JadeTranslucency", state.Translucency);
            block.SetFloat("_JadePurity", state.Purity);
            block.SetFloat("_JadeCracks", state.CrackSeverity);
            block.SetFloat("_Smoothness", smoothness);
            block.SetColor("_ModifierAccentColor", accentColor);
            block.SetFloat("_ModifierShimmer", shimmerIntensity);
            block.SetFloat("_VeinScale", 8.0f * veinScaleMult);
            block.SetFloat("_RelicAuraStrength", relicStrength);

            if (submeshIndex >= 0) renderer.SetPropertyBlock(block, submeshIndex);
            else renderer.SetPropertyBlock(block);
        }

        public void ApplyVisualProperties()
        {
            if (meshRenderer == null)
                meshRenderer = GetComponent<MeshRenderer>();

            if (propertyBlock == null)
                propertyBlock = new MaterialPropertyBlock();

            RockNetworkState snapshot = CaptureNetworkState();
            bool isSolidJadePiece = CraftedFormUtility.IsSolidJadeForm(craftedForm);

            ApplyJadeMaterialProperties(meshRenderer, -1, snapshot, setBaseColor: false, propertyBlock);

            if (isSolidJadePiece)
            {
                ApplyJadeMaterialProperties(meshRenderer, 0, snapshot, setBaseColor: true, propertyBlock);
            }
            else if (isTapeWrapped)
            {
                meshRenderer.GetPropertyBlock(propertyBlock, 0);
                Color tapeColor = new Color(0.82f, 0.64f, 0.16f, 1.0f);
                propertyBlock.SetColor("_BaseColor", tapeColor);
                propertyBlock.SetColor("_Color", tapeColor);
                propertyBlock.SetFloat("_Smoothness", 0.72f);
                meshRenderer.SetPropertyBlock(propertyBlock, 0);
            }

            if (isSliced && !isSolidJadePiece && meshRenderer.sharedMaterials != null && meshRenderer.sharedMaterials.Length > 1)
            {
                ApplyJadeMaterialProperties(meshRenderer, 1, snapshot, setBaseColor: true, propertyBlock);
            }

            if (windowPatchRenderer != null && windowPatchObj != null && windowPatchObj.activeSelf)
            {
                ApplyJadeMaterialProperties(windowPatchRenderer, -1, snapshot, setBaseColor: true, propertyBlock);
            }
        }

        [ClientRpc]
        public void BroadcastSmashEffectClientRpc(Vector3 impactPoint, Vector3 surfaceNormal)
        {
            if (!IsServer)
            {
                try
                {
                    SeekingForJade.VFX.RockVFXManager.SpawnSmashImpactVFX(impactPoint, surfaceNormal);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[ProceduralRock] Client smash VFX warning: {ex.Message}");
                }
            }

            if (TryGetComponent<RockImpactBreaker>(out var breaker))
            {
                breaker.PlaySmashAudio(impactPoint);
            }
        }

        public int GetEstimatedValue()
        {
            float polishMult = Mathf.Lerp(1.0f, 1.35f, polishLevel);
            float modifierMult = JadeModifierUtility.GetTotalValueMultiplier(modifiers);

            if (IsDeityRelic)
            {
                float relicBase = JadeRelicUtility.GetBaseValue(relicType);
                return Mathf.Max(500, Mathf.RoundToInt(relicBase * polishMult * modifierMult));
            }

            float exposedRatio = (isSliced || craftedForm != CraftedForm.RawBoulder)
                ? 1.0f
                : (hasWindow ? Mathf.Lerp(0.45f, 0.80f, windowQuality) : 0.20f);

            float craftMult = CraftedFormUtility.GetValueMultiplier(craftedForm, craftQuality);
            float originMult = originValueMultiplier > 0.01f ? originValueMultiplier : 1.0f;
            return quality.CalculateValue(weightKg, exposedRatio, cutEfficiency * craftMult * polishMult * originMult * modifierMult);
        }

        public string GetDisplayLabel()
        {
            if (IsDeityRelic)
            {
                string relicTitle = $"[RELIC] {JadeRelicUtility.GetDisplayName(relicType)}";
                return polishLevel >= 0.95f ? $"{relicTitle} [Mirror Polish]" : relicTitle;
            }

            string rarityName = JadeRarityUtility.GetDisplayName(quality.rarity);
            string baseLabel = craftedForm switch
            {
                CraftedForm.RawBoulder => hasWindow ? $"Windowed {rarityName} Boulder" : $"{rarityName}",
                _ => $"{rarityName} {CraftedFormUtility.GetDisplayName(craftedForm)}"
            };

            if (HasExposedJade && modifiers != JadeModifier.None)
            {
                baseLabel += $" [{JadeModifierUtility.GetShortTags(modifiers)}]";
            }

            if (polishLevel >= 0.95f)
            {
                return $"{baseLabel} [Mirror Polish]";
            }

            return baseLabel;
        }

        public string GetGemologicalLoreSummary()
        {
            if (IsDeityRelic)
            {
                return JadeRelicUtility.GetLoreNote(relicType);
            }
            if (modifiers != JadeModifier.None)
            {
                return JadeModifierUtility.GetLoreNote(modifiers);
            }
            return JadeRarityUtility.GetLoreNote(quality.rarity);
        }

        private static Material LoadJadeInternalMaterial()
        {
            Material regMat = SeekingForJade.Core.RuntimeAssetRegistry.GetJadeInternalMaterial();
            if (regMat != null) return regMat;
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/M_Jade_Internal.mat");
#else
            return Resources.Load<Material>("M_Jade_Internal");
#endif
        }
    }
}
