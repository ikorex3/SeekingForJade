using System;
using UnityEngine;

namespace SeekingForJade.Jade
{
    public enum BoulderOrigin
    {
        RiverGravel = 0,
        MountainQuarry = 1,
        MoSha = 2,
        OldMineLaoKeng = 3,
        SnowPeakVein = 4,
        ImperialSanctum = 5
    }

    public static class BoulderOriginUtility
    {
        public static readonly BoulderOrigin[] AllOrigins =
        {
            BoulderOrigin.RiverGravel,
            BoulderOrigin.MountainQuarry,
            BoulderOrigin.MoSha,
            BoulderOrigin.OldMineLaoKeng,
            BoulderOrigin.SnowPeakVein,
            BoulderOrigin.ImperialSanctum
        };

        public static string GetDisplayName(BoulderOrigin origin)
        {
            return origin switch
            {
                BoulderOrigin.RiverGravel => "River Gravel (Shui Shi)",
                BoulderOrigin.MountainQuarry => "Mountain Quarry (Shan Shi)",
                BoulderOrigin.MoSha => "Mo-Sha Black Sand",
                BoulderOrigin.OldMineLaoKeng => "Old Mine (Lao Keng)",
                BoulderOrigin.SnowPeakVein => "Snow Peak Vein (Xue Feng)",
                BoulderOrigin.ImperialSanctum => "Imperial Sanctum (Long Mai)",
                _ => "River Gravel"
            };
        }

        public static string GetShortTag(BoulderOrigin origin)
        {
            return origin switch
            {
                BoulderOrigin.RiverGravel => "RIVER GRAVEL",
                BoulderOrigin.MountainQuarry => "MOUNTAIN QUARRY",
                BoulderOrigin.MoSha => "MO-SHA BLACK",
                BoulderOrigin.OldMineLaoKeng => "OLD MINE · LAO KENG",
                BoulderOrigin.SnowPeakVein => "SNOW PEAK VEIN",
                BoulderOrigin.ImperialSanctum => "IMPERIAL SANCTUM",
                _ => "RIVER GRAVEL"
            };
        }

        public static string GetSummaryHint(BoulderOrigin origin)
        {
            return origin switch
            {
                BoulderOrigin.RiverGravel => "Smooth alluvial skin · Balanced water & low cracks",
                BoulderOrigin.MountainQuarry => "Heavy rugged rind · High weight & fissure variance",
                BoulderOrigin.MoSha => "Black iron-sand crust · High-risk Imperial vein odds",
                BoulderOrigin.OldMineLaoKeng => "Ancient weathered skin · Finest glass water & +35% value",
                BoulderOrigin.SnowPeakVein => "Alpine glacial seam · High Ice-White clarity & Frost Core traits",
                BoulderOrigin.ImperialSanctum => "Forbidden inner sanctum · Celestial Emerald & Deity Relic whispers",
                _ => "Natural unworked jadeite boulder"
            };
        }
    }

    [Serializable]
    public struct RarityWeight
    {
        public JadeRarity rarity;
        [Range(0, 100)] public int weight;
    }

    [CreateAssetMenu(fileName = "NewRockData", menuName = "SeekingForJade/Rock Data")]
    public class RockData : ScriptableObject
    {
        [Header("Identity & Origin")]
        public string rockName = "Hpakant River Boulder";
        public BoulderOrigin origin = BoulderOrigin.RiverGravel;
        [TextArea] public string description = "A raw boulder harvested from northern riverbeds. Thick weathered yellowish-brown skin with potential jade core.";

        [Header("Origin Geological Modifiers")]
        [Range(0.75f, 1.6f)] public float originValueMultiplier = 1.0f;
        [Range(-0.25f, 0.25f)] public float translucencyBonus = 0f;
        [Range(-0.25f, 0.25f)] public float purityBonus = 0f;
        [Range(-0.30f, 0.30f)] public float crackRiskModifier = 0f;
        public bool isVipAuctionEligible = false;
        
        [Header("Physical Attributes")]
        public float minWeightKg = 1.5f;
        public float maxWeightKg = 12.0f;
        public float basePurchasePrice = 250f;

        [Header("Visuals & Materials")]
        public Material crustMaterial;
        public Color crustTint = new Color(0.55f, 0.45f, 0.35f);
        public bool isTapeWrappedDefault = false;

        [Header("Rarity Distribution")]
        public RarityWeight[] rarityTable = new RarityWeight[]
        {
            new RarityWeight { rarity = JadeRarity.BrickStone, weight = 50 },
            new RarityWeight { rarity = JadeRarity.BeanGreen, weight = 30 },
            new RarityWeight { rarity = JadeRarity.AppleGreen, weight = 14 },
            new RarityWeight { rarity = JadeRarity.Lavender, weight = 5 },
            new RarityWeight { rarity = JadeRarity.ImperialGlass, weight = 1 }
        };

        [Header("Milestone 11 Taxonomy Bias")]
        [Range(0f, 0.5f)] public float modifierChanceBonus = 0f;
        [Range(0.5f, 3.0f)] public float relicChanceMultiplier = 1.0f;

        public JadeRarity RollRarity(int seed)
        {
            if (rarityTable == null || rarityTable.Length == 0)
                return JadeRarity.BrickStone;

            int totalWeight = 0;
            foreach (var entry in rarityTable)
            {
                totalWeight += entry.weight;
            }

            if (totalWeight <= 0) return JadeRarity.BrickStone;

            var rng = new System.Random(seed);
            int roll = rng.Next(0, totalWeight);
            int cumulative = 0;

            foreach (var entry in rarityTable)
            {
                cumulative += entry.weight;
                if (roll < cumulative)
                {
                    return entry.rarity;
                }
            }

            return rarityTable[0].rarity;
        }
    }
}
