using System;
using System.Text;
using UnityEngine;

namespace SeekingForJade.Jade
{
    public enum JadeRarity
    {
        BrickStone = 0,       // Worthless grey/white limestone rock
        BeanGreen = 1,        // Common, light opaque green
        AppleGreen = 2,       // Rare, vibrant solid emerald green
        Lavender = 3,         // Epic, rare purple/violet tone
        ImperialGlass = 4,    // Legendary, hyper-translucent glowing deep emerald
        IceWhite = 5,         // Glacial mutton-fat translucent white jade
        HoneyAmber = 6,       // Warm golden honey-amber jadeite
        CelestialEmerald = 7  // Mythic sanctum deep celestial emerald
    }

    [Flags]
    public enum JadeModifier : ushort
    {
        None = 0,
        StarlightFlecked = 1 << 0,
        DragonVein = 1 << 1,
        FrostCore = 1 << 2,
        ThunderCharged = 1 << 3,
        AncientMoss = 1 << 4,
        Moonlit = 1 << 5
    }

    public enum JadeDeityRelic : byte
    {
        None = 0,
        JadeDragonSeal = 1,
        CelestialLotusOrb = 2,
        EmperorsPhoenixFan = 3
    }

    public static class JadeRarityUtility
    {
        public static readonly JadeRarity[] AllRaritiesOrdered =
        {
            JadeRarity.BrickStone,
            JadeRarity.BeanGreen,
            JadeRarity.AppleGreen,
            JadeRarity.IceWhite,
            JadeRarity.Lavender,
            JadeRarity.HoneyAmber,
            JadeRarity.ImperialGlass,
            JadeRarity.CelestialEmerald
        };

        public static int GetTierRank(JadeRarity rarity)
        {
            return rarity switch
            {
                JadeRarity.BrickStone => 0,
                JadeRarity.BeanGreen => 1,
                JadeRarity.AppleGreen => 2,
                JadeRarity.IceWhite => 3,
                JadeRarity.Lavender => 4,
                JadeRarity.HoneyAmber => 5,
                JadeRarity.ImperialGlass => 6,
                JadeRarity.CelestialEmerald => 7,
                _ => 0
            };
        }

        public static bool IsAtLeast(JadeRarity actual, JadeRarity required)
        {
            return GetTierRank(actual) >= GetTierRank(required);
        }

        public static JadeRarity GetNextRarityUp(JadeRarity current)
        {
            int rank = GetTierRank(current);
            int nextIdx = Mathf.Min(rank + 1, AllRaritiesOrdered.Length - 1);
            return AllRaritiesOrdered[nextIdx];
        }

        public static string GetDisplayName(JadeRarity rarity)
        {
            return rarity switch
            {
                JadeRarity.BrickStone => "Brick Stone",
                JadeRarity.BeanGreen => "Bean Green",
                JadeRarity.AppleGreen => "Apple Green",
                JadeRarity.IceWhite => "Ice White",
                JadeRarity.Lavender => "Lavender",
                JadeRarity.HoneyAmber => "Honey Amber",
                JadeRarity.ImperialGlass => "Imperial Glass",
                JadeRarity.CelestialEmerald => "Celestial Emerald",
                _ => rarity.ToString()
            };
        }

        public static string GetCompendiumLabel(JadeRarity rarity)
        {
            return rarity switch
            {
                JadeRarity.BrickStone => "Brick Stone (Scrap)",
                JadeRarity.BeanGreen => "Bean Green (Common)",
                JadeRarity.AppleGreen => "Apple Green (Rare)",
                JadeRarity.IceWhite => "Ice White (Glacial)",
                JadeRarity.Lavender => "Lavender (Epic)",
                JadeRarity.HoneyAmber => "Honey Amber (Exotic)",
                JadeRarity.ImperialGlass => "Imperial Glass (Legendary)",
                JadeRarity.CelestialEmerald => "Celestial Emerald (Mythic)",
                _ => rarity.ToString()
            };
        }

        public static string GetTorchHueLabel(JadeRarity rarity)
        {
            return rarity switch
            {
                JadeRarity.CelestialEmerald => "Celestial Emerald (Mythic Sanctum!)",
                JadeRarity.ImperialGlass => "Imperial Emerald (Legendary!)",
                JadeRarity.HoneyAmber => "Warm Honey-Amber Gold (Exotic!)",
                JadeRarity.Lavender => "Soft Violet / Lavender",
                JadeRarity.IceWhite => "Mutton-Fat Glacial White",
                JadeRarity.AppleGreen => "Fresh Apple Green",
                JadeRarity.BeanGreen => "Muted Bean Green",
                _ => "Chalky Grey Stone"
            };
        }

        public static string GetLoreNote(JadeRarity rarity)
        {
            return rarity switch
            {
                JadeRarity.CelestialEmerald => "Sacred deepest-seam emerald saturated with liquid glass water.",
                JadeRarity.ImperialGlass => "Museum-grade emerald-green glass species coveted by dynastic courts.",
                JadeRarity.HoneyAmber => "Warm golden caramel inclusions fused under ancient alpine pressure.",
                JadeRarity.Lavender => "Velvety manganese-tinted violet jadeite of serene clarity.",
                JadeRarity.IceWhite => "Translucent snow-ice sheen prized for delicate ceremonial carvings.",
                JadeRarity.AppleGreen => "Lush spring-leaf green favored by bazaar jewelers and collectors.",
                JadeRarity.BeanGreen => "Earthy pale celadon jadeite, reliable for everyday bangles.",
                _ => "Dry calcareous host rock with minimal mineral jade crystallization."
            };
        }
    }

    public static class JadeModifierUtility
    {
        public static readonly JadeModifier[] AllModifiers =
        {
            JadeModifier.StarlightFlecked,
            JadeModifier.DragonVein,
            JadeModifier.FrostCore,
            JadeModifier.ThunderCharged,
            JadeModifier.AncientMoss,
            JadeModifier.Moonlit
        };

        public static JadeModifier RollModifiers(int seed, BoulderOrigin origin, bool isNightMarket, float luckBonus)
        {
            var rng = new System.Random(seed ^ 0x29A7C3);
            float originBonus = origin switch
            {
                BoulderOrigin.MountainQuarry => 0.05f,
                BoulderOrigin.MoSha => 0.10f,
                BoulderOrigin.SnowPeakVein => 0.14f,
                BoulderOrigin.OldMineLaoKeng => 0.16f,
                BoulderOrigin.ImperialSanctum => 0.24f,
                _ => 0.0f
            };

            float firstChance = Mathf.Clamp(0.22f + originBonus + luckBonus, 0.05f, 0.85f);
            if (rng.NextDouble() > firstChance) return JadeModifier.None;

            JadeModifier mask = PickWeightedModifier(rng, origin, isNightMarket, JadeModifier.None);

            float secondChance = Mathf.Clamp(0.06f + originBonus * 0.50f + luckBonus * 0.75f, 0.02f, 0.48f);
            if (rng.NextDouble() <= secondChance)
            {
                mask |= PickWeightedModifier(rng, origin, isNightMarket, mask);

                float thirdChance = Mathf.Clamp(0.015f + luckBonus * 0.35f, 0.01f, 0.22f);
                if (rng.NextDouble() <= thirdChance)
                {
                    mask |= PickWeightedModifier(rng, origin, isNightMarket, mask);
                }
            }

            return mask;
        }

        private static JadeModifier PickWeightedModifier(System.Random rng, BoulderOrigin origin, bool isNightMarket, JadeModifier exclude)
        {
            int totalWeight = 0;
            for (int i = 0; i < AllModifiers.Length; i++)
            {
                JadeModifier candidate = AllModifiers[i];
                if ((exclude & candidate) != 0) continue;
                totalWeight += GetBiomeWeight(candidate, origin, isNightMarket);
            }

            if (totalWeight <= 0) return JadeModifier.None;

            int roll = rng.Next(0, totalWeight);
            int accum = 0;
            for (int i = 0; i < AllModifiers.Length; i++)
            {
                JadeModifier candidate = AllModifiers[i];
                if ((exclude & candidate) != 0) continue;
                accum += GetBiomeWeight(candidate, origin, isNightMarket);
                if (roll < accum) return candidate;
            }

            return JadeModifier.None;
        }

        private static int GetBiomeWeight(JadeModifier mod, BoulderOrigin origin, bool isNightMarket)
        {
            int weight = 10;
            if (origin == BoulderOrigin.SnowPeakVein && (mod == JadeModifier.FrostCore || mod == JadeModifier.StarlightFlecked))
                weight += 14;
            if (origin == BoulderOrigin.OldMineLaoKeng && (mod == JadeModifier.AncientMoss || mod == JadeModifier.DragonVein))
                weight += 14;
            if (origin == BoulderOrigin.ImperialSanctum && (mod == JadeModifier.DragonVein || mod == JadeModifier.ThunderCharged || mod == JadeModifier.StarlightFlecked))
                weight += 14;
            if (origin == BoulderOrigin.MoSha && (mod == JadeModifier.Moonlit || mod == JadeModifier.ThunderCharged))
                weight += 10;
            if (isNightMarket && mod == JadeModifier.Moonlit)
                weight *= 3;
            return weight;
        }

        public static int CountModifiers(JadeModifier mods)
        {
            int count = 0;
            for (int i = 0; i < AllModifiers.Length; i++)
            {
                if ((mods & AllModifiers[i]) != 0) count++;
            }
            return count;
        }

        public static float GetTotalValueMultiplier(JadeModifier mods)
        {
            if (mods == JadeModifier.None) return 1.0f;

            float mult = 1.0f;
            if ((mods & JadeModifier.StarlightFlecked) != 0) mult *= 1.25f;
            if ((mods & JadeModifier.DragonVein) != 0) mult *= 1.35f;
            if ((mods & JadeModifier.FrostCore) != 0) mult *= 1.20f;
            if ((mods & JadeModifier.ThunderCharged) != 0) mult *= 1.30f;
            if ((mods & JadeModifier.AncientMoss) != 0) mult *= 1.18f;
            if ((mods & JadeModifier.Moonlit) != 0) mult *= 1.28f;

            int count = CountModifiers(mods);
            if (count == 2) mult *= 1.12f;
            else if (count >= 3) mult *= 1.28f;

            return mult;
        }

        public static string GetDisplayName(JadeModifier singleFlag)
        {
            return singleFlag switch
            {
                JadeModifier.StarlightFlecked => "Starlight-Flecked",
                JadeModifier.DragonVein => "Dragon Vein",
                JadeModifier.FrostCore => "Frost Core",
                JadeModifier.ThunderCharged => "Thunder-Charged",
                JadeModifier.AncientMoss => "Ancient Moss",
                JadeModifier.Moonlit => "Moonlit",
                _ => "Natural"
            };
        }

        public static string GetShortEffectLabel(JadeModifier singleFlag)
        {
            return singleFlag switch
            {
                JadeModifier.StarlightFlecked => "Starlight-Flecked (+25%)",
                JadeModifier.DragonVein => "Dragon Vein (+35%)",
                JadeModifier.FrostCore => "Frost Core (+20%)",
                JadeModifier.ThunderCharged => "Thunder-Charged (+30%)",
                JadeModifier.AncientMoss => "Ancient Moss (+18%)",
                JadeModifier.Moonlit => "Moonlit (+28%)",
                _ => ""
            };
        }

        public static string GetShortTags(JadeModifier mods)
        {
            if (mods == JadeModifier.None) return "";

            StringBuilder sb = new StringBuilder(64);
            for (int i = 0; i < AllModifiers.Length; i++)
            {
                if ((mods & AllModifiers[i]) == 0) continue;
                if (sb.Length > 0) sb.Append(" · ");
                sb.Append(GetDisplayName(AllModifiers[i]));
            }
            return sb.ToString();
        }

        public static string GetLoreNote(JadeModifier mods)
        {
            if (mods == JadeModifier.None) return "";
            if ((mods & JadeModifier.DragonVein) != 0) return "Crimson-gold serpentine mineral vein coursing cleanly through the heart.";
            if ((mods & JadeModifier.ThunderCharged) != 0) return "Electric violet-gold lattice formed by ancient geomagnetic strikes.";
            if ((mods & JadeModifier.Moonlit) != 0) return "Cool silver-lavender adularescence shimmering softly in lantern light.";
            if ((mods & JadeModifier.StarlightFlecked) != 0) return "Microscopic pyrite stars scattered inside translucent stone.";
            if ((mods & JadeModifier.FrostCore) != 0) return "Glacial ice-feather fractures magnifying optical depth.";
            if ((mods & JadeModifier.AncientMoss) != 0) return "Centuries-old botanical chlorite plumes suspended in mineral glass.";
            return "";
        }

        public static void GetVisualAccent(JadeModifier mods, out Color accentColor, out float shimmerIntensity, out float veinScaleMult)
        {
            if (mods == JadeModifier.None)
            {
                accentColor = new Color(0.82f, 0.72f, 0.36f, 1f);
                shimmerIntensity = 0f;
                veinScaleMult = 1f;
                return;
            }

            Vector3 sum = Vector3.zero;
            int count = 0;
            float maxShimmer = 0f;
            float scale = 1f;

            if ((mods & JadeModifier.StarlightFlecked) != 0) { sum += new Vector3(0.82f, 0.76f, 0.42f); count++; maxShimmer = Mathf.Max(maxShimmer, 0.55f); }
            if ((mods & JadeModifier.DragonVein) != 0) { sum += new Vector3(0.78f, 0.34f, 0.16f); count++; maxShimmer = Mathf.Max(maxShimmer, 0.50f); scale = 1.45f; }
            if ((mods & JadeModifier.FrostCore) != 0) { sum += new Vector3(0.58f, 0.78f, 0.82f); count++; maxShimmer = Mathf.Max(maxShimmer, 0.45f); }
            if ((mods & JadeModifier.ThunderCharged) != 0) { sum += new Vector3(0.66f, 0.48f, 0.82f); count++; maxShimmer = Mathf.Max(maxShimmer, 0.65f); scale = 1.65f; }
            if ((mods & JadeModifier.AncientMoss) != 0) { sum += new Vector3(0.16f, 0.52f, 0.26f); count++; maxShimmer = Mathf.Max(maxShimmer, 0.38f); scale = 1.25f; }
            if ((mods & JadeModifier.Moonlit) != 0) { sum += new Vector3(0.68f, 0.66f, 0.82f); count++; maxShimmer = Mathf.Max(maxShimmer, 0.58f); }

            Vector3 avg = count > 0 ? sum / count : new Vector3(0.8f, 0.72f, 0.38f);
            accentColor = new Color(avg.x, avg.y, avg.z, 1f);
            shimmerIntensity = Mathf.Clamp01(maxShimmer + (count > 1 ? 0.16f : 0f));
            veinScaleMult = scale;
        }
    }

    public static class JadeRelicUtility
    {
        public static readonly JadeDeityRelic[] AllRelics =
        {
            JadeDeityRelic.JadeDragonSeal,
            JadeDeityRelic.CelestialLotusOrb,
            JadeDeityRelic.EmperorsPhoenixFan
        };

        public static JadeDeityRelic TryRollRelicDiscovery(int seed, int zoneTier, bool isHotspot, float relicLuckBonus, float dataMultiplier = 1f)
        {
            // No Mythic Relics in Starter Courtyard (zone 0) or Riverbed (zone 1) to protect early-game economy
            if (zoneTier <= 1) return JadeDeityRelic.None;

            float baseChance = zoneTier switch
            {
                2 => 0.008f,
                _ => 0.015f
            };

            if (isHotspot) baseChance *= 1.40f;
            baseChance += Mathf.Max(0f, relicLuckBonus) * 0.015f;
            baseChance *= Mathf.Clamp(dataMultiplier, 0.5f, 3.0f);

            var rng = new System.Random(seed ^ 0x41B9E7);
            if (rng.NextDouble() > baseChance) return JadeDeityRelic.None;

            return AllRelics[rng.Next(0, AllRelics.Length)];
        }

        public static string GetDisplayName(JadeDeityRelic relic)
        {
            return relic switch
            {
                JadeDeityRelic.JadeDragonSeal => "Jade Dragon Seal",
                JadeDeityRelic.CelestialLotusOrb => "Celestial Lotus Orb",
                JadeDeityRelic.EmperorsPhoenixFan => "Emperor's Phoenix Fan",
                _ => "Unknown Relic"
            };
        }

        public static string GetAuraTitle(JadeDeityRelic relic)
        {
            return relic switch
            {
                JadeDeityRelic.JadeDragonSeal => "+20% Team Appraisal Value",
                JadeDeityRelic.CelestialLotusOrb => "+15% Team Rare Modifier Luck",
                JadeDeityRelic.EmperorsPhoenixFan => "+25% Hotspot & Event Frequency",
                _ => ""
            };
        }

        public static string GetAuraShortTag(JadeDeityRelic relic)
        {
            return relic switch
            {
                JadeDeityRelic.JadeDragonSeal => "+20% Appraisal",
                JadeDeityRelic.CelestialLotusOrb => "+15% Luck",
                JadeDeityRelic.EmperorsPhoenixFan => "+25% Events",
                _ => ""
            };
        }

        public static string GetLoreNote(JadeDeityRelic relic)
        {
            return relic switch
            {
                JadeDeityRelic.JadeDragonSeal => "Dynastic imperial jade seal blessed by the Jade Deity. Sell for fortune or showcase for +20% team appraisals.",
                JadeDeityRelic.CelestialLotusOrb => "Suspended lotus calyx cradling a pure celestial core. Showcase for +15% team rare modifier luck.",
                JadeDeityRelic.EmperorsPhoenixFan => "Spread ceremonial jade fan radiating solar Qi. Showcase for +25% hotspot rotation speed & richer veins.",
                _ => ""
            };
        }

        public static int GetBaseValue(JadeDeityRelic relic)
        {
            return relic switch
            {
                JadeDeityRelic.JadeDragonSeal => 7500,
                JadeDeityRelic.CelestialLotusOrb => 8800,
                JadeDeityRelic.EmperorsPhoenixFan => 10200,
                _ => 6000
            };
        }

        public static Color GetPrimaryColor(JadeDeityRelic relic)
        {
            return relic switch
            {
                JadeDeityRelic.JadeDragonSeal => new Color(0.06f, 0.72f, 0.40f),
                JadeDeityRelic.CelestialLotusOrb => new Color(0.18f, 0.76f, 0.64f),
                JadeDeityRelic.EmperorsPhoenixFan => new Color(0.76f, 0.60f, 0.20f),
                _ => new Color(0.06f, 0.74f, 0.42f)
            };
        }

        public static Color GetVeinColor(JadeDeityRelic relic)
        {
            return relic switch
            {
                JadeDeityRelic.JadeDragonSeal => new Color(0.78f, 0.64f, 0.22f),
                JadeDeityRelic.CelestialLotusOrb => new Color(0.62f, 0.80f, 0.76f),
                JadeDeityRelic.EmperorsPhoenixFan => new Color(0.16f, 0.68f, 0.42f),
                _ => new Color(0.12f, 0.80f, 0.54f)
            };
        }

        public static Color GetAuraLightColor(JadeDeityRelic relic)
        {
            return relic switch
            {
                JadeDeityRelic.JadeDragonSeal => new Color(0.32f, 0.90f, 0.52f),
                JadeDeityRelic.CelestialLotusOrb => new Color(0.42f, 0.92f, 0.86f),
                JadeDeityRelic.EmperorsPhoenixFan => new Color(0.95f, 0.76f, 0.34f),
                _ => new Color(0.45f, 0.92f, 0.62f)
            };
        }
    }

    [Serializable]
    public struct JadeQuality
    {
        public JadeRarity rarity;
        [Range(0f, 1f)] public float translucency;   // Light penetration capability
        [Range(0f, 1f)] public float purity;         // Freedom from dark spots/cotton
        [Range(0f, 1f)] public float crackSeverity;  // Structural fractures lowering value
        public Color primaryColor;
        public Color veinColor;
        public float basePricePerKg;

        public static JadeQuality Generate(JadeRarity rarity, int seed)
        {
            var rng = new System.Random(seed);
            float t = (float)rng.NextDouble();
            float p = (float)rng.NextDouble();
            float c = (float)rng.NextDouble();

            JadeQuality quality = new JadeQuality { rarity = rarity };

            switch (rarity)
            {
                case JadeRarity.BrickStone:
                    quality.translucency = Mathf.Lerp(0.02f, 0.1f, t);
                    quality.purity = Mathf.Lerp(0.1f, 0.4f, p);
                    quality.crackSeverity = Mathf.Lerp(0.2f, 0.8f, c);
                    quality.primaryColor = new Color(0.72f, 0.70f, 0.65f); // Ash grey/chalk
                    quality.veinColor = new Color(0.55f, 0.52f, 0.48f);
                    quality.basePricePerKg = 4f;
                    break;

                case JadeRarity.BeanGreen:
                    quality.translucency = Mathf.Lerp(0.15f, 0.35f, t);
                    quality.purity = Mathf.Lerp(0.4f, 0.75f, p);
                    quality.crackSeverity = Mathf.Lerp(0.1f, 0.5f, c);
                    quality.primaryColor = new Color(0.38f, 0.65f, 0.35f); // Muted pea green
                    quality.veinColor = new Color(0.25f, 0.48f, 0.22f);
                    quality.basePricePerKg = 26f;
                    break;

                case JadeRarity.AppleGreen:
                    quality.translucency = Mathf.Lerp(0.4f, 0.7f, t);
                    quality.purity = Mathf.Lerp(0.6f, 0.9f, p);
                    quality.crackSeverity = Mathf.Lerp(0.05f, 0.4f, c);
                    quality.primaryColor = new Color(0.15f, 0.78f, 0.32f); // Fresh vibrant green
                    quality.veinColor = new Color(0.08f, 0.55f, 0.20f);
                    quality.basePricePerKg = 95f;
                    break;

                case JadeRarity.IceWhite:
                    quality.translucency = Mathf.Lerp(0.78f, 0.96f, t);
                    quality.purity = Mathf.Lerp(0.75f, 0.95f, p);
                    quality.crackSeverity = Mathf.Lerp(0.02f, 0.24f, c);
                    quality.primaryColor = new Color(0.76f, 0.81f, 0.79f); // Mutton-fat glacial white (<= 0.82 luminance)
                    quality.veinColor = new Color(0.54f, 0.68f, 0.69f);
                    quality.basePricePerKg = 150f;
                    break;

                case JadeRarity.Lavender:
                    quality.translucency = Mathf.Lerp(0.5f, 0.8f, t);
                    quality.purity = Mathf.Lerp(0.65f, 0.92f, p);
                    quality.crackSeverity = Mathf.Lerp(0.05f, 0.35f, c);
                    quality.primaryColor = new Color(0.65f, 0.45f, 0.78f); // Soft violet
                    quality.veinColor = new Color(0.45f, 0.25f, 0.60f);
                    quality.basePricePerKg = 240f;
                    break;

                case JadeRarity.HoneyAmber:
                    quality.translucency = Mathf.Lerp(0.62f, 0.88f, t);
                    quality.purity = Mathf.Lerp(0.68f, 0.92f, p);
                    quality.crackSeverity = Mathf.Lerp(0.03f, 0.28f, c);
                    quality.primaryColor = new Color(0.80f, 0.56f, 0.18f); // Warm honey amber
                    quality.veinColor = new Color(0.58f, 0.30f, 0.08f);
                    quality.basePricePerKg = 420f;
                    break;

                case JadeRarity.ImperialGlass:
                    quality.translucency = Mathf.Lerp(0.85f, 1.0f, t);
                    quality.purity = Mathf.Lerp(0.85f, 0.99f, p);
                    quality.crackSeverity = Mathf.Lerp(0.0f, 0.2f, c);
                    quality.primaryColor = new Color(0.05f, 0.80f, 0.42f); // Glowing emerald
                    quality.veinColor = new Color(0.04f, 0.82f, 0.52f);
                    quality.basePricePerKg = 950f;
                    break;

                case JadeRarity.CelestialEmerald:
                    quality.translucency = Mathf.Lerp(0.92f, 1.0f, t);
                    quality.purity = Mathf.Lerp(0.90f, 1.0f, p);
                    quality.crackSeverity = Mathf.Lerp(0.0f, 0.12f, c);
                    quality.primaryColor = new Color(0.04f, 0.72f, 0.38f); // Deep mythic celestial emerald
                    quality.veinColor = new Color(0.14f, 0.80f, 0.58f);
                    quality.basePricePerKg = 1500f;
                    break;
            }

            return quality;
        }

        public int CalculateValue(float weightKg, float exposedJadeRatio = 1f, float cutEfficiency = 1f)
        {
            float purityMultiplier = Mathf.Lerp(0.3f, 1.5f, purity);
            float translucencyMultiplier = Mathf.Lerp(0.5f, 2.0f, translucency);
            float crackPenalty = Mathf.Lerp(1.0f, 0.2f, crackSeverity);

            float totalValue = weightKg * basePricePerKg * purityMultiplier * translucencyMultiplier * crackPenalty * exposedJadeRatio * cutEfficiency;
            return Mathf.Max(5, Mathf.RoundToInt(totalValue));
        }
    }
}
