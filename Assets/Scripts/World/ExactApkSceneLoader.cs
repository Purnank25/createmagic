using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Swordigo.Core;

namespace Swordigo.World
{
    [Serializable]
    public class ExactGroundPolyData
    {
        public float x, y, z;
        public float zMin, zMax;
        public string tex;
        public string capTex;
        public float[] pts;
    }

    [Serializable]
    public class ExactModelData
    {
        public string pod;
        public float x, y, z;
        public float rotZ;
        public float scale;
        public float rx, ry, rz;
        public string tex;
    }

    [Serializable]
    public class ExactPortalData
    {
        public string target;
        public string spawn;
        public float x, y, w, h;
    }

    [Serializable]
    public class ExactSpawnData
    {
        public string id;
        public float x, y;
    }

    [Serializable]
    public class ExactNamedPosData
    {
        public string name;
        public float x, y;
    }

    [Serializable]
    public class ExactSceneData
    {
        public string id;
        public string bg;
        public ExactGroundPolyData[] groundPolygons;
        public ExactModelData[] models;
        public ExactPortalData[] portals;
        public ExactSpawnData[] spawns;
        public ExactNamedPosData[] chests;
        public ExactNamedPosData[] pots;
        public ExactNamedPosData[] monsters;
    }

    [Serializable]
    public class ExactScenesRoot
    {
        public ExactSceneData[] scenes;
    }

    /// <summary>
    /// Loads all 112 exact Swordigo .scene layouts, extrudes exact 2.5D GroundPolygon
    /// terrain meshes with overhanging grass caps, and instantiates all 250 real .POD
    /// 3D models bound to their exact APK textures.
    /// </summary>
    public static class ExactApkSceneLoader
    {
        private static Dictionary<string, ExactSceneData> scenesById;
        private static Dictionary<string, string[]> podMaterials;
        private static readonly Dictionary<string, Texture2D> texCache = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);

        public static ExactSceneData GetScene(string sceneId)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(sceneId) || scenesById == null) return null;
            scenesById.TryGetValue(sceneId, out var sc);
            return sc;
        }

        public static Texture2D LoadTexture(string rawName, bool clamp = false)
        {
            if (string.IsNullOrEmpty(rawName)) return null;
            string key = Path.GetFileNameWithoutExtension(rawName).ToLowerInvariant();
            if (texCache.TryGetValue(key + (clamp ? "_c" : ""), out var cached)) return cached;

            Texture2D tex = Resources.Load<Texture2D>($"SwordigoTextures/{key}_2x");
            if (tex == null) tex = Resources.Load<Texture2D>($"SwordigoTextures/{key}");
            if (tex != null)
            {
                tex.wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                texCache[key + (clamp ? "_c" : "")] = tex;
            }
            return tex;
        }

        public static GameObject InstantiatePodModel(string podName, Transform parent, string texOverride = null)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(podName)) return null;
            var prefab = Resources.Load<GameObject>("SwordigoMeshes/" + podName);
            if (prefab == null) return null;

            var inst = UnityEngine.Object.Instantiate(prefab, parent, false);
            inst.name = "POD_" + podName;

            string[] mappedTexs = null;
            if (podMaterials != null) podMaterials.TryGetValue(podName, out mappedTexs);

            var renderers = inst.GetComponentsInChildren<Renderer>();
            int subIdx = 0;
            foreach (var r in renderers)
            {
                var mats = r.sharedMaterials;
                var newMats = new Material[mats.Length];
                for (int m = 0; m < mats.Length; m++)
                {
                    Texture2D mTex = null;
                    if (!string.IsNullOrEmpty(texOverride)) mTex = LoadTexture(texOverride);

                    // Match directly by the OBJ material name ("mat_<texname>") so submesh order never scrambles textures!
                    if (mTex == null && mats[m] != null)
                    {
                        string mName = mats[m].name.Replace(" (Instance)", "");
                        if (mName.StartsWith("mat_"))
                        {
                            string clean = mName.Substring(4);
                            if (clean != "default") mTex = LoadTexture(clean);
                        }
                    }

                    if (mTex == null && mappedTexs != null && (subIdx + m) < mappedTexs.Length && mappedTexs[subIdx + m] != "default")
                    {
                        mTex = LoadTexture(mappedTexs[subIdx + m]);
                    }
                    if (mTex == null) mTex = LoadTexture(podName);

                    newMats[m] = mTex != null
                        ? ProceduralTextures.MakeLitMaterial(Color.white, mTex, 0.12f)
                        : ProceduralTextures.MakeLitMaterial(new Color(0.72f, 0.68f, 0.64f), null, 0.12f);
                }
                r.materials = newMats;
                subIdx += Mathf.Max(1, mats.Length);
            }
            return inst;
        }

        private static float SafeF(float v, float fallback = 0f) => (float.IsNaN(v) || float.IsInfinity(v)) ? fallback : v;

        public static GameObject BuildGroundPolygonObject(ExactGroundPolyData gp, Transform parent, out Mesh outMainMesh, out Mesh outCapMesh)
        {
            outMainMesh = null;
            outCapMesh = null;
            if (gp.pts == null || gp.pts.Length < 6) return null;
            int n = gp.pts.Length / 2;
            var poly2D = new List<Vector2>(n);
            for (int i = 0; i < n; i++)
            {
                poly2D.Add(new Vector2(SafeF(gp.pts[i * 2]), SafeF(gp.pts[i * 2 + 1])));
            }

            if (SignedArea(poly2D) < 0f) poly2D.Reverse();

            float zFront = Mathf.Min(SafeF(-gp.zMax, -1.8f), SafeF(-gp.zMin, 1.8f));
            float zBack = Mathf.Max(SafeF(-gp.zMax, -1.8f), SafeF(-gp.zMin, 1.8f));
            if (Mathf.Abs(zBack - zFront) < 0.4f) { zFront = -1.8f; zBack = 1.8f; }

            var go = new GameObject("GroundPolygon");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(SafeF(gp.x), SafeF(gp.y), SafeF(-gp.z));

            Mesh mainMesh = BuildExtrudedMesh(poly2D, zFront, zBack);
            outMainMesh = mainMesh;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mainMesh;
            var mr = go.AddComponent<MeshRenderer>();
            Texture2D fillTex = LoadTexture(gp.tex) ?? ProceduralTextures.GetEarthRockTexture();
            mr.sharedMaterial = ProceduralTextures.MakeLitMaterial(Color.white, fillTex, 0.08f);

            if (Mathf.Abs(gp.z) <= 2.8f)
            {
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = mainMesh;
            }

            if (!string.IsNullOrEmpty(gp.capTex))
            {
                Mesh capMesh = BuildTopCapMesh(poly2D, zFront - 0.14f, zBack + 0.14f, 0.36f);
                if (capMesh != null)
                {
                    outCapMesh = capMesh;
                    var capGo = new GameObject("GrassCap");
                    capGo.transform.SetParent(go.transform, false);
                    capGo.AddComponent<MeshFilter>().sharedMesh = capMesh;
                    var capTex = LoadTexture(gp.capTex) ?? ProceduralTextures.GetGrassTopTexture();
                    capGo.AddComponent<MeshRenderer>().sharedMaterial = ProceduralTextures.MakeLitMaterial(Color.white, capTex, 0.10f);
                }
            }

            return go;
        }

        public static GameObject BuildGroundPolygonObject(ExactGroundPolyData gp, Transform parent)
        {
            return BuildGroundPolygonObject(gp, parent, out _, out _);
        }

        private static Mesh BuildExtrudedMesh(List<Vector2> pts, float zF, float zB)
        {
            int n = pts.Count;
            var tris2D = TriangulateEarClipping(pts);

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float uvScale = 0.22f;

            // Front face (zF, facing -Z toward camera)
            int fBase = verts.Count;
            for (int i = 0; i < n; i++)
            {
                verts.Add(new Vector3(pts[i].x, pts[i].y, zF));
                uvs.Add(pts[i] * uvScale);
            }
            for (int i = 0; i < tris2D.Count; i += 3)
            {
                tris.Add(fBase + tris2D[i]);
                tris.Add(fBase + tris2D[i + 2]);
                tris.Add(fBase + tris2D[i + 1]);
            }

            // Back face (zB)
            int bBase = verts.Count;
            for (int i = 0; i < n; i++)
            {
                verts.Add(new Vector3(pts[i].x, pts[i].y, zB));
                uvs.Add(pts[i] * uvScale);
            }
            for (int i = 0; i < tris2D.Count; i += 3)
            {
                tris.Add(bBase + tris2D[i]);
                tris.Add(bBase + tris2D[i + 1]);
                tris.Add(bBase + tris2D[i + 2]);
            }

            // Side perimeter quads (walkable top ledges & walls!)
            float distAccum = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = pts[i];
                Vector2 b = pts[(i + 1) % n];
                float len = Vector2.Distance(a, b);
                int sBase = verts.Count;

                verts.Add(new Vector3(a.x, a.y, zF)); uvs.Add(new Vector2(distAccum * uvScale, 0f));
                verts.Add(new Vector3(b.x, b.y, zF)); uvs.Add(new Vector2((distAccum + len) * uvScale, 0f));
                verts.Add(new Vector3(b.x, b.y, zB)); uvs.Add(new Vector2((distAccum + len) * uvScale, (zB - zF) * uvScale));
                verts.Add(new Vector3(a.x, a.y, zB)); uvs.Add(new Vector2(distAccum * uvScale, (zB - zF) * uvScale));

                tris.Add(sBase + 0); tris.Add(sBase + 1); tris.Add(sBase + 2);
                tris.Add(sBase + 0); tris.Add(sBase + 2); tris.Add(sBase + 3);
                distAccum += len;
            }

            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildTopCapMesh(List<Vector2> pts, float zF, float zB, float thickness)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            int n = pts.Count;
            float uScale = 0.25f;

            for (int i = 0; i < n; i++)
            {
                Vector2 a = pts[i];
                Vector2 b = pts[(i + 1) % n];
                Vector2 edge = b - a;
                float len = edge.magnitude;
                if (len < 0.05f) continue;

                // Outward normal for CCW polygon is (dy, -dx)
                Vector2 outNormal = new Vector2(edge.y, -edge.x).normalized;
                if (outNormal.y < 0.35f) continue; // Only upward-facing walkable surfaces get grass caps!

                Vector2 aTop = a + Vector2.up * (thickness * 0.45f);
                Vector2 bTop = b + Vector2.up * (thickness * 0.45f);
                Vector2 aBot = a - Vector2.up * (thickness * 0.55f);
                Vector2 bBot = b - Vector2.up * (thickness * 0.55f);

                // Front skirt
                int idx = verts.Count;
                verts.Add(new Vector3(aBot.x, aBot.y, zF)); uvs.Add(new Vector2(0f, 0f));
                verts.Add(new Vector3(bBot.x, bBot.y, zF)); uvs.Add(new Vector2(len * uScale, 0f));
                verts.Add(new Vector3(bTop.x, bTop.y, zF)); uvs.Add(new Vector2(len * uScale, 1f));
                verts.Add(new Vector3(aTop.x, aTop.y, zF)); uvs.Add(new Vector2(0f, 1f));
                tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
                tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 3);

                // Top walkable grass surface
                idx = verts.Count;
                verts.Add(new Vector3(aTop.x, aTop.y, zF)); uvs.Add(new Vector2(0f, 0f));
                verts.Add(new Vector3(bTop.x, bTop.y, zF)); uvs.Add(new Vector2(len * uScale, 0f));
                verts.Add(new Vector3(bTop.x, bTop.y, zB)); uvs.Add(new Vector2(len * uScale, 1f));
                verts.Add(new Vector3(aTop.x, aTop.y, zB)); uvs.Add(new Vector2(0f, 1f));
                tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
                tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 3);
            }

            if (verts.Count == 0) return null;
            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        private static float SignedArea(List<Vector2> pts)
        {
            float a = 0f;
            for (int i = 0; i < pts.Count; i++)
            {
                Vector2 p = pts[i];
                Vector2 q = pts[(i + 1) % pts.Count];
                a += p.x * q.y - q.x * p.y;
            }
            return a * 0.5f;
        }

        private static List<int> TriangulateEarClipping(List<Vector2> pts)
        {
            var result = new List<int>();
            int n = pts.Count;
            if (n < 3) return result;
            var V = new List<int>(n);
            for (int i = 0; i < n; i++) V.Add(i);

            int count = 2 * n;
            int v = n - 1;
            while (V.Count > 2 && count-- > 0)
            {
                int u = v % V.Count;
                v = (u + 1) % V.Count;
                int w = (v + 1) % V.Count;

                Vector2 A = pts[V[u]], B = pts[V[v]], C = pts[V[w]];
                if (((B.x - A.x) * (C.y - A.y) - (B.y - A.y) * (C.x - A.x)) > 1e-5f)
                {
                    bool inside = false;
                    for (int p = 0; p < V.Count; p++)
                    {
                        if (p == u || p == v || p == w) continue;
                        if (PointInTri(pts[V[p]], A, B, C)) { inside = true; break; }
                    }
                    if (!inside)
                    {
                        result.Add(V[u]); result.Add(V[v]); result.Add(V[w]);
                        V.RemoveAt(v);
                        count = 2 * V.Count;
                    }
                }
            }
            return result;
        }

        private static bool PointInTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float c1 = (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
            float c2 = (c.x - b.x) * (p.y - b.y) - (c.y - b.y) * (p.x - b.x);
            float c3 = (a.x - c.x) * (p.y - c.y) - (a.y - c.y) * (p.x - c.x);
            return c1 >= 0f && c2 >= 0f && c3 >= 0f;
        }

        private static void EnsureLoaded()
        {
            if (scenesById != null) return;
            scenesById = new Dictionary<string, ExactSceneData>(StringComparer.OrdinalIgnoreCase);

            string scPath = Path.Combine(Application.streamingAssetsPath, "swordigo_exact_scenes.json");
            if (File.Exists(scPath))
            {
                var root = JsonUtility.FromJson<ExactScenesRoot>(File.ReadAllText(scPath));
                if (root?.scenes != null)
                {
                    foreach (var s in root.scenes)
                    {
                        if (s != null && !string.IsNullOrEmpty(s.id)) scenesById[s.id] = s;
                    }
                }
            }

            // Parse pod_materials.json (simple dictionary of string -> string[])
            podMaterials = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
            var ta = Resources.Load<TextAsset>("SwordigoMeshes/pod_materials");
            if (ta != null)
            {
                ParsePodMaterialsJson(ta.text);
            }
        }

        private static void ParsePodMaterialsJson(string json)
        {
            int i = 0;
            while (i < json.Length)
            {
                int q1 = json.IndexOf('"', i);
                if (q1 < 0) break;
                int q2 = json.IndexOf('"', q1 + 1);
                if (q2 < 0) break;
                string key = json.Substring(q1 + 1, q2 - q1 - 1);
                int arrStart = json.IndexOf('[', q2);
                int arrEnd = json.IndexOf(']', q2);
                if (arrStart < 0 || arrEnd < 0) break;

                string inner = json.Substring(arrStart + 1, arrEnd - arrStart - 1);
                var list = new List<string>();
                foreach (var tok in inner.Split(','))
                {
                    string clean = tok.Trim().Trim('"');
                    if (!string.IsNullOrEmpty(clean)) list.Add(clean);
                }
                podMaterials[key] = list.ToArray();
                i = arrEnd + 1;
            }
        }
    }
}
