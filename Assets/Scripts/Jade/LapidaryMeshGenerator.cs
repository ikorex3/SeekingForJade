using System.Collections.Generic;
using UnityEngine;

namespace SeekingForJade.Jade
{
    public enum CraftedForm : byte
    {
        RawBoulder = 0,
        CutSlab = 1,
        CylindricalCore = 2,
        CarvedPendant = 3,
        CarvedBangle = 4,
        CarvedRing = 5,
        CarvedNecklace = 6,
        CarvedFigurine = 7,
        CarvedCeremonialHat = 8,
        FlawedCarving = 9,
        DeityRelic = 10
    }

    public static class CraftedFormUtility
    {
        public static readonly CraftedForm[] AllCompendiumForms =
        {
            CraftedForm.RawBoulder,
            CraftedForm.CutSlab,
            CraftedForm.CylindricalCore,
            CraftedForm.CarvedPendant,
            CraftedForm.CarvedRing,
            CraftedForm.CarvedBangle,
            CraftedForm.CarvedNecklace,
            CraftedForm.CarvedFigurine,
            CraftedForm.CarvedCeremonialHat,
            CraftedForm.FlawedCarving
        };

        public static bool IsSolidJadeForm(CraftedForm form)
        {
            return form != CraftedForm.RawBoulder && form != CraftedForm.CutSlab;
        }

        public static bool IsHeirloomJewelry(CraftedForm form)
        {
            return form == CraftedForm.CarvedPendant ||
                   form == CraftedForm.CarvedBangle ||
                   form == CraftedForm.CarvedRing ||
                   form == CraftedForm.CarvedNecklace ||
                   form == CraftedForm.CarvedFigurine ||
                   form == CraftedForm.CarvedCeremonialHat;
        }

        public static string GetDisplayName(CraftedForm form)
        {
            return form switch
            {
                CraftedForm.RawBoulder => "Windowed Boulder",
                CraftedForm.CutSlab => "Cut Jade Slab",
                CraftedForm.CylindricalCore => "Jade Core",
                CraftedForm.CarvedPendant => "Jade Pendant",
                CraftedForm.CarvedRing => "Jade Signet Ring",
                CraftedForm.CarvedBangle => "Jade Bangle",
                CraftedForm.CarvedNecklace => "Jade Chain Necklace",
                CraftedForm.CarvedFigurine => "Guardian Jade Figurine",
                CraftedForm.CarvedCeremonialHat => "Ceremonial Jade Hat",
                CraftedForm.FlawedCarving => "Flawed Abstract Carving",
                CraftedForm.DeityRelic => "Relic of the Jade Deity",
                _ => "Jade Piece"
            };
        }

        public static string GetCompendiumLabel(CraftedForm form)
        {
            return form switch
            {
                CraftedForm.RawBoulder => "Raw Windowed Boulder",
                CraftedForm.CutSlab => "Precision Cut Slab",
                CraftedForm.CylindricalCore => "Drilled Jade Core (1.35x-1.75x)",
                CraftedForm.CarvedPendant => "Heirloom Jade Pendant (2.8x-3.8x)",
                CraftedForm.CarvedRing => "Carved Signet Ring (3.8x-5.0x)",
                CraftedForm.CarvedBangle => "Polished Jade Bangle (3.1x-4.2x)",
                CraftedForm.CarvedNecklace => "Beaded Jade Necklace (3.5x-4.7x)",
                CraftedForm.CarvedFigurine => "Guardian Lion Figurine (3.2x-4.3x)",
                CraftedForm.CarvedCeremonialHat => "Ceremonial Jade Hat (3.4x-4.6x)",
                CraftedForm.FlawedCarving => "Flawed Chisel Disaster (0.6x-0.85x)",
                _ => GetDisplayName(form)
            };
        }

        public static float GetValueMultiplier(CraftedForm form, float craftQuality)
        {
            float q = Mathf.Clamp01(craftQuality);
            return form switch
            {
                CraftedForm.CylindricalCore => Mathf.Lerp(1.35f, 1.75f, q),
                CraftedForm.CarvedPendant => Mathf.Lerp(2.8f, 3.8f, q),
                CraftedForm.CarvedRing => Mathf.Lerp(3.8f, 5.0f, q),
                CraftedForm.CarvedBangle => Mathf.Lerp(3.1f, 4.2f, q),
                CraftedForm.CarvedNecklace => Mathf.Lerp(3.5f, 4.7f, q),
                CraftedForm.CarvedFigurine => Mathf.Lerp(3.2f, 4.3f, q),
                CraftedForm.CarvedCeremonialHat => Mathf.Lerp(3.4f, 4.6f, q),
                CraftedForm.FlawedCarving => Mathf.Lerp(0.60f, 0.85f, q),
                _ => 1.0f
            };
        }

        public static float GetWeightRetention(CraftedForm form)
        {
            return form switch
            {
                CraftedForm.CarvedRing => 0.35f,
                CraftedForm.CarvedPendant => 0.45f,
                CraftedForm.CarvedBangle => 0.55f,
                CraftedForm.CarvedNecklace => 0.52f,
                CraftedForm.CarvedFigurine => 0.68f,
                CraftedForm.CarvedCeremonialHat => 0.72f,
                CraftedForm.FlawedCarving => 0.38f,
                _ => 0.50f
            };
        }
    }

    /// <summary>
    /// Generates watertight, flat-shaded low-poly meshes for all processed lapidary forms,
    /// flawed workshop failures, and Mythic Relics of the Jade Deity.
    /// </summary>
    public static class LapidaryMeshGenerator
    {
        private static readonly Dictionary<int, Mesh> MeshCache = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            MeshCache.Clear();
        }

        public static Mesh GenerateForForm(CraftedForm form)
        {
            return GenerateForForm(form, JadeDeityRelic.None);
        }

        public static Mesh GenerateForForm(CraftedForm form, JadeDeityRelic relic)
        {
            if (form == CraftedForm.DeityRelic && relic != JadeDeityRelic.None)
            {
                int relicKey = 1000 + (int)relic;
                if (MeshCache.TryGetValue(relicKey, out Mesh cachedRelic) && cachedRelic != null)
                {
                    return cachedRelic;
                }

                Mesh generatedRelic = relic switch
                {
                    JadeDeityRelic.JadeDragonSeal => GenerateJadeDragonSealMesh(),
                    JadeDeityRelic.CelestialLotusOrb => GenerateCelestialLotusOrbMesh(),
                    JadeDeityRelic.EmperorsPhoenixFan => GenerateEmperorsPhoenixFanMesh(),
                    _ => GenerateJadeDragonSealMesh()
                };
                if (generatedRelic != null) MeshCache[relicKey] = generatedRelic;
                return generatedRelic;
            }

            int key = (int)form;
            if (MeshCache.TryGetValue(key, out Mesh cached) && cached != null)
            {
                return cached;
            }

            Mesh mesh = form switch
            {
                CraftedForm.CylindricalCore => GenerateJadeCoreMesh(),
                CraftedForm.CarvedPendant => GenerateJadePendantMesh(),
                CraftedForm.CarvedBangle => GenerateJadeBangleMesh(),
                CraftedForm.CarvedRing => GenerateSignetRingMesh(),
                CraftedForm.CarvedNecklace => GenerateNecklaceMesh(),
                CraftedForm.CarvedFigurine => GenerateFigurineMesh(),
                CraftedForm.CarvedCeremonialHat => GenerateCeremonialHatMesh(),
                CraftedForm.FlawedCarving => GenerateFlawedCarvingMesh(),
                _ => null
            };

            if (mesh != null) MeshCache[key] = mesh;
            return mesh;
        }

        public static Mesh GenerateJadeCoreMesh(float radius = 0.085f, float height = 0.24f, int sides = 12)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            float halfH = height * 0.5f;
            float chamferH = height * 0.08f;
            float innerR = radius * 0.84f;

            Vector3 topCenter = new Vector3(0f, halfH, 0f);
            Vector3 botCenter = new Vector3(0f, -halfH, 0f);

            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides;
                float a1 = (i + 1) * Mathf.PI * 2f / sides;

                float c0 = Mathf.Cos(a0), s0 = Mathf.Sin(a0);
                float c1 = Mathf.Cos(a1), s1 = Mathf.Sin(a1);

                Vector3 tIn0 = new Vector3(c0 * innerR, halfH, s0 * innerR);
                Vector3 tIn1 = new Vector3(c1 * innerR, halfH, s1 * innerR);

                Vector3 tOut0 = new Vector3(c0 * radius, halfH - chamferH, s0 * radius);
                Vector3 tOut1 = new Vector3(c1 * radius, halfH - chamferH, s1 * radius);

                Vector3 bOut0 = new Vector3(c0 * radius, -halfH + chamferH, s0 * radius);
                Vector3 bOut1 = new Vector3(c1 * radius, -halfH + chamferH, s1 * radius);

                Vector3 bIn0 = new Vector3(c0 * innerR, -halfH, s0 * innerR);
                Vector3 bIn1 = new Vector3(c1 * innerR, -halfH, s1 * innerR);

                float u0 = (float)i / sides;
                float u1 = (float)(i + 1) / sides;

                AddFlatTriangle(verts, uvs, tris, topCenter, tIn1, tIn0,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f + c1 * 0.4f, 0.5f + s1 * 0.4f), new Vector2(0.5f + c0 * 0.4f, 0.5f + s0 * 0.4f));
                AddFlatQuad(verts, uvs, tris, tIn0, tIn1, tOut1, tOut0, u0, u1, 0.85f, 1.0f);
                AddFlatQuad(verts, uvs, tris, tOut0, tOut1, bOut1, bOut0, u0, u1, 0.15f, 0.85f);
                AddFlatQuad(verts, uvs, tris, bOut0, bOut1, bIn1, bIn0, u0, u1, 0.0f, 0.15f);
                AddFlatTriangle(verts, uvs, tris, botCenter, bIn0, bIn1,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f + c0 * 0.4f, 0.5f + s0 * 0.4f), new Vector2(0.5f + c1 * 0.4f, 0.5f + s1 * 0.4f));
            }

            return BuildMesh("Lapidary_JadeCore", verts, uvs, tris);
        }

        public static Mesh GenerateJadePendantMesh(float width = 0.14f, float height = 0.20f, float depth = 0.055f)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            float hw = width * 0.5f;
            float hh = height * 0.5f;
            float hd = depth * 0.5f;
            float cw = hw * 0.52f;
            float ch = hh * 0.62f;
            float faceScale = 0.76f;

            Vector2[] ring2D =
            {
                new(0f, hh),
                new(cw, ch),
                new(hw, 0f),
                new(cw, -ch),
                new(0f, -hh),
                new(-cw, -ch),
                new(-hw, 0f),
                new(-cw, ch)
            };

            int n = ring2D.Length;
            Vector3 frontCenter = new Vector3(0f, 0f, hd);
            Vector3 backCenter = new Vector3(0f, 0f, -hd);
            float bevelZ = hd * 0.58f;

            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                Vector2 p0 = ring2D[i];
                Vector2 p1 = ring2D[next];

                Vector3 fIn0 = new Vector3(p0.x * faceScale, p0.y * faceScale, hd);
                Vector3 fIn1 = new Vector3(p1.x * faceScale, p1.y * faceScale, hd);
                Vector3 fOut0 = new Vector3(p0.x, p0.y, bevelZ);
                Vector3 fOut1 = new Vector3(p1.x, p1.y, bevelZ);

                Vector3 bOut0 = new Vector3(p0.x, p0.y, -bevelZ);
                Vector3 bOut1 = new Vector3(p1.x, p1.y, -bevelZ);
                Vector3 bIn0 = new Vector3(p0.x * faceScale, p0.y * faceScale, -hd);
                Vector3 bIn1 = new Vector3(p1.x * faceScale, p1.y * faceScale, -hd);

                Vector2 uv0 = new Vector2(p0.x / width + 0.5f, p0.y / height + 0.5f);
                Vector2 uv1 = new Vector2(p1.x / width + 0.5f, p1.y / height + 0.5f);

                AddFlatTriangle(verts, uvs, tris, frontCenter, fIn0, fIn1, new Vector2(0.5f, 0.5f), uv0, uv1);
                AddFlatQuad(verts, uvs, tris, fIn0, fOut0, fOut1, fIn1, (float)i / n, (float)(i + 1) / n, 0.7f, 1.0f);
                AddFlatQuad(verts, uvs, tris, fOut0, bOut0, bOut1, fOut1, (float)i / n, (float)(i + 1) / n, 0.3f, 0.7f);
                AddFlatQuad(verts, uvs, tris, bOut0, bIn0, bIn1, bOut1, (float)i / n, (float)(i + 1) / n, 0.0f, 0.3f);
                AddFlatTriangle(verts, uvs, tris, backCenter, bIn1, bIn0, new Vector2(0.5f, 0.5f), uv1, uv0);
            }

            EnsureOutwardShell(verts, tris, 0);
            return BuildMesh("Lapidary_JadePendant", verts, uvs, tris);
        }

        public static Mesh GenerateJadeBangleMesh(float majorRadius = 0.135f, float minorRadius = 0.032f, int majorSegs = 16, int minorSegs = 10)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            AppendTorusShell(verts, uvs, tris, Vector3.zero, Quaternion.identity, majorRadius, minorRadius, majorSegs, minorSegs);
            return BuildMesh("Lapidary_JadeBangle", verts, uvs, tris);
        }

        /// <summary>
        /// Beveled octagonal jade signet ring with flared shoulders and raised gem signet tablet.
        /// </summary>
        public static Mesh GenerateSignetRingMesh()
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // Vertical ring band sitting upright so silhouette reads clearly in previews and pedestals
            AppendTorusShell(verts, uvs, tris, new Vector3(0f, -0.015f, 0f), Quaternion.Euler(90f, 0f, 0f), 0.115f, 0.030f, 12, 8);

            // Flared crown mount & octagonal signet bezel sitting atop the band
            AppendTaperedOctagonPrism(verts, uvs, tris,
                new Vector3(0f, 0.095f, 0f), Quaternion.identity,
                bottomRx: 0.058f, bottomRz: 0.052f,
                topRx: 0.072f, topRz: 0.068f,
                height: 0.052f);

            // Raised faceted signet table jewel
            AppendTaperedOctagonPrism(verts, uvs, tris,
                new Vector3(0f, 0.132f, 0f), Quaternion.identity,
                bottomRx: 0.066f, bottomRz: 0.062f,
                topRx: 0.048f, topRz: 0.044f,
                height: 0.026f);

            return BuildMesh("Lapidary_SignetRing", verts, uvs, tris);
        }

        /// <summary>
        /// Multi-bead imperial jade chain collar with centerpiece drop medallion.
        /// </summary>
        public static Mesh GenerateNecklaceMesh()
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // Thin inner connecting collar torus so beads read as one continuous piece
            AppendTorusShell(verts, uvs, tris, new Vector3(0f, 0.02f, 0f), Quaternion.Euler(28f, 0f, 0f), 0.155f, 0.014f, 16, 6);

            // 14 graduated faceted jade beads around the draped collar ring
            int beadCount = 14;
            Quaternion tilt = Quaternion.Euler(28f, 0f, 0f);
            for (int i = 0; i < beadCount; i++)
            {
                float angle = (i / (float)beadCount) * Mathf.PI * 2f;
                Vector3 ringOffset = tilt * new Vector3(Mathf.Sin(angle) * 0.155f, 0f, Mathf.Cos(angle) * 0.155f);
                Vector3 center = new Vector3(0f, 0.02f, 0f) + ringOffset;

                // Larger beads toward the front (+Z)
                float frontWeight = Mathf.Clamp01((Mathf.Cos(angle) + 1f) * 0.5f);
                float r = Mathf.Lerp(0.022f, 0.036f, frontWeight);
                AppendFacetedSphere(verts, uvs, tris, center, new Vector3(r, r, r), subdivisions: 1);
            }

            // Centerpiece imperial amulet drop hanging at the front
            Vector3 pendantCenter = new Vector3(0f, -0.095f, 0.158f);
            AppendTaperedOctagonPrism(verts, uvs, tris,
                pendantCenter, Quaternion.Euler(80f, 0f, 0f),
                bottomRx: 0.046f, bottomRz: 0.058f,
                topRx: 0.034f, topRz: 0.044f,
                height: 0.034f);

            AppendFacetedBox(verts, uvs, tris, new Vector3(0f, -0.045f, 0.155f), Quaternion.Euler(12f, 0f, 0f), new Vector3(0.022f, 0.048f, 0.022f));

            return BuildMesh("Lapidary_JadeNecklace", verts, uvs, tris);
        }

        /// <summary>
        /// Stylized Guardian Jade Lion statuette on a stepped rectangular plinth.
        /// </summary>
        public static Mesh GenerateFigurineMesh()
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // Stepped plinth base
            AppendFacetedBox(verts, uvs, tris, new Vector3(0f, -0.145f, 0f), Quaternion.identity, new Vector3(0.18f, 0.036f, 0.22f));
            AppendFacetedBox(verts, uvs, tris, new Vector3(0f, -0.115f, 0f), Quaternion.identity, new Vector3(0.145f, 0.026f, 0.185f));

            // Seated haunches & upright torso
            AppendFacetedBox(verts, uvs, tris, new Vector3(0f, -0.048f, -0.028f), Quaternion.Euler(16f, 0f, 0f), new Vector3(0.11f, 0.11f, 0.12f));
            AppendFacetedBox(verts, uvs, tris, new Vector3(0f, 0.030f, 0.012f), Quaternion.Euler(-14f, 0f, 0f), new Vector3(0.115f, 0.10f, 0.095f));

            // Front paws braced proudly forward
            AppendFacetedBox(verts, uvs, tris, new Vector3(-0.042f, -0.068f, 0.056f), Quaternion.identity, new Vector3(0.034f, 0.068f, 0.042f));
            AppendFacetedBox(verts, uvs, tris, new Vector3(0.042f, -0.068f, 0.056f), Quaternion.identity, new Vector3(0.034f, 0.068f, 0.042f));

            // Sculpted lion mane & head
            AppendTaperedOctagonPrism(verts, uvs, tris, new Vector3(0f, 0.095f, 0.024f), Quaternion.Euler(78f, 0f, 0f), 0.072f, 0.072f, 0.060f, 0.060f, 0.048f);
            AppendFacetedSphere(verts, uvs, tris, new Vector3(0f, 0.112f, 0.040f), new Vector3(0.056f, 0.054f, 0.060f), 1);

            // Muzzle & upright ears
            AppendFacetedBox(verts, uvs, tris, new Vector3(0f, 0.096f, 0.092f), Quaternion.identity, new Vector3(0.052f, 0.036f, 0.038f));
            AppendFacetedBox(verts, uvs, tris, new Vector3(-0.036f, 0.162f, 0.034f), Quaternion.Euler(0f, 0f, 16f), new Vector3(0.022f, 0.034f, 0.020f));
            AppendFacetedBox(verts, uvs, tris, new Vector3(0.036f, 0.162f, 0.034f), Quaternion.Euler(0f, 0f, -16f), new Vector3(0.022f, 0.034f, 0.020f));

            // Curled guardian tail crest along back
            AppendFacetedBox(verts, uvs, tris, new Vector3(0f, -0.020f, -0.098f), Quaternion.Euler(-22f, 0f, 0f), new Vector3(0.034f, 0.095f, 0.034f));
            AppendFacetedSphere(verts, uvs, tris, new Vector3(0f, 0.036f, -0.108f), new Vector3(0.030f, 0.030f, 0.030f), 1);

            return BuildMesh("Lapidary_GuardianFigurine", verts, uvs, tris);
        }

        /// <summary>
        /// Imperial ceremonial jade crown hat with lotus-petal brim, dome, hairpin, and finial orb.
        /// </summary>
        public static Mesh GenerateCeremonialHatMesh()
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // Ornate headband ring
            AppendTaperedOctagonPrism(verts, uvs, tris, new Vector3(0f, -0.065f, 0f), Quaternion.identity, 0.145f, 0.145f, 0.132f, 0.132f, 0.055f);

            // 8 upturned lotus-petal brim plates around the headband
            for (int i = 0; i < 8; i++)
            {
                float angle = i * 45f;
                Quaternion rot = Quaternion.Euler(0f, angle, 0f) * Quaternion.Euler(-38f, 0f, 0f);
                Vector3 pos = Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, -0.038f, 0.148f);
                AppendFacetedBox(verts, uvs, tris, pos, rot, new Vector3(0.088f, 0.082f, 0.022f));
            }

            // Tiered pagoda crown dome
            AppendTaperedOctagonPrism(verts, uvs, tris, new Vector3(0f, 0.015f, 0f), Quaternion.identity, 0.118f, 0.118f, 0.085f, 0.085f, 0.095f);
            AppendTaperedOctagonPrism(verts, uvs, tris, new Vector3(0f, 0.082f, 0f), Quaternion.identity, 0.072f, 0.072f, 0.038f, 0.038f, 0.048f);

            // Imperial transverse jade hairpin piercing the upper crown
            AppendFacetedBox(verts, uvs, tris, new Vector3(0f, 0.032f, 0f), Quaternion.identity, new Vector3(0.30f, 0.018f, 0.018f));
            AppendFacetedSphere(verts, uvs, tris, new Vector3(-0.155f, 0.032f, 0f), new Vector3(0.022f, 0.022f, 0.022f), 1);
            AppendFacetedSphere(verts, uvs, tris, new Vector3(0.155f, 0.032f, 0f), new Vector3(0.022f, 0.022f, 0.022f), 1);

            // Top finial jewel orb
            AppendFacetedSphere(verts, uvs, tris, new Vector3(0f, 0.132f, 0f), new Vector3(0.036f, 0.042f, 0.036f), 1);

            return BuildMesh("Lapidary_CeremonialHat", verts, uvs, tris);
        }

        /// <summary>
        /// Humorous asymmetric chipped jade lump produced when precision chisel average < 40%.
        /// </summary>
        public static Mesh GenerateFlawedCarvingMesh()
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // Lopsided base icosphere warped asymmetrically to look botched by slipped chisel cuts
            var rawVerts = new List<Vector3>();
            var rawUvs = new List<Vector2>();
            var rawTris = new List<int>();
            AppendFacetedSphere(rawVerts, rawUvs, rawTris, Vector3.zero, new Vector3(0.125f, 0.105f, 0.115f), subdivisions: 2);

            for (int i = 0; i < rawVerts.Count; i++)
            {
                Vector3 v = rawVerts[i];
                // Gouge #1 on upper-right side
                if (v.x > 0.025f && v.y > 0.01f)
                {
                    v.x *= 0.48f;
                    v.y -= 0.035f;
                }
                // Gouge #2 on lower-left front
                if (v.x < -0.02f && v.z > 0.02f)
                {
                    v.z *= 0.55f;
                    v.y *= 0.78f;
                }
                // Awkward slant
                v.x += v.y * 0.28f;
                rawVerts[i] = v;
            }

            verts.AddRange(rawVerts);
            uvs.AddRange(rawUvs);
            tris.AddRange(rawTris);

            // Crooked remnant stub sticking out awkwardly
            AppendFacetedBox(verts, uvs, tris, new Vector3(-0.07f, 0.08f, -0.02f), Quaternion.Euler(18f, 12f, 32f), new Vector3(0.055f, 0.075f, 0.048f));

            return BuildMesh("Lapidary_FlawedCarving", verts, uvs, tris);
        }

        /// <summary>
        /// Mythic Relic I: Imperial Jade Dragon Seal (stepped square chop topped with arched dragon handle).
        /// </summary>
        public static Mesh GenerateJadeDragonSealMesh()
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // Heavy stepped imperial seal block
            AppendFacetedBox(verts, uvs, tris, new Vector3(0f, -0.105f, 0f), Quaternion.identity, new Vector3(0.24f, 0.085f, 0.24f));
            AppendFacetedBox(verts, uvs, tris, new Vector3(0f, -0.045f, 0f), Quaternion.identity, new Vector3(0.205f, 0.045f, 0.205f));

            // Dragon handle legs planted on seal top
            AppendFacetedBox(verts, uvs, tris, new Vector3(-0.048f, 0.015f, 0.058f), Quaternion.Euler(-15f, 0f, 0f), new Vector3(0.040f, 0.085f, 0.044f));
            AppendFacetedBox(verts, uvs, tris, new Vector3(0.048f, 0.015f, 0.058f), Quaternion.Euler(-15f, 0f, 0f), new Vector3(0.040f, 0.085f, 0.044f));
            AppendFacetedBox(verts, uvs, tris, new Vector3(-0.048f, 0.010f, -0.062f), Quaternion.Euler(18f, 0f, 0f), new Vector3(0.038f, 0.080f, 0.044f));
            AppendFacetedBox(verts, uvs, tris, new Vector3(0.048f, 0.010f, -0.062f), Quaternion.Euler(18f, 0f, 0f), new Vector3(0.038f, 0.080f, 0.044f));

            // Arched dragon spine & dorsal ridge spikes
            AppendFacetedBox(verts, uvs, tris, new Vector3(0f, 0.075f, 0f), Quaternion.Euler(8f, 0f, 0f), new Vector3(0.078f, 0.068f, 0.165f));
            for (int s = -1; s <= 1; s++)
            {
                AppendFacetedBox(verts, uvs, tris, new Vector3(0f, 0.118f, s * 0.044f), Quaternion.Euler(-22f, 0f, 0f), new Vector3(0.022f, 0.038f, 0.030f));
            }

            // Horned dragon head jutting proudly forward
            AppendFacetedSphere(verts, uvs, tris, new Vector3(0f, 0.095f, 0.096f), new Vector3(0.055f, 0.048f, 0.062f), 1);
            AppendFacetedBox(verts, uvs, tris, new Vector3(0f, 0.080f, 0.140f), Quaternion.identity, new Vector3(0.052f, 0.032f, 0.046f));
            AppendFacetedBox(verts, uvs, tris, new Vector3(-0.032f, 0.145f, 0.070f), Quaternion.Euler(-38f, 0f, 18f), new Vector3(0.016f, 0.058f, 0.016f));
            AppendFacetedBox(verts, uvs, tris, new Vector3(0.032f, 0.145f, 0.070f), Quaternion.Euler(-38f, 0f, -18f), new Vector3(0.016f, 0.058f, 0.016f));

            // Curled dragon tail tip at rear
            AppendFacetedBox(verts, uvs, tris, new Vector3(0f, 0.092f, -0.095f), Quaternion.Euler(35f, 0f, 0f), new Vector3(0.032f, 0.064f, 0.034f));

            return BuildMesh("Relic_JadeDragonSeal", verts, uvs, tris);
        }

        /// <summary>
        /// Mythic Relic II: Celestial Lotus Orb (tiered lotus calyx cradling a radiant faceted orb).
        /// </summary>
        public static Mesh GenerateCelestialLotusOrbMesh()
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // Stepped circular altar base
            AppendTaperedOctagonPrism(verts, uvs, tris, new Vector3(0f, -0.140f, 0f), Quaternion.identity, 0.145f, 0.145f, 0.125f, 0.125f, 0.045f);
            AppendTaperedOctagonPrism(verts, uvs, tris, new Vector3(0f, -0.092f, 0f), Quaternion.identity, 0.098f, 0.098f, 0.075f, 0.075f, 0.052f);

            // Lower ring of 8 wide outward lotus petals
            for (int i = 0; i < 8; i++)
            {
                float angle = i * 45f;
                Quaternion rot = Quaternion.Euler(0f, angle, 0f) * Quaternion.Euler(52f, 0f, 0f);
                Vector3 pos = Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, -0.045f, 0.115f);
                AppendFacetedBox(verts, uvs, tris, pos, rot, new Vector3(0.068f, 0.115f, 0.022f));
            }

            // Upper staggered ring of 8 cradling inner petals
            for (int i = 0; i < 8; i++)
            {
                float angle = i * 45f + 22.5f;
                Quaternion rot = Quaternion.Euler(0f, angle, 0f) * Quaternion.Euler(30f, 0f, 0f);
                Vector3 pos = Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, 0.015f, 0.105f);
                AppendFacetedBox(verts, uvs, tris, pos, rot, new Vector3(0.056f, 0.125f, 0.020f));
            }

            // Celestial Orb nested in the lotus crown + subtle equatorial ring
            AppendFacetedSphere(verts, uvs, tris, new Vector3(0f, 0.075f, 0f), new Vector3(0.088f, 0.088f, 0.088f), subdivisions: 2);
            AppendTorusShell(verts, uvs, tris, new Vector3(0f, 0.075f, 0f), Quaternion.Euler(22f, 0f, 15f), 0.115f, 0.014f, 16, 6);

            return BuildMesh("Relic_CelestialLotusOrb", verts, uvs, tris);
        }

        /// <summary>
        /// Mythic Relic III: Emperor's Phoenix Fan (wide spread ceremonial jade plumes & ornate handle).
        /// </summary>
        public static Mesh GenerateEmperorsPhoenixFanMesh()
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // Carved imperial handle & pommel orb
            AppendFacetedBox(verts, uvs, tris, new Vector3(0f, -0.095f, 0f), Quaternion.identity, new Vector3(0.030f, 0.165f, 0.026f));
            AppendFacetedSphere(verts, uvs, tris, new Vector3(0f, -0.185f, 0f), new Vector3(0.026f, 0.028f, 0.026f), 1);

            // Collar guard at base of fan arc
            AppendFacetedBox(verts, uvs, tris, new Vector3(0f, -0.005f, 0f), Quaternion.identity, new Vector3(0.082f, 0.044f, 0.036f));

            // 9 radiating faceted phoenix plume blades fanning across 136 degrees
            int bladeCount = 9;
            float pivotY = -0.01f;
            for (int i = 0; i < bladeCount; i++)
            {
                float t = i / (float)(bladeCount - 1);
                float angleDeg = Mathf.Lerp(-68f, 68f, t);
                float centerWeight = 1f - Mathf.Abs(t - 0.5f) * 2f;
                float bladeLen = Mathf.Lerp(0.165f, 0.235f, centerWeight);
                float bladeWidth = Mathf.Lerp(0.042f, 0.056f, centerWeight);

                Quaternion rot = Quaternion.Euler(0f, 0f, angleDeg);
                Vector3 center = new Vector3(0f, pivotY, 0f) + rot * new Vector3(0f, bladeLen * 0.55f, (i % 2 == 0) ? 0.004f : -0.004f);
                AppendFacetedBox(verts, uvs, tris, center, rot, new Vector3(bladeWidth, bladeLen, 0.018f));
            }

            // Central phoenix crest medallion
            AppendTaperedOctagonPrism(verts, uvs, tris, new Vector3(0f, 0.045f, 0f), Quaternion.Euler(90f, 0f, 0f), 0.045f, 0.045f, 0.035f, 0.035f, 0.038f);

            return BuildMesh("Relic_EmperorsPhoenixFan", verts, uvs, tris);
        }

        public static Mesh GenerateWindowPatchMesh(float radius = 0.115f, int sides = 10)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            Vector3 centerTop = new Vector3(0f, 0.018f, 0f);
            Vector3 centerBot = new Vector3(0f, -0.01f, 0f);

            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides;
                float a1 = (i + 1) * Mathf.PI * 2f / sides;
                float c0 = Mathf.Cos(a0), s0 = Mathf.Sin(a0);
                float c1 = Mathf.Cos(a1), s1 = Mathf.Sin(a1);

                Vector3 e0 = new Vector3(c0 * radius, 0f, s0 * radius);
                Vector3 e1 = new Vector3(c1 * radius, 0f, s1 * radius);

                AddFlatTriangle(verts, uvs, tris, centerTop, e1, e0,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f + c1 * 0.45f, 0.5f + s1 * 0.45f), new Vector2(0.5f + c0 * 0.45f, 0.5f + s0 * 0.45f));
                AddFlatTriangle(verts, uvs, tris, centerBot, e0, e1,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f + c0 * 0.45f, 0.5f + s0 * 0.45f), new Vector2(0.5f + c1 * 0.45f, 0.5f + s1 * 0.45f));
            }

            return BuildMesh("Lapidary_KaiChuangWindow", verts, uvs, tris);
        }

        // =====================================================================
        // Shared Watertight Faceted Geometry Builders
        // =====================================================================

        private static void AppendTorusShell(
            List<Vector3> verts, List<Vector2> uvs, List<int> tris,
            Vector3 center, Quaternion rot,
            float majorRadius, float minorRadius, int majorSegs, int minorSegs)
        {
            int startTri = tris.Count;
            for (int i = 0; i < majorSegs; i++)
            {
                float u0 = (float)i / majorSegs;
                float u1 = (float)(i + 1) / majorSegs;
                float phi0 = u0 * Mathf.PI * 2f;
                float phi1 = u1 * Mathf.PI * 2f;

                for (int j = 0; j < minorSegs; j++)
                {
                    float v0 = (float)j / minorSegs;
                    float v1 = (float)(j + 1) / minorSegs;
                    float theta0 = v0 * Mathf.PI * 2f;
                    float theta1 = v1 * Mathf.PI * 2f;

                    Vector3 p00 = center + rot * TorusPoint(majorRadius, minorRadius, phi0, theta0);
                    Vector3 p10 = center + rot * TorusPoint(majorRadius, minorRadius, phi1, theta0);
                    Vector3 p11 = center + rot * TorusPoint(majorRadius, minorRadius, phi1, theta1);
                    Vector3 p01 = center + rot * TorusPoint(majorRadius, minorRadius, phi0, theta1);

                    AddFlatTriangle(verts, uvs, tris, p00, p01, p11, new Vector2(u0, v0), new Vector2(u0, v1), new Vector2(u1, v1));
                    AddFlatTriangle(verts, uvs, tris, p00, p11, p10, new Vector2(u0, v0), new Vector2(u1, v1), new Vector2(u1, v0));
                }
            }

            EnsureOutwardShell(verts, tris, startTri);
        }

        private static void AppendTaperedOctagonPrism(
            List<Vector3> verts, List<Vector2> uvs, List<int> tris,
            Vector3 center, Quaternion rot,
            float bottomRx, float bottomRz, float topRx, float topRz, float height, int sides = 8)
        {
            int startTri = tris.Count;
            float hh = height * 0.5f;
            Vector3 topCenter = center + rot * new Vector3(0f, hh, 0f);
            Vector3 botCenter = center + rot * new Vector3(0f, -hh, 0f);

            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides;
                float a1 = (i + 1) * Mathf.PI * 2f / sides;
                float c0 = Mathf.Cos(a0), s0 = Mathf.Sin(a0);
                float c1 = Mathf.Cos(a1), s1 = Mathf.Sin(a1);

                Vector3 t0 = center + rot * new Vector3(c0 * topRx, hh, s0 * topRz);
                Vector3 t1 = center + rot * new Vector3(c1 * topRx, hh, s1 * topRz);
                Vector3 b0 = center + rot * new Vector3(c0 * bottomRx, -hh, s0 * bottomRz);
                Vector3 b1 = center + rot * new Vector3(c1 * bottomRx, -hh, s1 * bottomRz);

                float u0 = (float)i / sides;
                float u1 = (float)(i + 1) / sides;

                AddFlatTriangle(verts, uvs, tris, topCenter, t1, t0,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f + c1 * 0.4f, 0.5f + s1 * 0.4f), new Vector2(0.5f + c0 * 0.4f, 0.5f + s0 * 0.4f));
                AddFlatQuad(verts, uvs, tris, t0, t1, b1, b0, u0, u1, 0f, 1f);
                AddFlatTriangle(verts, uvs, tris, botCenter, b0, b1,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f + c0 * 0.4f, 0.5f + s0 * 0.4f), new Vector2(0.5f + c1 * 0.4f, 0.5f + s1 * 0.4f));
            }

            EnsureOutwardShell(verts, tris, startTri);
        }

        private static void AppendFacetedBox(
            List<Vector3> verts, List<Vector2> uvs, List<int> tris,
            Vector3 center, Quaternion rot, Vector3 size)
        {
            int startTri = tris.Count;
            Vector3 h = size * 0.5f;

            Vector3 p000 = center + rot * new Vector3(-h.x, -h.y, -h.z);
            Vector3 p100 = center + rot * new Vector3(h.x, -h.y, -h.z);
            Vector3 p110 = center + rot * new Vector3(h.x, h.y, -h.z);
            Vector3 p010 = center + rot * new Vector3(-h.x, h.y, -h.z);
            Vector3 p001 = center + rot * new Vector3(-h.x, -h.y, h.z);
            Vector3 p101 = center + rot * new Vector3(h.x, -h.y, h.z);
            Vector3 p111 = center + rot * new Vector3(h.x, h.y, h.z);
            Vector3 p011 = center + rot * new Vector3(-h.x, h.y, h.z);

            // 6 quads with consistent CCW outward winding
            AddFlatQuad(verts, uvs, tris, p011, p111, p101, p001, 0f, 1f, 0f, 1f); // +Z front
            AddFlatQuad(verts, uvs, tris, p110, p010, p000, p100, 0f, 1f, 0f, 1f); // -Z back
            AddFlatQuad(verts, uvs, tris, p111, p110, p100, p101, 0f, 1f, 0f, 1f); // +X right
            AddFlatQuad(verts, uvs, tris, p010, p011, p001, p000, 0f, 1f, 0f, 1f); // -X left
            AddFlatQuad(verts, uvs, tris, p010, p110, p111, p011, 0f, 1f, 0f, 1f); // +Y top
            AddFlatQuad(verts, uvs, tris, p001, p101, p100, p000, 0f, 1f, 0f, 1f); // -Y bottom

            EnsureOutwardShell(verts, tris, startTri);
        }

        private static void AppendFacetedSphere(
            List<Vector3> verts, List<Vector2> uvs, List<int> tris,
            Vector3 center, Vector3 radii, int subdivisions = 1)
        {
            int startTri = tris.Count;
            float t = (1.0f + Mathf.Sqrt(5.0f)) * 0.5f;

            var vList = new List<Vector3>
            {
                new Vector3(-1,  t,  0).normalized,
                new Vector3( 1,  t,  0).normalized,
                new Vector3(-1, -t,  0).normalized,
                new Vector3( 1, -t,  0).normalized,
                new Vector3( 0, -1,  t).normalized,
                new Vector3( 0,  1,  t).normalized,
                new Vector3( 0, -1, -t).normalized,
                new Vector3( 0,  1, -t).normalized,
                new Vector3( t,  0, -1).normalized,
                new Vector3( t,  0,  1).normalized,
                new Vector3(-t,  0, -1).normalized,
                new Vector3(-t,  0,  1).normalized
            };

            var faces = new List<int>
            {
                0, 11, 5,   0, 5, 1,    0, 1, 7,    0, 7, 10,   0, 10, 11,
                1, 5, 9,    5, 11, 4,   11, 10, 2,  10, 7, 6,   7, 1, 8,
                3, 9, 4,    3, 4, 2,    3, 2, 6,    3, 6, 8,    3, 8, 9,
                4, 9, 5,    2, 4, 11,   6, 2, 10,   8, 6, 7,    9, 8, 1
            };

            if (subdivisions >= 2)
            {
                var midpointCache = new Dictionary<long, int>();
                var refined = new List<int>(faces.Count * 4);
                for (int i = 0; i < faces.Count; i += 3)
                {
                    int i0 = faces[i];
                    int i1 = faces[i + 1];
                    int i2 = faces[i + 2];

                    int m01 = GetMidpointIndex(vList, midpointCache, i0, i1);
                    int m12 = GetMidpointIndex(vList, midpointCache, i1, i2);
                    int m20 = GetMidpointIndex(vList, midpointCache, i2, i0);

                    refined.Add(i0); refined.Add(m01); refined.Add(m20);
                    refined.Add(i1); refined.Add(m12); refined.Add(m01);
                    refined.Add(i2); refined.Add(m20); refined.Add(m12);
                    refined.Add(m01); refined.Add(m12); refined.Add(m20);
                }
                faces = refined;
            }

            for (int i = 0; i < faces.Count; i += 3)
            {
                Vector3 n0 = vList[faces[i]];
                Vector3 n1 = vList[faces[i + 1]];
                Vector3 n2 = vList[faces[i + 2]];

                Vector3 p0 = center + Vector3.Scale(n0, radii);
                Vector3 p1 = center + Vector3.Scale(n1, radii);
                Vector3 p2 = center + Vector3.Scale(n2, radii);

                AddFlatTriangle(verts, uvs, tris, p0, p1, p2,
                    SphereUv(n0), SphereUv(n1), SphereUv(n2));
            }

            EnsureOutwardShell(verts, tris, startTri);
        }

        private static int GetMidpointIndex(List<Vector3> verts, Dictionary<long, int> cache, int i0, int i1)
        {
            long small = i0 < i1 ? i0 : i1;
            long large = i0 < i1 ? i1 : i0;
            long key = (small << 32) + large;
            if (cache.TryGetValue(key, out int existing)) return existing;

            Vector3 mid = ((verts[i0] + verts[i1]) * 0.5f).normalized;
            int idx = verts.Count;
            verts.Add(mid);
            cache[key] = idx;
            return idx;
        }

        private static Vector2 SphereUv(Vector3 dir)
        {
            return new Vector2(
                Mathf.Atan2(dir.z, dir.x) / (2f * Mathf.PI) + 0.5f,
                Mathf.Asin(Mathf.Clamp(dir.y, -1f, 1f)) / Mathf.PI + 0.5f
            );
        }

        /// <summary>
        /// Guarantees every closed sub-shell has positive signed volume (outward-pointing winding).
        /// </summary>
        private static void EnsureOutwardShell(List<Vector3> verts, List<int> tris, int startTriIndex)
        {
            float signedVol = 0f;
            for (int i = startTriIndex; i < tris.Count; i += 3)
            {
                Vector3 a = verts[tris[i]];
                Vector3 b = verts[tris[i + 1]];
                Vector3 c = verts[tris[i + 2]];
                signedVol += Vector3.Dot(a, Vector3.Cross(b, c));
            }

            if (signedVol < 0f)
            {
                for (int i = startTriIndex; i < tris.Count; i += 3)
                {
                    int tmp = tris[i + 1];
                    tris[i + 1] = tris[i + 2];
                    tris[i + 2] = tmp;
                }
            }
        }

        private static Vector3 TorusPoint(float majorR, float minorR, float phi, float theta)
        {
            float ringR = majorR + minorR * Mathf.Cos(theta);
            return new Vector3(
                ringR * Mathf.Cos(phi),
                minorR * Mathf.Sin(theta),
                ringR * Mathf.Sin(phi)
            );
        }

        private static void AddFlatQuad(
            List<Vector3> verts, List<Vector2> uvs, List<int> tris,
            Vector3 a, Vector3 b, Vector3 c, Vector3 d,
            float u0, float u1, float v0, float v1)
        {
            AddFlatTriangle(verts, uvs, tris, a, b, c, new Vector2(u0, v1), new Vector2(u1, v1), new Vector2(u1, v0));
            AddFlatTriangle(verts, uvs, tris, a, c, d, new Vector2(u0, v1), new Vector2(u1, v0), new Vector2(u0, v0));
        }

        private static void AddFlatTriangle(
            List<Vector3> verts, List<Vector2> uvs, List<int> tris,
            Vector3 a, Vector3 b, Vector3 c,
            Vector2 uvA, Vector2 uvB, Vector2 uvC)
        {
            int idx = verts.Count;
            verts.Add(a);
            verts.Add(b);
            verts.Add(c);
            uvs.Add(uvA);
            uvs.Add(uvB);
            uvs.Add(uvC);
            tris.Add(idx);
            tris.Add(idx + 1);
            tris.Add(idx + 2);
        }

        private static Mesh BuildMesh(string name, List<Vector3> verts, List<Vector2> uvs, List<int> tris)
        {
            Mesh mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }
    }
}
