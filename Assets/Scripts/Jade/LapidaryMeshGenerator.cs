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
        CarvedBangle = 4
    }

    /// <summary>
    /// Generates watertight, flat-shaded low-poly meshes for processed lapidary forms
    /// (Kai Chuang peeking window disc, cylindrical core, carved pendant, and jade bangle).
    /// </summary>
    public static class LapidaryMeshGenerator
    {
        public static Mesh GenerateForForm(CraftedForm form)
        {
            return form switch
            {
                CraftedForm.CylindricalCore => GenerateJadeCoreMesh(),
                CraftedForm.CarvedPendant => GenerateJadePendantMesh(),
                CraftedForm.CarvedBangle => GenerateJadeBangleMesh(),
                _ => null
            };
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

                // Top cap
                AddFlatTriangle(verts, uvs, tris, topCenter, tIn1, tIn0,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f + c1 * 0.4f, 0.5f + s1 * 0.4f), new Vector2(0.5f + c0 * 0.4f, 0.5f + s0 * 0.4f));

                // Top bevel
                AddFlatQuad(verts, uvs, tris, tIn0, tIn1, tOut1, tOut0, u0, u1, 0.85f, 1.0f);

                // Side body
                AddFlatQuad(verts, uvs, tris, tOut0, tOut1, bOut1, bOut0, u0, u1, 0.15f, 0.85f);

                // Bottom bevel
                AddFlatQuad(verts, uvs, tris, bOut0, bOut1, bIn1, bIn0, u0, u1, 0.0f, 0.15f);

                // Bottom cap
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

            // Octagonal heirloom tablet profile in XY
            Vector2[] ring2D = new Vector2[]
            {
                new Vector2(0f, hh),
                new Vector2(cw, ch),
                new Vector2(hw, 0f),
                new Vector2(cw, -ch),
                new Vector2(0f, -hh),
                new Vector2(-cw, -ch),
                new Vector2(-hw, 0f),
                new Vector2(-cw, ch)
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

                // Front face & bevel (note clockwise winding looking from +Z -> invert order)
                AddFlatTriangle(verts, uvs, tris, frontCenter, fIn0, fIn1, new Vector2(0.5f, 0.5f), uv0, uv1);
                AddFlatQuad(verts, uvs, tris, fIn0, fOut0, fOut1, fIn1, (float)i / n, (float)(i + 1) / n, 0.7f, 1.0f);

                // Outer rim
                AddFlatQuad(verts, uvs, tris, fOut0, bOut0, bOut1, fOut1, (float)i / n, (float)(i + 1) / n, 0.3f, 0.7f);

                // Back bevel & face
                AddFlatQuad(verts, uvs, tris, bOut0, bIn0, bIn1, bOut1, (float)i / n, (float)(i + 1) / n, 0.0f, 0.3f);
                AddFlatTriangle(verts, uvs, tris, backCenter, bIn1, bIn0, new Vector2(0.5f, 0.5f), uv1, uv0);
            }

            return BuildMesh("Lapidary_JadePendant", verts, uvs, tris);
        }

        public static Mesh GenerateJadeBangleMesh(float majorRadius = 0.135f, float minorRadius = 0.032f, int majorSegs = 16, int minorSegs = 10)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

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

                    Vector3 p00 = TorusPoint(majorRadius, minorRadius, phi0, theta0);
                    Vector3 p10 = TorusPoint(majorRadius, minorRadius, phi1, theta0);
                    Vector3 p11 = TorusPoint(majorRadius, minorRadius, phi1, theta1);
                    Vector3 p01 = TorusPoint(majorRadius, minorRadius, phi0, theta1);

                    AddFlatTriangle(verts, uvs, tris, p00, p01, p11, new Vector2(u0, v0), new Vector2(u0, v1), new Vector2(u1, v1));
                    AddFlatTriangle(verts, uvs, tris, p00, p11, p10, new Vector2(u0, v0), new Vector2(u1, v1), new Vector2(u1, v0));
                }
            }

            return BuildMesh("Lapidary_JadeBangle", verts, uvs, tris);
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
