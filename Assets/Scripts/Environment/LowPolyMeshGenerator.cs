using System.Collections.Generic;
using UnityEngine;

namespace SeekingForJade.Environment
{
    public static class LowPolyMeshGenerator
    {
        /// <summary>
        /// Generates a flat-shaded stylized conifer/pine tree with 2 submeshes:
        /// Submesh 0: Trunk (Wood)
        /// Submesh 1: Foliage (Evergreen)
        /// </summary>
        public static Mesh GeneratePineTree(int seed, float height = 4.8f, float baseFoliageRadius = 1.6f)
        {
            var rng = new System.Random(seed);
            Mesh mesh = new Mesh { name = $"LowPolyPine_{seed}" };

            List<Vector3> vertices = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();

            List<int> trunkTriangles = new List<int>();
            List<int> foliageTriangles = new List<int>();

            // --- 1. Faceted Trunk ---
            int trunkSides = 6;
            float trunkHeight = height * 0.35f;
            float trunkBaseRadius = 0.22f;
            float trunkTopRadius = 0.14f;

            for (int i = 0; i < trunkSides; i++)
            {
                float angleA = i * Mathf.PI * 2f / trunkSides;
                float angleB = (i + 1) * Mathf.PI * 2f / trunkSides;

                Vector3 b0 = new Vector3(Mathf.Cos(angleA) * trunkBaseRadius, 0f, Mathf.Sin(angleA) * trunkBaseRadius);
                Vector3 b1 = new Vector3(Mathf.Cos(angleB) * trunkBaseRadius, 0f, Mathf.Sin(angleB) * trunkBaseRadius);
                Vector3 t0 = new Vector3(Mathf.Cos(angleA) * trunkTopRadius, trunkHeight, Mathf.Sin(angleA) * trunkTopRadius);
                Vector3 t1 = new Vector3(Mathf.Cos(angleB) * trunkTopRadius, trunkHeight, Mathf.Sin(angleB) * trunkTopRadius);

                AddFlatQuad(vertices, normals, uvs, trunkTriangles, b1, b0, t0, t1);
            }

            // --- 2. Foliage Tiers (3 to 4 conical tiers) ---
            int tiers = 4;
            int foliageSides = 7;
            float foliageStartHeight = height * 0.22f;
            float tierHeight = (height - foliageStartHeight) / tiers;

            for (int t = 0; t < tiers; t++)
            {
                float tNorm = (float)t / tiers;
                float bottomY = foliageStartHeight + t * tierHeight * 0.85f;
                float topY = bottomY + tierHeight * 1.35f;
                if (t == tiers - 1) topY = height; // Apex

                float tierRadius = Mathf.Lerp(baseFoliageRadius, 0.45f, tNorm);
                float tierRotation = (float)rng.NextDouble() * Mathf.PI * 2f;

                Vector3 apex = new Vector3(0f, topY, 0f);
                Vector3 baseCenter = new Vector3(0f, bottomY - 0.15f, 0f);

                for (int s = 0; s < foliageSides; s++)
                {
                    float a0 = tierRotation + s * Mathf.PI * 2f / foliageSides;
                    float a1 = tierRotation + (s + 1) * Mathf.PI * 2f / foliageSides;

                    // Slight random jitter for organic silhouette
                    float r0 = tierRadius * (0.92f + (float)rng.NextDouble() * 0.16f);
                    float r1 = tierRadius * (0.92f + (float)rng.NextDouble() * 0.16f);
                    float yJitter0 = ((float)rng.NextDouble() - 0.5f) * 0.08f;
                    float yJitter1 = ((float)rng.NextDouble() - 0.5f) * 0.08f;

                    Vector3 p0 = new Vector3(Mathf.Cos(a0) * r0, bottomY + yJitter0, Mathf.Sin(a0) * r0);
                    Vector3 p1 = new Vector3(Mathf.Cos(a1) * r1, bottomY + yJitter1, Mathf.Sin(a1) * r1);

                    // Outer cone face (outward-facing clockwise winding in Unity's left-handed space)
                    AddFlatTriangle(vertices, normals, uvs, foliageTriangles, p1, p0, apex);
                    // Underside skirt face
                    AddFlatTriangle(vertices, normals, uvs, foliageTriangles, p0, p1, baseCenter);
                }
            }

            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(trunkTriangles, 0);
            mesh.SetTriangles(foliageTriangles, 1);
            mesh.RecalculateBounds();

            return mesh;
        }

        /// <summary>
        /// Generates a flat-shaded stylized deciduous tree with trunk and puffy foliage clusters.
        /// </summary>
        public static Mesh GenerateDeciduousTree(int seed, float height = 4.2f)
        {
            var rng = new System.Random(seed);
            Mesh mesh = new Mesh { name = $"LowPolyDeciduous_{seed}" };

            List<Vector3> vertices = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();

            List<int> trunkTriangles = new List<int>();
            List<int> foliageTriangles = new List<int>();

            // Trunk: 6-sided faceted column with gentle tilt
            int sides = 6;
            float trunkHeight = height * 0.55f;
            float baseR = 0.25f;
            float topR = 0.16f;

            Vector3 trunkOffset = new Vector3(
                ((float)rng.NextDouble() - 0.5f) * 0.35f,
                trunkHeight,
                ((float)rng.NextDouble() - 0.5f) * 0.35f
            );

            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides;
                float a1 = (i + 1) * Mathf.PI * 2f / sides;

                Vector3 b0 = new Vector3(Mathf.Cos(a0) * baseR, 0f, Mathf.Sin(a0) * baseR);
                Vector3 b1 = new Vector3(Mathf.Cos(a1) * baseR, 0f, Mathf.Sin(a1) * baseR);
                Vector3 t0 = trunkOffset + new Vector3(Mathf.Cos(a0) * topR, 0f, Mathf.Sin(a0) * topR);
                Vector3 t1 = trunkOffset + new Vector3(Mathf.Cos(a1) * topR, 0f, Mathf.Sin(a1) * topR);

                AddFlatQuad(vertices, normals, uvs, trunkTriangles, b1, b0, t0, t1);
            }

            // Foliage puffs: 3 to 4 faceted low-poly spheres positioned around crown
            Vector3[] puffCenters = new Vector3[]
            {
                trunkOffset + new Vector3(0f, 0.9f, 0f),
                trunkOffset + new Vector3(-0.65f, 0.4f, 0.3f),
                trunkOffset + new Vector3(0.65f, 0.3f, -0.4f),
                trunkOffset + new Vector3(0.2f, 0.5f, 0.6f)
            };
            float[] puffRadii = new float[] { 1.25f, 0.95f, 1.0f, 0.85f };

            for (int p = 0; p < puffCenters.Length; p++)
            {
                AddFacetedSphere(vertices, normals, uvs, foliageTriangles, puffCenters[p], puffRadii[p], rng);
            }

            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(trunkTriangles, 0);
            mesh.SetTriangles(foliageTriangles, 1);
            mesh.RecalculateBounds();

            return mesh;
        }

        /// <summary>
        /// Generates a flat-shaded low-poly boulder with organic faceting.
        /// </summary>
        public static Mesh GenerateLowPolyBoulder(int seed, float radius = 0.6f)
        {
            var rng = new System.Random(seed);
            Mesh mesh = new Mesh { name = $"LowPolyBoulder_{seed}" };

            List<Vector3> vertices = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> triangles = new List<int>();

            Vector3 center = Vector3.zero;
            AddFacetedSphere(vertices, normals, uvs, triangles, center, radius, rng, true, 1);

            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();

            return mesh;
        }

        /// <summary>
        /// Generates an organic clustered bedrock outcrop for the mining quarry.
        /// Combines overlapping watertight low-poly rock mounds into a solid, rugged quarry pile.
        /// </summary>
        public static Mesh GenerateQuarryRockOutcrop(int seed)
        {
            var rng = new System.Random(seed);
            Mesh mesh = new Mesh { name = $"QuarryRockOutcrop_{seed}" };

            List<Vector3> vertices = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> triangles = new List<int>();

            // Cluster of 4 overlapping mounds forming a rugged quarry pit/pile
            Vector3[] moundCenters = new Vector3[]
            {
                new Vector3(0f, 0.25f, 0f),
                new Vector3(-0.55f, 0.15f, 0.45f),
                new Vector3(0.60f, 0.12f, -0.35f),
                new Vector3(-0.25f, 0.10f, -0.60f)
            };
            float[] moundRadii = new float[] { 1.25f, 0.95f, 1.05f, 0.85f };

            for (int m = 0; m < moundCenters.Length; m++)
            {
                AddFacetedSphere(vertices, normals, uvs, triangles, moundCenters[m], moundRadii[m], rng, true, 1);
            }

            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();

            return mesh;
        }

        /// <summary>
        /// Generates an expansive faceted terrain mesh with perimeter rolling hills and a level central clearing.
        /// </summary>
        public static Mesh GenerateFacetedTerrain(int gridSize = 32, float cellSize = 1.4f)
        {
            Mesh mesh = new Mesh { name = "LowPolyClearingTerrain" };

            List<Vector3> vertices = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> triangles = new List<int>();

            float halfSize = (gridSize * cellSize) * 0.5f;
            Vector3[,] grid = new Vector3[gridSize + 1, gridSize + 1];

            for (int x = 0; x <= gridSize; x++)
            {
                for (int z = 0; z <= gridSize; z++)
                {
                    float worldX = x * cellSize - halfSize;
                    float worldZ = z * cellSize - halfSize;

                    // Distance from central workshop clearing (around z = 3.0)
                    float distFromCenter = Mathf.Sqrt(worldX * worldX + (worldZ - 3.0f) * (worldZ - 3.0f));

                    float height = 0f;
                    if (distFromCenter > 7.5f)
                    {
                        float rimFactor = Mathf.Clamp01((distFromCenter - 7.5f) / 12f);
                        float perlin = Mathf.PerlinNoise(worldX * 0.12f + 10f, worldZ * 0.12f + 10f);
                        height = Mathf.Pow(rimFactor, 1.8f) * (2.8f + perlin * 2.2f);
                    }
                    else
                    {
                        // Perfectly flat workshop clearing
                        height = 0f;
                    }

                    grid[x, z] = new Vector3(worldX, height, worldZ);
                }
            }

            for (int x = 0; x < gridSize; x++)
            {
                for (int z = 0; z < gridSize; z++)
                {
                    Vector3 v00 = grid[x, z];
                    Vector3 v10 = grid[x + 1, z];
                    Vector3 v01 = grid[x, z + 1];
                    Vector3 v11 = grid[x + 1, z + 1];

                    // Triangulate into 2 flat quads
                    AddFlatTriangle(vertices, normals, uvs, triangles, v00, v01, v11);
                    AddFlatTriangle(vertices, normals, uvs, triangles, v00, v11, v10);
                }
            }

            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();

            return mesh;
        }

        /// <summary>
        /// Generates a continuous mitered dirt path ribbon mesh without corner wedge gaps.
        /// </summary>
        public static Mesh GeneratePathRibbon(Vector3[] waypoints, float width = 1.35f)
        {
            Mesh mesh = new Mesh { name = "LowPolyDirtPath" };
            if (waypoints == null || waypoints.Length < 2) return mesh;

            int count = waypoints.Length;
            bool isClosed = count >= 3 && (waypoints[0] - waypoints[count - 1]).sqrMagnitude < 0.0025f;
            float halfW = width * 0.5f;

            Vector3[] leftPts = new Vector3[count];
            Vector3[] rightPts = new Vector3[count];

            for (int i = 0; i < count; i++)
            {
                Vector3 curr = waypoints[i];
                Vector3 prev = i > 0 ? waypoints[i - 1] : (isClosed ? waypoints[count - 2] : curr);
                Vector3 next = i < count - 1 ? waypoints[i + 1] : (isClosed ? waypoints[1] : curr);

                Vector3 segPrev = new Vector3(curr.x - prev.x, 0f, curr.z - prev.z);
                Vector3 segNext = new Vector3(next.x - curr.x, 0f, next.z - curr.z);

                Vector3 dirPrev = segPrev.sqrMagnitude > 0.0001f ? segPrev.normalized : segNext.normalized;
                Vector3 dirNext = segNext.sqrMagnitude > 0.0001f ? segNext.normalized : segPrev.normalized;

                Vector3 rightPrev = Vector3.Cross(Vector3.up, dirPrev).normalized;
                Vector3 rightNext = Vector3.Cross(Vector3.up, dirNext).normalized;

                Vector3 miter = rightPrev + rightNext;
                if (miter.sqrMagnitude < 0.0001f)
                {
                    miter = rightNext;
                }
                else
                {
                    miter.Normalize();
                }

                float cosHalfAngle = Mathf.Max(0.35f, Vector3.Dot(miter, rightNext));
                float miterHalfW = halfW / cosHalfAngle;

                Vector3 raised = curr + Vector3.up * 0.04f;
                leftPts[i] = raised - miter * miterHalfW;
                rightPts[i] = raised + miter * miterHalfW;
            }

            if (isClosed)
            {
                leftPts[count - 1] = leftPts[0];
                rightPts[count - 1] = rightPts[0];
            }

            List<Vector3> vertices = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> triangles = new List<int>();

            for (int i = 0; i < count - 1; i++)
            {
                AddFlatQuad(vertices, normals, uvs, triangles, leftPts[i], leftPts[i + 1], rightPts[i + 1], rightPts[i]);
            }

            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();

            return mesh;
        }

        /// <summary>
        /// Generates a clustered flat-shaded low-poly bush for stylized foliage dressing.
        /// </summary>
        public static Mesh GenerateLowPolyBush(int seed, float radius = 0.72f)
        {
            var rng = new System.Random(seed);
            Mesh mesh = new Mesh { name = $"LowPolyBush_{seed}" };

            List<Vector3> vertices = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> triangles = new List<int>();

            Vector3[] centers =
            {
                new Vector3(0f, radius * 0.55f, 0f),
                new Vector3(radius * 0.55f, radius * 0.38f, radius * 0.25f),
                new Vector3(-radius * 0.52f, radius * 0.40f, -radius * 0.20f),
                new Vector3(radius * 0.12f, radius * 0.36f, -radius * 0.55f)
            };
            float[] radii = { radius * 0.78f, radius * 0.58f, radius * 0.56f, radius * 0.52f };

            for (int i = 0; i < centers.Length; i++)
            {
                AddFacetedSphere(vertices, normals, uvs, triangles, centers[i], radii[i], rng);
            }

            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Generates a flat faceted water lily pad disc with a classic V-notch cutout.
        /// </summary>
        public static Mesh GenerateLilyPad(int seed, float radius = 0.46f)
        {
            Mesh mesh = new Mesh { name = $"LowPolyLilyPad_{seed}" };
            List<Vector3> vertices = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> triangles = new List<int>();

            const int segments = 10;
            float notchRad = 0.45f;
            float startAngle = (seed % 7) * 0.85f + notchRad * 0.5f;
            float sweep = Mathf.PI * 2f - notchRad;

            for (int i = 0; i < segments; i++)
            {
                float a0 = startAngle + (sweep * i / segments);
                float a1 = startAngle + (sweep * (i + 1) / segments);
                Vector3 c = Vector3.zero;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * radius, 0f, Mathf.Sin(a0) * radius);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * radius, 0f, Mathf.Sin(a1) * radius);
                AddFlatTriangle(vertices, normals, uvs, triangles, c, p1, p0);
            }

            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Evaluates deterministic terrain height across the enclosed single-scene Jade Valley (~144m x 144m):
        /// Zone 1: Flat 18.5m central valley ringed by steep impassable mountain walls with 3 carved passes.
        /// Zone 2 (West): Sunken turquoise Riverbed Archipelago with 3 flat island landmasses.
        /// Zone 3 (North): Deep rocky chasm separating 3 elevated alpine summit peaks.
        /// Zone 4 (East): Enclosed subterranean cavern floor ringed by mountain walls.
        /// </summary>
        public static float EvaluateExpandedValleyHeight(float worldX, float worldZ)
        {
            // 1. Central Valley Clearing (flat Y = 0 up to r = 18.5m, plus broad NE Cottage Alcove at (13.8, 12.2))
            float radialDist = Mathf.Sqrt(worldX * worldX + worldZ * worldZ);
            float housePocketDist = Mathf.Sqrt((worldX - 13.8f) * (worldX - 13.8f) + (worldZ - 12.2f) * (worldZ - 12.2f));
            if (radialDist <= 18.5f || housePocketDist <= 5.8f)
            {
                return 0f;
            }

            // 2. Narrow Gorge Exit Passes from Central Courtyard
            // West Gorge Approach to Broken/Restored River Bridge
            if (worldX <= -17.0f && worldX >= -24.5f && Mathf.Abs(worldZ) <= 4.2f)
            {
                if (worldX >= -19.8f) return 0f;
                float dropT = Mathf.Clamp01((-19.8f - worldX) / 4.7f);
                return Mathf.Lerp(0f, -1.8f, dropT * dropT);
            }

            // North Mountain Pass Climb to Rockslide Barrier & Peak 1 Ledge
            if (Mathf.Abs(worldX) <= 3.8f && worldZ >= 17.0f && worldZ <= 26.5f)
            {
                if (worldZ <= 18.5f) return 0f;
                if (worldZ <= 23.4f)
                {
                    float rampT = Mathf.Clamp01((worldZ - 18.5f) / 4.9f);
                    return 2.80f * (rampT * rampT * (3f - 2f * rampT));
                }
                return 2.80f;
            }

            // East Tunnel Mouth Entry to Old Mine Lao Keng (keeps terrain Z=±3.2 flat 0 inside portal walls)
            if (worldX >= 17.0f && worldX <= 22.6f && Mathf.Abs(worldZ) <= 3.3f)
            {
                return 0f;
            }

            // 3. Zone 2 (West): Hpakant Riverbed Archipelago (deep river floor Y=-1.8m, 3 flat islands Y=+0.15m)
            if (worldX <= -22.5f && worldX >= -55.0f && Mathf.Abs(worldZ) <= 17.5f)
            {
                float h = -1.8f;
                h = Mathf.Max(h, EvaluateFlatMesaHeight(worldX, worldZ, -31.0f, -5.0f, 4.9f, 2.2f, 0.15f, -1.8f));
                h = Mathf.Max(h, EvaluateFlatMesaHeight(worldX, worldZ, -39.5f, 6.0f, 4.9f, 2.2f, 0.15f, -1.8f));
                h = Mathf.Max(h, EvaluateFlatMesaHeight(worldX, worldZ, -46.5f, -5.5f, 4.9f, 2.2f, 0.15f, -1.8f));

                // Steep canyon rim beyond West/North/South river edges
                float rimX = worldX < -51.5f ? (-51.5f - worldX) : 0f;
                float rimZ = Mathf.Abs(worldZ) > 14.0f ? (Mathf.Abs(worldZ) - 14.0f) : 0f;
                float canyonEdge = Mathf.Max(rimX, rimZ);
                if (canyonEdge > 0f)
                {
                    float wallT = Mathf.Clamp01(canyonEdge / 3.5f);
                    h = Mathf.Max(h, Mathf.Lerp(-1.8f, 11.5f, wallT));
                }
                return h;
            }

            // 4. Zone 3 (North): Snowy Highland Peaks & Deep Chasm (chasm Y=-5.5m, 3 towering flat peaks)
            if (Mathf.Abs(worldX) <= 21.0f && worldZ >= 25.5f && worldZ <= 58.0f)
            {
                float h = -5.5f;
                h = Mathf.Max(h, EvaluateFlatMesaHeight(worldX, worldZ, 0.0f, 25.2f, 3.8f, 2.2f, 2.8f, -5.5f)); // Pass landing apron
                h = Mathf.Max(h, EvaluateFlatMesaHeight(worldX, worldZ, -8.5f, 34.5f, 4.7f, 2.8f, 3.6f, -5.5f));
                h = Mathf.Max(h, EvaluateFlatMesaHeight(worldX, worldZ, 8.5f, 40.5f, 4.7f, 2.8f, 4.4f, -5.5f));
                h = Mathf.Max(h, EvaluateFlatMesaHeight(worldX, worldZ, -1.0f, 50.0f, 5.1f, 3.0f, 5.2f, -5.5f));

                float wallX = Mathf.Abs(worldX) > 16.5f ? (Mathf.Abs(worldX) - 16.5f) : 0f;
                float wallZ = worldZ > 54.5f ? (worldZ - 54.5f) : 0f;
                float chasmWall = Mathf.Max(wallX, wallZ);
                if (chasmWall > 0f)
                {
                    float wt = Mathf.Clamp01(chasmWall / 4.0f);
                    h = Mathf.Max(h, Mathf.Lerp(-5.5f, 15.0f, wt));
                }
                return h;
            }

            // 5. Zone 4 (East): Subterranean Old Mine Cavern Floor (Y=0f inside cavern [22.2..49, -10.6..+10.6])
            if (worldX >= 22.2f && worldX <= 51.5f && Mathf.Abs(worldZ) <= 13.0f)
            {
                float wallX = worldX > 48.2f ? (worldX - 48.2f) : 0f;
                float wallZ = Mathf.Abs(worldZ) > 10.6f ? (Mathf.Abs(worldZ) - 10.6f) : 0f;
                float edge = Mathf.Max(wallX, wallZ);
                if (edge > 0f)
                {
                    return Mathf.Clamp01(edge / 2.4f) * 12.0f;
                }
                return 0f;
            }

            // 6. Impassable Surrounding Mountain Ring around Central Courtyard, House Alcove & Smooth Mine Flanks
            float distOutsideCourtyard = radialDist - 18.5f;
            if (worldX > 5.0f && worldZ > 5.0f)
            {
                distOutsideCourtyard = Mathf.Min(distOutsideCourtyard, housePocketDist - 5.8f);
            }
            float climbFactor = Mathf.Clamp01(distOutsideCourtyard / 6.2f);
            float noise = Mathf.PerlinNoise(worldX * 0.09f + 13f, worldZ * 0.09f + 29f);
            float mountainBase = Mathf.Lerp(0f, 11.2f, climbFactor * (2f - climbFactor));
            float outerRidge = Mathf.Clamp01((distOutsideCourtyard - 6.2f) / 18f) * (2.5f + noise * 5.2f);
            float hMountain = mountainBase + outerRidge;

            // Smooth ramp transition along the Mine mouth flanks (Z in 3.3..9.5) so hills wrap organically without spikes
            if (worldX >= 17.0f && worldX <= 22.2f && Mathf.Abs(worldZ) < 9.5f)
            {
                float flankT = Mathf.Clamp01((Mathf.Abs(worldZ) - 3.3f) / 6.2f);
                return Mathf.Lerp(0f, hMountain, flankT * flankT * (3f - 2f * flankT));
            }
            return hMountain;
        }

        private static float EvaluateFlatMesaHeight(
            float wx, float wz,
            float cx, float cz,
            float flatRadius,
            float slopeWidth,
            float topHeight,
            float floorHeight)
        {
            float d = Mathf.Sqrt((wx - cx) * (wx - cx) + (wz - cz) * (wz - cz));
            if (d <= flatRadius) return topHeight;
            if (d >= flatRadius + slopeWidth) return floorHeight;
            float t = Mathf.Clamp01(1f - (d - flatRadius) / slopeWidth);
            return Mathf.Lerp(floorHeight, topHeight, t * t * (3f - 2f * t));
        }

        /// <summary>
        /// Generates the Milestone 8 impassable-mountain single-scene Jade Valley terrain mesh (~144m x 144m).
        /// </summary>
        public static Mesh GenerateExpandedValleyTerrain(int gridSize = 90, float cellSize = 1.6f)
        {
            Mesh mesh = new Mesh { name = "ExpandedJadeValleyTerrain" };
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;

            List<Vector3> vertices = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> triangles = new List<int>();

            float halfSize = (gridSize * cellSize) * 0.5f;
            Vector3[,] grid = new Vector3[gridSize + 1, gridSize + 1];

            for (int x = 0; x <= gridSize; x++)
            {
                for (int z = 0; z <= gridSize; z++)
                {
                    float wx = x * cellSize - halfSize;
                    float wz = z * cellSize - halfSize;
                    float hy = EvaluateExpandedValleyHeight(wx, wz);
                    grid[x, z] = new Vector3(wx, hy, wz);
                }
            }

            for (int x = 0; x < gridSize; x++)
            {
                for (int z = 0; z < gridSize; z++)
                {
                    Vector3 v00 = grid[x, z];
                    Vector3 v10 = grid[x + 1, z];
                    Vector3 v01 = grid[x, z + 1];
                    Vector3 v11 = grid[x + 1, z + 1];

                    AddFlatTriangle(vertices, normals, uvs, triangles, v00, v01, v11);
                    AddFlatTriangle(vertices, normals, uvs, triangles, v00, v11, v10);
                }
            }

            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();

            return mesh;
        }

        /// <summary>
        /// Generates a broad, watertight faceted low-poly mountain ridge cap placed above the Zone 4 Mine cavern
        /// completely burying all structural slabs while sealing cleanly atop the timber portal lintel.
        /// </summary>
        public static Mesh GenerateMountainCapMesh(int seed, float widthX = 32.0f, float depthZ = 34.0f, float peakHeight = 16.5f)
        {
            Mesh mesh = new Mesh { name = $"MineMountainCap_{seed}" };

            const int gridX = 14;
            const int gridZ = 14;
            Vector3[,] grid = new Vector3[gridX + 1, gridZ + 1];

            float halfX = widthX * 0.5f;
            float halfZ = depthZ * 0.5f;
            float seedOffX = (seed % 97) * 0.37f;
            float seedOffZ = ((seed / 7) % 83) * 0.41f;

            for (int ix = 0; ix <= gridX; ix++)
            {
                float u = ix / (float)gridX;
                float lx = Mathf.Lerp(-halfX, halfX, u);

                for (int iz = 0; iz <= gridZ; iz++)
                {
                    float v = iz / (float)gridZ;
                    float lz = Mathf.Lerp(-halfZ, halfZ, v);

                    float nx = Mathf.Abs(u * 2f - 1f);
                    float nz = Mathf.Abs(v * 2f - 1f);
                    float radial = Mathf.Sqrt(nx * nx * 0.72f + nz * nz * 0.72f);
                    float ridgeShape = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(1f - radial / 1.28f));

                    float cragNoise = Mathf.PerlinNoise(u * 3.4f + seedOffX, v * 3.4f + seedOffZ);
                    float skirtY = -1.5f;
                    if (u <= 0.18f && Mathf.Abs(lz) <= 10.5f)
                    {
                        float archT = Mathf.Clamp01((Mathf.Abs(lz) - 4.0f) / 3.5f);
                        skirtY = Mathf.Lerp(4.25f, 5.20f, archT);
                    }

                    float ly = Mathf.Lerp(skirtY, 5.4f + ridgeShape * (peakHeight - 5.4f) + ridgeShape * cragNoise * 2.4f, ridgeShape);
                    if (u >= 0.06f && u < 0.90f && Mathf.Abs(lz) <= 11.2f)
                    {
                        ly = Mathf.Max(ly, 5.25f);
                    }
                    if (ix == 0 && Mathf.Abs(lz) <= 4.2f)
                    {
                        ly = 4.25f + cragNoise * 0.25f;
                    }

                    grid[ix, iz] = new Vector3(lx, ly, lz);
                }
            }

            List<Vector3> vertices = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> triangles = new List<int>();

            for (int ix = 0; ix < gridX; ix++)
            {
                for (int iz = 0; iz < gridZ; iz++)
                {
                    Vector3 v00 = grid[ix, iz];
                    Vector3 v10 = grid[ix + 1, iz];
                    Vector3 v01 = grid[ix, iz + 1];
                    Vector3 v11 = grid[ix + 1, iz + 1];

                    AddFlatTriangle(vertices, normals, uvs, triangles, v00, v01, v11);
                    AddFlatTriangle(vertices, normals, uvs, triangles, v00, v11, v10);
                }
            }

            // Close West portal brow down strictly into MinePortalLintel top (Y = 3.90, hidden inside lintel)
            for (int iz = 0; iz < gridZ; iz++)
            {
                Vector3 t0 = grid[0, iz];
                Vector3 t1 = grid[0, iz + 1];
                if (Mathf.Abs(t0.z) <= 5.2f || Mathf.Abs(t1.z) <= 5.2f)
                {
                    Vector3 b0 = new Vector3(t0.x, 3.90f, t0.z);
                    Vector3 b1 = new Vector3(t1.x, 3.90f, t1.z);
                    AddFlatQuad(vertices, normals, uvs, triangles, b0, b1, t1, t0);
                }
            }

            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // --- Helper Geometry Builders ---

        private static void AddFlatTriangle(List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
            int baseIdx = verts.Count;

            verts.Add(a);
            verts.Add(b);
            verts.Add(c);

            norms.Add(normal);
            norms.Add(normal);
            norms.Add(normal);

            uvs.Add(new Vector2(0f, 0f));
            uvs.Add(new Vector2(1f, 0f));
            uvs.Add(new Vector2(0.5f, 1f));

            tris.Add(baseIdx);
            tris.Add(baseIdx + 1);
            tris.Add(baseIdx + 2);
        }

        private static void AddFlatQuad(List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris, Vector3 v0, Vector3 v1, Vector3 v2, Vector3 v3)
        {
            AddFlatTriangle(verts, norms, uvs, tris, v0, v1, v2);
            AddFlatTriangle(verts, norms, uvs, tris, v0, v2, v3);
        }

        private static void AddFacetedSphere(List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris, Vector3 center, float radius, System.Random rng, bool isBoulder = false, int subdivisions = 1)
        {
            float t = (1.0f + Mathf.Sqrt(5.0f)) / 2.0f;

            List<Vector3> icoVerts = new List<Vector3>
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

            List<int> icoTris = new List<int>
            {
                0, 11, 5,   0, 5, 1,    0, 1, 7,    0, 7, 10,   0, 10, 11,
                1, 5, 9,    5, 11, 4,   11, 10, 2,  10, 7, 6,   7, 1, 8,
                3, 9, 4,    3, 4, 2,    3, 2, 6,    3, 6, 8,    3, 8, 9,
                4, 9, 5,    2, 4, 11,   6, 2, 10,   8, 6, 7,    9, 8, 1
            };

            // Subdivide if requested for smoother organic faceting
            for (int sub = 0; sub < subdivisions; sub++)
            {
                List<int> newTris = new List<int>();
                Dictionary<long, int> midPointCache = new Dictionary<long, int>();

                for (int i = 0; i < icoTris.Count; i += 3)
                {
                    int a = icoTris[i];
                    int b = icoTris[i + 1];
                    int c = icoTris[i + 2];

                    int ab = GetMidPointIndex(midPointCache, icoVerts, a, b);
                    int bc = GetMidPointIndex(midPointCache, icoVerts, b, c);
                    int ca = GetMidPointIndex(midPointCache, icoVerts, c, a);

                    newTris.AddRange(new int[] { a, ab, ca });
                    newTris.AddRange(new int[] { b, bc, ab });
                    newTris.AddRange(new int[] { c, ca, bc });
                    newTris.AddRange(new int[] { ab, bc, ca });
                }

                icoTris = newTris;
            }

            // Aspect ratio deformation for organic silhouettes
            Vector3 scale = isBoulder
                ? new Vector3(
                    Mathf.Lerp(0.85f, 1.25f, (float)rng.NextDouble()),
                    Mathf.Lerp(0.70f, 1.05f, (float)rng.NextDouble()),
                    Mathf.Lerp(0.85f, 1.30f, (float)rng.NextDouble()))
                : Vector3.one;

            // Pre-deform ALL shared vertices ONCE so edges never pull apart!
            Vector3[] finalVerts = new Vector3[icoVerts.Count];
            float noiseOffset = (float)rng.NextDouble() * 50f;
            for (int v = 0; v < icoVerts.Count; v++)
            {
                Vector3 baseDir = icoVerts[v];
                float perlin = Mathf.PerlinNoise(baseDir.x * 2f + noiseOffset, baseDir.y * 2f + noiseOffset) * 2f - 1f;
                float jitter = 1.0f + perlin * (isBoulder ? 0.18f : 0.08f);

                Vector3 p = baseDir * (radius * jitter);
                p.x *= scale.x;
                p.y *= scale.y;
                p.z *= scale.z;

                finalVerts[v] = center + p;
            }

            // Generate flat-shaded triangles (unshared face vertices for crisp low-poly look)
            for (int i = 0; i < icoTris.Count; i += 3)
            {
                Vector3 pA = finalVerts[icoTris[i]];
                Vector3 pB = finalVerts[icoTris[i + 1]];
                Vector3 pC = finalVerts[icoTris[i + 2]];

                AddFlatTriangle(verts, norms, uvs, tris, pA, pB, pC);
            }
        }

        private static int GetMidPointIndex(Dictionary<long, int> cache, List<Vector3> verts, int i1, int i2)
        {
            long smaller = Mathf.Min(i1, i2);
            long greater = Mathf.Max(i1, i2);
            long key = (smaller << 32) + greater;

            if (cache.TryGetValue(key, out int ret)) return ret;

            Vector3 p1 = verts[i1];
            Vector3 p2 = verts[i2];
            Vector3 middle = ((p1 + p2) * 0.5f).normalized;

            verts.Add(middle);
            int index = verts.Count - 1;
            cache.Add(key, index);
            return index;
        }
    }
}
