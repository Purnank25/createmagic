#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Swordigo.Core;

namespace Swordigo.EditorTools
{
    /// <summary>
    /// Generates persistent URP .mat Material assets for ALL 278 extracted Swordigo textures,
    /// organizes dedicated NPC / Hero / Enemy material sets under Assets/Resources/SwordigoMaterials/NPCs/,
    /// and remaps every .obj mesh's material slots so all NPCs & props display their exact textures in Editor & Play Mode.
    /// </summary>
    [InitializeOnLoad]
    public static class SwordigoMaterialGenerator
    {
        private const string TexturesDir = "Assets/Resources/SwordigoTextures";
        private const string MaterialsDir = "Assets/Resources/SwordigoMaterials";
        private const string NpcMaterialsDir = "Assets/Resources/SwordigoMaterials/NPCs";
        private const string MeshesDir = "Assets/Resources/SwordigoMeshes";

        static SwordigoMaterialGenerator()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (!Directory.Exists(NpcMaterialsDir))
                {
                    GenerateAllMaterialsAndRemap();
                }
            };
        }

        [MenuItem("Swordigo/Generate All Game & NPC Materials (.mat)")]
        public static void GenerateAllMaterialsAndRemap()
        {
            if (!Directory.Exists(TexturesDir))
            {
                Debug.LogError("[SwordigoMaterialGenerator] Missing " + TexturesDir);
                return;
            }

            Directory.CreateDirectory(MaterialsDir);
            Directory.CreateDirectory(NpcMaterialsDir);

            var byCleanName = new Dictionary<string, Material>(System.StringComparer.OrdinalIgnoreCase);
            var texFiles = Directory.GetFiles(TexturesDir, "*.png");

            try
            {
                AssetDatabase.StartAssetEditing();

                // 1. Create a .mat asset for EVERY extracted game texture
                for (int i = 0; i < texFiles.Length; i++)
                {
                    string texAssetPath = texFiles[i].Replace('\\', '/');
                    string fileBase = Path.GetFileNameWithoutExtension(texAssetPath);
                    string cleanKey = fileBase.EndsWith("_2x") ? fileBase.Substring(0, fileBase.Length - 3) : fileBase;

                    if (i % 20 == 0)
                    {
                        EditorUtility.DisplayProgressBar("Generating Swordigo Materials",
                            $"Creating material {fileBase}.mat ({i + 1}/{texFiles.Length})...",
                            (i + 1) / (float)texFiles.Length * 0.5f);
                    }

                    Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texAssetPath);
                    if (tex == null) continue;

                    string matPath = $"{MaterialsDir}/{cleanKey}.mat";
                    Material mat = CreateOrUpdateMaterial(matPath, tex, IsBackdropName(cleanKey));
                    byCleanName[cleanKey] = mat;
                    byCleanName[fileBase] = mat;
                }

                // 2. Create dedicated organized NPC / Character / Boss material assets under NPCs/<pod>/
                var podMap = LoadPodMaterialsMap();
                foreach (var kv in podMap)
                {
                    string pod = kv.Key;
                    if (!IsCharacterOrNpcPod(pod)) continue;

                    string podMatDir = $"{NpcMaterialsDir}/{pod}";
                    Directory.CreateDirectory(podMatDir);

                    foreach (string texKey in kv.Value)
                    {
                        if (string.IsNullOrEmpty(texKey) || texKey == "default") continue;
                        Texture2D tex = FindTexture(texKey);
                        if (tex == null) continue;

                        string npcMatPath = $"{podMatDir}/{pod}_{texKey}.mat";
                        CreateOrUpdateMaterial(npcMatPath, tex, false);
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
                EditorUtility.ClearProgressBar();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }

            // 3. Remap every .obj mesh's "mat_<texName>" submesh slots directly to its .mat asset!
            RemapObjMeshes(byCleanName);
        }

        private static void RemapObjMeshes(Dictionary<string, Material> byCleanName)
        {
            if (!Directory.Exists(MeshesDir)) return;
            var objFiles = Directory.GetFiles(MeshesDir, "*.obj");
            var podMap = LoadPodMaterialsMap();

            try
            {
                for (int i = 0; i < objFiles.Length; i++)
                {
                    string objPath = objFiles[i].Replace('\\', '/');
                    string podName = Path.GetFileNameWithoutExtension(objPath);

                    if (i % 15 == 0)
                    {
                        EditorUtility.DisplayProgressBar("Binding Materials to 3D Meshes",
                            $"Binding {podName}.obj ({i + 1}/{objFiles.Length})...",
                            0.5f + ((i + 1) / (float)objFiles.Length) * 0.5f);
                    }

                    var importer = AssetImporter.GetAtPath(objPath) as ModelImporter;
                    if (importer == null) continue;

                    bool changed = false;
                    // Inspect usemtl names directly from the .obj text
                    var matNames = new HashSet<string>();
                    foreach (string line in File.ReadLines(objPath))
                    {
                        if (line.StartsWith("usemtl "))
                            matNames.Add(line.Substring(7).Trim());
                    }

                    foreach (string useMtl in matNames)
                    {
                        string texKey = useMtl.StartsWith("mat_") ? useMtl.Substring(4) : useMtl;
                        if (texKey == "default" && podMap.TryGetValue(podName, out var list) && list.Length > 0)
                            texKey = list[0];
                        if (texKey == "default") texKey = podName;

                        Material targetMat = null;
                        // Prefer dedicated NPC folder material when available
                        string npcSpecific = $"{NpcMaterialsDir}/{podName}/{podName}_{texKey}.mat";
                        if (File.Exists(npcSpecific))
                            targetMat = AssetDatabase.LoadAssetAtPath<Material>(npcSpecific);
                        if (targetMat == null)
                            byCleanName.TryGetValue(texKey, out targetMat);

                        if (targetMat != null)
                        {
                            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), useMtl), targetMat);
                            changed = true;
                        }
                    }

                    if (changed)
                    {
                        importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                        importer.SaveAndReimport();
                    }
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }

            Debug.Log($"[SwordigoMaterialGenerator] Generated materials for all {byCleanName.Count / 2} textures & NPCs, and bound {objFiles.Length} .obj meshes!");
        }

        private static Material CreateOrUpdateMaterial(string matPath, Texture2D tex, bool isBackdrop)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = isBackdrop
                    ? ProceduralTextures.MakeEmissiveMaterial(Color.white, Color.white, 0.9f)
                    : ProceduralTextures.MakeLitMaterial(Color.white, tex, 0.12f);
                if (isBackdrop)
                {
                    mat.mainTexture = tex;
                    if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                    if (mat.HasProperty("_EmissionMap")) mat.SetTexture("_EmissionMap", tex);
                }
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.mainTexture = tex;
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }

        private static Texture2D FindTexture(string key)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesDir}/{key}_2x.png");
            if (tex == null) tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesDir}/{key}.png");
            return tex;
        }

        private static bool IsBackdropName(string key)
        {
            string k = key.ToLowerInvariant();
            return k.Contains("background") || k.EndsWith("_bg") || k == "plains_night" || k == "graveyardback" || k == "atlon";
        }

        private static bool IsCharacterOrNpcPod(string pod)
        {
            string k = pod.ToLowerInvariant();
            return k.StartsWith("npc_") || k.StartsWith("hiro") || k.StartsWith("vari") ||
                   k.StartsWith("boss") || k.StartsWith("oldman") || k.Contains("knight") ||
                   k.Contains("iceboss") || k.Contains("endboss") || k.Contains("bed_hero");
        }

        private static Dictionary<string, string[]> LoadPodMaterialsMap()
        {
            var dict = new Dictionary<string, string[]>(System.StringComparer.OrdinalIgnoreCase);
            string jsonPath = $"{MeshesDir}/pod_materials.json";
            if (!File.Exists(jsonPath)) return dict;
            string json = File.ReadAllText(jsonPath);
            int i = 0;
            while (i < json.Length)
            {
                int q1 = json.IndexOf('"', i); if (q1 < 0) break;
                int q2 = json.IndexOf('"', q1 + 1); if (q2 < 0) break;
                string key = json.Substring(q1 + 1, q2 - q1 - 1);
                int a0 = json.IndexOf('[', q2), a1 = json.IndexOf(']', q2);
                if (a0 < 0 || a1 < 0) break;
                var list = new List<string>();
                foreach (var tok in json.Substring(a0 + 1, a1 - a0 - 1).Split(','))
                {
                    string c = tok.Trim().Trim('"');
                    if (!string.IsNullOrEmpty(c)) list.Add(c);
                }
                dict[key] = list.ToArray();
                i = a1 + 1;
            }
            return dict;
        }
    }
}
#endif
