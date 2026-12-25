using System.Collections.Generic;
using UnityEngine;

namespace Ataginsk
{
    /// <summary>
    /// Процедурные гладкие меши: скруглённые корпуса машин, скруглённые боксы.
    /// Всё считается кодом, поэтому модели не «кубики», а с настоящими скруглениями и фасками.
    /// </summary>
    public static class MeshLib
    {
        // ─────────────────────────────────────────────── общее

        static void Finish(Mesh m)
        {
            var v = m.vertices;
            var t = m.triangles;
            if (t.Length >= 3)
            {
                Vector3 c = Vector3.zero;
                for (int i = 0; i < v.Length; i++) c += v[i];
                if (v.Length > 0) c /= v.Length;

                Vector3 a = v[t[0]], b = v[t[1]], d = v[t[2]];
                Vector3 fn = Vector3.Cross(b - a, d - a);
                Vector3 outw = (a + b + d) / 3f - c;
                if (Vector3.Dot(fn, outw) < 0f)
                {
                    for (int i = 0; i < t.Length; i += 3)
                    {
                        int tmp = t[i + 1];
                        t[i + 1] = t[i + 2];
                        t[i + 2] = tmp;
                    }
                    m.triangles = t;
                }
            }
            m.RecalculateNormals();
            m.RecalculateBounds();
        }

        static List<int> Quad(List<int> tris, int a, int b, int c, int d)
        {
            tris.Add(a); tris.Add(b); tris.Add(c);
            tris.Add(a); tris.Add(c); tris.Add(d);
            return tris;
        }

        // ─────────────────────────────────────────────── скруглённый бокс

        /// <summary>Суперэллипсоид: n=2 — эллипсоид, n=6 — скруглённый бокс, n=12 — почти куб с фаской.</summary>
        public static Mesh RoundedBox(Vector3 size, float roundness = 6f, int rings = 12, int seg = 18)
        {
            float e = 2f / Mathf.Max(2f, roundness);
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            int top = verts.Count;
            verts.Add(new Vector3(0f, size.y * 0.5f, 0f));
            uvs.Add(new Vector2(0.5f, 1f));

            int bottom = verts.Count;
            verts.Add(new Vector3(0f, -size.y * 0.5f, 0f));
            uvs.Add(new Vector2(0.5f, 0f));

            int ring0 = verts.Count;

            for (int i = 1; i < rings; i++)
            {
                float v = i / (float)rings;
                float lat = Mathf.PI * v;
                float sy = Mathf.Cos(lat);
                float sr = Mathf.Abs(Mathf.Sin(lat));
                float fy = Mathf.Sign(sy) * Mathf.Pow(Mathf.Abs(sy), e);
                float fr = Mathf.Pow(sr, e);

                for (int j = 0; j < seg; j++)
                {
                    float u = j / (float)seg;
                    float lon = Mathf.PI * 2f * u;
                    float cx = Mathf.Cos(lon);
                    float cz = Mathf.Sin(lon);
                    float px = Mathf.Sign(cx) * Mathf.Pow(Mathf.Abs(cx), e) * fr;
                    float pz = Mathf.Sign(cz) * Mathf.Pow(Mathf.Abs(cz), e) * fr;

                    verts.Add(new Vector3(px * size.x * 0.5f, fy * size.y * 0.5f, pz * size.z * 0.5f));
                    uvs.Add(new Vector2(u, 1f - v));
                }
            }

            for (int j = 0; j < seg; j++)
            {
                int j2 = (j + 1) % seg;
                tris.Add(top); tris.Add(ring0 + j2); tris.Add(ring0 + j);
            }

            int ringCount = rings - 1;
            for (int i = 0; i < ringCount - 1; i++)
            {
                int b0 = ring0 + i * seg;
                int b1 = ring0 + (i + 1) * seg;
                for (int j = 0; j < seg; j++)
                {
                    int j2 = (j + 1) % seg;
                    Quad(tris, b0 + j, b0 + j2, b1 + j2, b1 + j);
                }
            }

            int last = ring0 + (ringCount - 1) * seg;
            for (int j = 0; j < seg; j++)
            {
                int j2 = (j + 1) % seg;
                tris.Add(bottom); tris.Add(last + j); tris.Add(last + j2);
            }

            var m = new Mesh();
            m.name = "RoundedBox";
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            Finish(m);
            return m;
        }

        // ─────────────────────────────────────────────── корпус машины

        /// <summary>
        /// Кузов-«капля»: скруглённое сечение, сужение к носу и корме, плавная линия крыши.
        /// Ось Z — длина (t=0 корма, t=1 нос), низ на y=0, верх на y=height.
        /// </summary>
        public static Mesh Shell(float length, float width, float height,
                                 float noseTaper = 0.18f, float tailTaper = 0.12f,
                                 float roundness = 5f, int sections = 30, int around = 26)
        {
            float e = 2f / Mathf.Max(2f, roundness);
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            float hl = length * 0.5f;

            for (int i = 0; i <= sections; i++)
            {
                float t = i / (float)sections;
                float z = -hl + length * t;
                float front = Mathf.Clamp01((t - 0.5f) * 2f);
                float rear = Mathf.Clamp01((0.5f - t) * 2f);

                float taper = 1f - noseTaper * Mathf.Pow(front, 2.2f) - tailTaper * Mathf.Pow(rear, 2.2f);
                float hh = height * (1f - 0.20f * Mathf.Pow(front, 3f) - 0.10f * Mathf.Pow(rear, 2.5f));

                for (int j = 0; j < around; j++)
                {
                    float u = j / (float)around;
                    float ang = Mathf.PI * 2f * u;
                    float cx = Mathf.Cos(ang);
                    float cy = Mathf.Sin(ang);

                    float px = Mathf.Sign(cx) * Mathf.Pow(Mathf.Abs(cx), e);
                    float py = Mathf.Sign(cy) * Mathf.Pow(Mathf.Abs(cy), e);

                    verts.Add(new Vector3(px * width * taper * 0.5f, (py * 0.5f + 0.5f) * hh, z));
                    uvs.Add(new Vector2(u, t));
                }
            }

            for (int i = 0; i < sections; i++)
            {
                int b0 = i * around;
                int b1 = (i + 1) * around;
                for (int j = 0; j < around; j++)
                {
                    int j2 = (j + 1) % around;
                    Quad(tris, b0 + j, b1 + j, b1 + j2, b0 + j2);
                }
            }

            int cf = verts.Count;
            verts.Add(new Vector3(0f, height * 0.42f, hl));
            uvs.Add(new Vector2(0.5f, 1f));

            int cb = verts.Count;
            verts.Add(new Vector3(0f, height * 0.42f, -hl));
            uvs.Add(new Vector2(0.5f, 0f));

            int frontRing = sections * around;
            for (int j = 0; j < around; j++)
            {
                int j2 = (j + 1) % around;
                tris.Add(cf); tris.Add(frontRing + j); tris.Add(frontRing + j2);
                tris.Add(cb); tris.Add(j2); tris.Add(j);
            }

            var m = new Mesh();
            m.name = "CarShell";
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            Finish(m);
            return m;
        }

        // ─────────────────────────────────────────────── готовые объекты

        public static GameObject MeshObject(string name, Transform parent, Vector3 localPos, Mesh mesh, Material mat, bool shadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        public static GameObject RoundedBoxObject(string name, Transform parent, Vector3 localPos, Vector3 size,
                                                  Material mat, float roundness = 6f, int rings = 10, int seg = 16, bool shadows = true)
        {
            return MeshObject(name, parent, localPos, RoundedBox(size, roundness, rings, seg), mat, shadows);
        }

        public static GameObject ShellObject(string name, Transform parent, Vector3 localPos,
                                             float length, float width, float height, Material mat,
                                             float noseTaper = 0.18f, float tailTaper = 0.12f,
                                             float roundness = 5f, int sections = 30, int around = 26)
        {
            return MeshObject(name, parent, localPos, Shell(length, width, height, noseTaper, tailTaper, roundness, sections, around), mat);
        }
    }
}
