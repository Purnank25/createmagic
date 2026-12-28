#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Swordigo.Core;
using Swordigo.Enemies;
using Swordigo.World;

namespace Swordigo.EditorTools
{
    [InitializeOnLoad]
    public static class SwordigoSceneBaker
    {
        private const string WorldScenesDir = "Assets/Scenes/World";
        private const string WorldMeshesDir = "Assets/Scenes/WorldMeshes";
        private const string MaterialsDir = "Assets/Resources/SwordigoMaterials";

        private static readonly Dictionary<string, Material> matCache = new Dictionary<string, Material>();

        static SwordigoSceneBaker()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (!File.Exists(Path.Combine(WorldScenesDir, "001_town_herohouse.unity")))
                {
                    BakeAllHexagonScenes();
                }
            };
        }

        private static int GetProgressionOrder(string id)
        {
            string[] explicitFirst = {
                "town_herohouse", "town_part1", "town_elderhouse", "town_healerhouse", "town_shop", "town_secrethouse",
                "town_woods1", "town_woods_end"
            };
            for (int i = 0; i < explicitFirst.Length; i++) if (id == explicitFirst[i]) return i;
            if (id.StartsWith("plains_")) return 100;
            if (id.StartsWith("grass_")) return 150;
            if (id.StartsWith("forest_")) return 200;
            if (id.StartsWith("grove_") || id.StartsWith("lowergrove_") || id == "beyond_graveyard") return 250;
            if (id.StartsWith("florennum_")) return 300;
            if (id.StartsWith("wasteland_")) return 350;
            if (id.StartsWith("thecave_")) return 400;
            if (id.StartsWith("fire_")) return 450;
            if (id.StartsWith("snowy_")) return 500;
            if (id.StartsWith("icecastle_")) return 550;
            if (id.StartsWith("worldsend_")) return 600;
            return 900;
        }

        [MenuItem("Swordigo/Bake All 112 Map Hexagon Scenes (.unity)")]
        public static void BakeAllHexagonScenes()
        {
            if (!ExactApkWorldDatabase.IsAvailable)
            {
                Debug.LogError("[SwordigoSceneBaker] swordigo_exact_map.json not found in StreamingAssets!");
                return;
            }

            // Clean old unnumbered scenes so only NNN_nameofscene.unity files exist
            if (Directory.Exists(WorldScenesDir))
            {
                foreach (var f in Directory.GetFiles(WorldScenesDir, "*.unity")) File.Delete(f);
                foreach (var f in Directory.GetFiles(WorldScenesDir, "*.unity.meta")) File.Delete(f);
            }
            Directory.CreateDirectory(WorldScenesDir);
            Directory.CreateDirectory(WorldMeshesDir);
            Directory.CreateDirectory(MaterialsDir);
            matCache.Clear();

            var rooms = new List<ApkRoomData>(ExactApkWorldDatabase.Rooms);
            rooms.Sort((a, b) =>
            {
                int oa = GetProgressionOrder(a.id);
                int ob = GetProgressionOrder(b.id);
                return oa != ob ? oa.CompareTo(ob) : string.CompareOrdinal(a.id, b.id);
            });

            var buildScenes = new List<EditorBuildSettingsScene>();
            if (File.Exists("Assets/Scenes/SampleScene.unity"))
            {
                buildScenes.Add(new EditorBuildSettingsScene("Assets/Scenes/SampleScene.unity", true));
            }

            bool cancelled = false;
            string firstScenePath = null;
            try
            {
                for (int i = 0; i < rooms.Count; i++)
                {
                    var room = rooms[i];
                    string numberedName = $"{(i + 1):D3}_{room.id}";
                    if (EditorUtility.DisplayCancelableProgressBar(
                        "Baking Swordigo Hexagon Scenes",
                        $"Creating {numberedName}.unity ({i + 1}/{rooms.Count})...",
                        (i + 1) / (float)rooms.Count))
                    {
                        cancelled = true;
                        break;
                    }

                    string scenePath = $"{WorldScenesDir}/{numberedName}.unity";
                    if (firstScenePath == null) firstScenePath = scenePath;
                    BakeSingleScene(room, scenePath);
                    buildScenes.Add(new EditorBuildSettingsScene(scenePath, true));
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }

            if (!cancelled)
            {
                EditorBuildSettings.scenes = buildScenes.ToArray();
                Debug.Log($"[SwordigoSceneBaker] Successfully baked {rooms.Count} numbered scenes (001_..112_) and registered them in Build Settings!");
                if (!string.IsNullOrEmpty(firstScenePath) && File.Exists(firstScenePath))
                {
                    EditorSceneManager.OpenScene(firstScenePath);
                }
            }
        }

        private static void BakeSingleScene(ApkRoomData room, string scenePath)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BiomeType biome = ExactApkWorldDatabase.ParseBiome(room.biome);

            // 1. Directional Sun Light
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.25f;
            light.color = new Color(1f, 0.96f, 0.88f);
            lightGo.transform.rotation = Quaternion.Euler(32f, -24f, 0f);

            // 2. Main Camera + Painted APK Backdrop
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 36f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 260f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            camGo.AddComponent<AudioListener>();

            var exact = ExactApkSceneLoader.GetScene(room.id);

            string bgTexName = exact != null && !string.IsNullOrEmpty(exact.bg) ? exact.bg : GetDefaultBgForBiome(biome);
            var bgGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(bgGo.GetComponent<Collider>());
            bgGo.name = "ExactBackdrop_" + bgTexName;
            bgGo.transform.SetParent(camGo.transform, false);
            bgGo.transform.localPosition = new Vector3(0f, 0f, 95f);
            bgGo.transform.localScale = new Vector3(135f, 82f, 1f);
            bgGo.GetComponent<Renderer>().sharedMaterial = GetOrCreateTextureMaterial(bgTexName, true, true);

            // 3. World Root & Meshes Asset Container
            var worldRoot = new GameObject("Room_" + room.id);
            string meshAssetPath = $"{WorldMeshesDir}/{room.id}.asset";
            if (File.Exists(meshAssetPath)) AssetDatabase.DeleteAsset(meshAssetPath);
            bool firstMeshAsset = true;

            void PersistMesh(Mesh m, string name)
            {
                if (m == null) return;
                m.name = name;
                if (firstMeshAsset)
                {
                    AssetDatabase.CreateAsset(m, meshAssetPath);
                    firstMeshAsset = false;
                }
                else
                {
                    AssetDatabase.AddObjectToAsset(m, meshAssetPath);
                }
            }

            float minGroundY = -18f;
            Vector3 chosenSpawn = new Vector3(0f, 1.5f, 0f);

            if (exact != null && exact.groundPolygons != null && exact.groundPolygons.Length > 0)
            {
                // Ground Polygons
                for (int p = 0; p < exact.groundPolygons.Length; p++)
                {
                    var gp = exact.groundPolygons[p];
                    var gpGo = ExactApkSceneLoader.BuildGroundPolygonObject(gp, worldRoot.transform, out Mesh mainM, out Mesh capM);
                    if (gpGo == null) continue;
                    gpGo.name = $"GroundPolygon_{p}";
                    PersistMesh(mainM, $"{room.id}_poly_{p}");
                    PersistMesh(capM, $"{room.id}_cap_{p}");

                    // Rebind saved persistent materials
                    var mr = gpGo.GetComponent<MeshRenderer>();
                    if (mr != null) mr.sharedMaterial = GetOrCreateTextureMaterial(string.IsNullOrEmpty(gp.tex) ? "maybegood" : gp.tex, false, false);
                    var capTr = gpGo.transform.Find("GrassCap");
                    if (capTr != null)
                    {
                        var cr = capTr.GetComponent<MeshRenderer>();
                        if (cr != null) cr.sharedMaterial = GetOrCreateTextureMaterial(string.IsNullOrEmpty(gp.capTex) ? "grass_subtle" : gp.capTex, false, false);
                    }

                    if (gp.pts != null)
                    {
                        for (int k = 1; k < gp.pts.Length; k += 2)
                        {
                            float wy = gp.y + gp.pts[k];
                            if (wy < minGroundY) minGroundY = wy;
                        }
                    }
                }

                // Placed 3D .POD Models
                if (exact.models != null)
                {
                    foreach (var m in exact.models)
                    {
                        var podGo = InstantiatePersistentPod(m.pod, worldRoot.transform, m.tex);
                        if (podGo == null) continue;
                        float S(float v, float fb = 0f) => (float.IsNaN(v) || float.IsInfinity(v)) ? fb : v;
                        float unityZ = S(-m.z);
                        if (unityZ < -8.5f) unityZ = -8.5f;
                        Vector3 pos = new Vector3(S(m.x), S(m.y), unityZ);
                        if (m.pod.StartsWith("npc_") && Mathf.Abs(unityZ) < 2.5f)
                        {
                            pos = SnapInScene(pos, 0f);
                            pos.z = unityZ;
                        }
                        podGo.transform.position = pos;
                        podGo.transform.rotation = Quaternion.Euler(0f, S(-m.rx), S(m.rotZ + m.rz));
                        podGo.transform.localScale = Vector3.one * (S(m.scale, 1f) > 0.01f ? S(m.scale, 1f) : 1f);
                    }
                }

                // Walkable steps in Cairnwood Village
                if (room.id == "town_part1")
                {
                    var gMat = GetOrCreateTextureMaterial("maybegood", false, false);
                    var cMat = GetOrCreateTextureMaterial("grass_subtle", false, false);
                    BakeSteps(worldRoot.transform, new Vector3(22.5f, -5.4f, 0f), new Vector3(31.2f, 4.3f, 0f), 7, gMat, cMat);
                    BakeSteps(worldRoot.transform, new Vector3(33.5f, 4.3f, 0f), new Vector3(45.5f, 10.6f, 0f), 5, gMat, cMat);
                    BakeSteps(worldRoot.transform, new Vector3(58.8f, 4.3f, 0f), new Vector3(70.0f, 9.6f, 0f), 4, gMat, cMat);
                }

                // Spawn Markers
                if (exact.spawns != null && exact.spawns.Length > 0)
                {
                    for (int s = 0; s < exact.spawns.Length; s++)
                    {
                        var sp = exact.spawns[s];
                        var spGo = new GameObject("Spawn_" + sp.id);
                        spGo.transform.SetParent(worldRoot.transform, false);
                        spGo.transform.position = new Vector3(sp.x, sp.y + 0.6f, 0f);
                        spGo.AddComponent<SceneSpawnMarker>().SpawnId = sp.id;
                        if (sp.id == "spawn_default" || s == 0) chosenSpawn = spGo.transform.position;
                    }
                }

                // Portals / Doors
                if (exact.portals != null)
                {
                    foreach (var p in exact.portals)
                    {
                        var tRoom = ExactApkWorldDatabase.GetRoom(p.target);
                        BakeDoor(worldRoot.transform, new Vector3(p.x, p.y - p.h * 0.35f, 0.2f), p.target, tRoom != null ? tRoom.name : p.target);
                    }
                }

                // Chests, Pots & Monsters
                if (exact.chests != null)
                {
                    for (int c = 0; c < exact.chests.Length; c++)
                    {
                        BakeChest(worldRoot.transform, new Vector3(exact.chests[c].x, exact.chests[c].y, 0f), $"{room.id}_chest_{c}");
                    }
                }
                if (exact.pots != null)
                {
                    foreach (var p in exact.pots) BakePot(worldRoot.transform, new Vector3(p.x, p.y, 0f));
                }
                if (exact.monsters != null)
                {
                    foreach (var m in exact.monsters)
                    {
                        Vector3 gPos = SnapInScene(new Vector3(m.x, m.y + 3f, 0f), 0f);
                        string ml = (m.name ?? "").ToLowerInvariant();
                        var eGo = new GameObject("Enemy_" + (string.IsNullOrEmpty(m.name) ? "Grasswalker" : m.name));
                        eGo.transform.SetParent(worldRoot.transform, false);
                        eGo.transform.position = gPos;
                        if (ml.Contains("mage")) eGo.AddComponent<MageEnemy>();
                        else if (ml.Contains("skeleton")) eGo.AddComponent<SkeletonEnemy>();
                        else if (ml.Contains("beetle")) { eGo.transform.position += Vector3.up * 1.8f; eGo.AddComponent<BushBeetleEnemy>(); }
                        else eGo.AddComponent<GrasswalkerEnemy>();
                    }
                }
            }
            else
            {
                // Fallback clean room for any interior scene without GroundPolygon
                var gMat = GetOrCreateTextureMaterial("maybegood", false, false);
                var cMat = GetOrCreateTextureMaterial("grass_subtle", false, false);
                float halfW = 22f;
                BakeBoxPlatform(worldRoot.transform, new Vector3(0f, -1.6f, 0f), new Vector3(48f, 3.2f, 4f), gMat, cMat);
                var spGo = new GameObject("Spawn_default");
                spGo.transform.SetParent(worldRoot.transform, false);
                spGo.transform.position = new Vector3(0f, 0.8f, 0f);
                spGo.AddComponent<SceneSpawnMarker>().SpawnId = "spawn_default";
                chosenSpawn = spGo.transform.position;

                if (room.neighbors != null && room.neighbors.Length > 0)
                {
                    int n = room.neighbors.Length;
                    float span = 34f;
                    for (int k = 0; k < n; k++)
                    {
                        string tid = room.neighbors[k];
                        var tr = ExactApkWorldDatabase.GetRoom(tid);
                        float x = n == 1 ? halfW - 3.5f : Mathf.Lerp(-span * 0.5f, span * 0.5f, k / (float)(n - 1));
                        BakeDoor(worldRoot.transform, new Vector3(x, 0f, 0.4f), tid, tr != null ? tr.name : tid);
                    }
                }
            }

            // Story NPCs & Healing Fountains
            if (room.id == "town_part1")
            {
                BakeFountain(worldRoot.transform, SnapInScene(new Vector3(-16.5f, -4f, 0f), 0f) + new Vector3(0f, 0f, 0.8f));
                BakeStoryNpc(worldRoot.transform, SnapInScene(new Vector3(-56f, -6f, 0f), 0f) + new Vector3(0f, 0f, 0.6f), "Cairnwood Villager", "npc_male1", "villager", false);
                BakeStoryNpc(worldRoot.transform, SnapInScene(new Vector3(10f, -4f, 0f), 0f) + new Vector3(0f, 0f, 0.6f), "Shopkeeper", "npc_shopkeeper", "", true);
            }
            else if (room.id == "town_elderhouse")
            {
                BakeStoryNpc(worldRoot.transform, SnapInScene(chosenSpawn + new Vector3(2.5f, 2f, 0f), 0f) + new Vector3(0f, 0f, 0.6f), "The Elder", "npc_elder", "", false);
            }
            else if (room.id == "town_healerhouse" || room.id == "florennum_healerhouse" || room.id == "wasteland_town_healerhouse")
            {
                BakeStoryNpc(worldRoot.transform, SnapInScene(chosenSpawn + new Vector3(2.5f, 2f, 0f), 0f) + new Vector3(0f, 0f, 0.6f), "Healer", "npc_healer", "", false);
            }
            else if (room.id == "town_shop" || room.id == "florennum_shop" || room.id == "wasteland_town_shop")
            {
                BakeStoryNpc(worldRoot.transform, SnapInScene(chosenSpawn + new Vector3(2.5f, 2f, 0f), 0f) + new Vector3(0f, 0f, 0.6f), "Shopkeeper", "npc_shopkeeper", "", true);
            }
            else if (room.id == "florennum_jail_part1")
            {
                BakeStoryNpc(worldRoot.transform, SnapInScene(chosenSpawn + new Vector3(3f, 2f, 0f), 0f) + new Vector3(0f, 0f, 0.6f), "King of Florennum", "npc_king", "", false);
            }
            else if (room.id == "snowy_part1")
            {
                BakeStoryNpc(worldRoot.transform, SnapInScene(chosenSpawn + new Vector3(3f, 2f, 0f), 0f) + new Vector3(0f, 0f, 0.6f), "Unknown Axe Wielder", "npc_dwarf1", "", false);
            }
            else if (room.id == "town_woods_end")
            {
                BakeStoryNpc(worldRoot.transform, SnapInScene(chosenSpawn + new Vector3(3f, 2f, 0f), 0f) + new Vector3(0f, 0f, 0.6f), "Wounded Master", "npc_oldman1", "wounded_master", false);
            }
            else if (room.id == "plains_woodkeep_cellar")
            {
                BakeStoryNpc(worldRoot.transform, SnapInScene(chosenSpawn + new Vector3(3f, 2f, 0f), 0f) + new Vector3(0f, 0f, 0.6f), "Master's Spirit", "npc_oldman1", "rupture_tablet", false);
            }
            else if (room.id == "fire_part2")
            {
                BakeStoryNpc(worldRoot.transform, SnapInScene(chosenSpawn + new Vector3(3f, 2f, 0f), 0f) + new Vector3(0f, 0f, 0.6f), "Master's Spirit", "npc_oldman1", "forge_pillar", false);
            }
            else if (room.id == "icecastle_part5")
            {
                BakeStoryNpc(worldRoot.transform, SnapInScene(chosenSpawn + new Vector3(3f, 2f, 0f), 0f) + new Vector3(0f, 0f, 0.6f), "Master's Spirit", "npc_oldman1", "rift_trial", false);
            }
            else if (room.id == "thecave_part15")
            {
                BakeStoryNpc(worldRoot.transform, SnapInScene(chosenSpawn + new Vector3(3f, 2f, 0f), 0f) + new Vector3(0f, 0f, 0.6f), "Reforging Altar", "npc_oldman1", "reforge_altar", false);
            }

            // Bake Major Bosses directly into their Boss scenes
            if (room.id == "plains_woodkeep3" || room.id == "icecastle_partBoss" || room.id == "worldsend_part9")
            {
                var bGo = new GameObject("Boss_" + room.id);
                bGo.transform.SetParent(worldRoot.transform, false);
                bGo.transform.position = SnapInScene(chosenSpawn + new Vector3(6f, 2f, 0f), 0f);
                var b = bGo.AddComponent<CorruptorBoss>();
                if (room.id == "icecastle_partBoss") { b.EnemyName = "Corrupted Dwarven King"; b.Level = 18; b.BossId = "dwarven_king_4"; }
                else if (room.id == "worldsend_part9") { b.EnemyName = "Master of Chaos"; b.Level = 22; b.MaxHP = 220; b.BossId = "master_of_chaos"; }
            }
            else if (room.id == "florennum_jail_boss" || room.id == "fire_partBoss")
            {
                var bGo = new GameObject("Boss_" + room.id);
                bGo.transform.SetParent(worldRoot.transform, false);
                bGo.transform.position = chosenSpawn + new Vector3(6f, 3f, 0f);
                var b = bGo.AddComponent<OverseerBoss>();
                if (room.id == "fire_partBoss") { b.EnemyName = "Flame Boss"; b.Level = 16; b.BossId = "flame_boss_3"; }
            }

            // Position Editor Camera right at the scene's default spawn so Edit Mode looks great!
            camGo.transform.position = chosenSpawn + new Vector3(0f, 1.8f, -17.5f);

            // Scene Meta Component
            var meta = worldRoot.AddComponent<BakedRoomMeta>();
            meta.SceneId = room.id;
            meta.Biome = biome;
            meta.MinCameraY = minGroundY - 2.0f;
            meta.FallLimitY = minGroundY - 14.0f;

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static GameObject InstantiatePersistentPod(string podName, Transform parent, string texOverride)
        {
            if (string.IsNullOrEmpty(podName)) return null;
            var prefab = Resources.Load<GameObject>("SwordigoMeshes/" + podName);
            if (prefab == null) return null;

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            if (inst == null) inst = Object.Instantiate(prefab, parent, false);
            inst.name = "POD_" + podName;

            foreach (var r in inst.GetComponentsInChildren<Renderer>())
            {
                var shared = r.sharedMaterials;
                var newMats = new Material[shared.Length];
                for (int m = 0; m < shared.Length; m++)
                {
                    string texKey = !string.IsNullOrEmpty(texOverride) ? texOverride : "";
                    if (string.IsNullOrEmpty(texKey) && shared[m] != null)
                    {
                        string mn = shared[m].name.Replace(" (Instance)", "");
                        if (mn.StartsWith("mat_")) texKey = mn.Substring(4);
                    }
                    if (string.IsNullOrEmpty(texKey) || texKey == "default") texKey = podName;
                    newMats[m] = GetOrCreateTextureMaterial(texKey, false, false);
                }
                r.sharedMaterials = newMats;
            }
            return inst;
        }

        private static Material GetOrCreateTextureMaterial(string rawTexName, bool clamp, bool emissiveBackdrop)
        {
            string key = Path.GetFileNameWithoutExtension(string.IsNullOrEmpty(rawTexName) ? "maybegood" : rawTexName).ToLowerInvariant();
            string cacheKey = key + (clamp ? "_c" : "") + (emissiveBackdrop ? "_bg" : "");
            if (matCache.TryGetValue(cacheKey, out var cached) && cached != null) return cached;

            string matPath = $"{MaterialsDir}/{cacheKey}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (existing != null)
            {
                matCache[cacheKey] = existing;
                return existing;
            }

            Texture2D tex = ExactApkSceneLoader.LoadTexture(key, clamp);
            Material mat = emissiveBackdrop && tex != null
                ? ProceduralTextures.MakeEmissiveMaterial(Color.white, Color.white, 0.9f)
                : (tex != null ? ProceduralTextures.MakeLitMaterial(Color.white, tex, 0.10f) : ProceduralTextures.MakeLitMaterial(new Color(0.72f, 0.68f, 0.64f), null, 0.10f));

            if (emissiveBackdrop && tex != null)
            {
                mat.mainTexture = tex;
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_EmissionMap")) mat.SetTexture("_EmissionMap", tex);
            }

            AssetDatabase.CreateAsset(mat, matPath);
            matCache[cacheKey] = mat;
            return mat;
        }

        private static Vector3 SnapInScene(Vector3 probePos, float yOffset)
        {
            if (Physics.Raycast(new Vector3(probePos.x, probePos.y + 6f, 0f), Vector3.down, out var hit, 36f, ~0, QueryTriggerInteraction.Ignore))
                return new Vector3(probePos.x, hit.point.y + yOffset, probePos.z);
            return probePos;
        }

        private static void BakeSteps(Transform parent, Vector3 start, Vector3 end, int count, Material groundMat, Material capMat)
        {
            for (int i = 0; i < count; i++)
            {
                float t = (i + 0.5f) / count;
                BakeBoxPlatform(parent, Vector3.Lerp(start, end, t), new Vector3(2.4f, 0.65f, 3.2f), groundMat, capMat);
            }
        }

        private static void BakeBoxPlatform(Transform parent, Vector3 center, Vector3 size, Material groundMat, Material capMat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "StepPlatform";
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = groundMat;
            if (capMat != null)
            {
                var cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(cap.GetComponent<Collider>());
                cap.transform.SetParent(go.transform, false);
                cap.transform.localPosition = new Vector3(0f, 0.46f, 0f);
                cap.transform.localScale = new Vector3(1.03f, 0.30f, 1.04f);
                cap.GetComponent<Renderer>().sharedMaterial = capMat;
            }
        }

        private static void BakeDoor(Transform parent, Vector3 pos, string targetId, string label)
        {
            var go = new GameObject("Door_" + targetId);
            go.transform.SetParent(parent, false);
            go.transform.position = pos + Vector3.up * 1.15f;
            var arch = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(arch.GetComponent<Collider>());
            arch.transform.SetParent(go.transform, false);
            arch.transform.localScale = new Vector3(1.25f, 2.1f, 0.22f);
            arch.GetComponent<Renderer>().sharedMaterial = GetOrCreateTextureMaterial("housewood_door", false, false);

            var lbl = new GameObject("DoorLabel");
            lbl.transform.SetParent(go.transform, false);
            lbl.transform.localPosition = new Vector3(0f, 1.75f, -0.4f);
            var tm = lbl.AddComponent<TextMesh>();
            tm.text = label; tm.fontSize = 34; tm.characterSize = 0.10f;
            tm.anchor = TextAnchor.MiddleCenter; tm.color = new Color(1f, 0.94f, 0.65f);

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(2.2f, 2.8f, 2.0f); col.isTrigger = true;
            var door = go.AddComponent<ZoneDoor>();
            door.TargetNodeId = targetId; door.Label = label;
        }

        private static void BakeChest(Transform parent, Vector3 pos, string id)
        {
            var go = new GameObject("Chest_" + id);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            InstantiatePersistentPod("chest", go.transform, null);
            var col = go.AddComponent<BoxCollider>();
            col.center = Vector3.up * 0.55f; col.size = new Vector3(1.5f, 1.3f, 1.2f); col.isTrigger = true;
            var ch = go.AddComponent<TreasureChest>();
            ch.ChestId = id; ch.ShardReward = 25;
        }

        private static void BakePot(Transform parent, Vector3 pos)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "BreakablePot";
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(0.72f, 0.45f, 0.72f);
            go.GetComponent<Renderer>().sharedMaterial = GetOrCreateTextureMaterial("pottery2", false, false);
            go.AddComponent<BreakableProp>();
        }

        private static void BakeFountain(Transform parent, Vector3 pos)
        {
            var go = new GameObject("HealingFountain");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            InstantiatePersistentPod("fountain", go.transform, null);
            var col = go.AddComponent<BoxCollider>();
            col.center = Vector3.up * 0.7f; col.size = new Vector3(2.2f, 2.0f, 2.0f); col.isTrigger = true;
            go.AddComponent<HealingFountain>();
        }

        private static void BakeStoryNpc(Transform parent, Vector3 pos, string npcName, string pod, string storyKey, bool isShop)
        {
            var go = new GameObject("NPC_" + npcName);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var model = InstantiatePersistentPod(pod, go.transform, null);
            if (model != null) model.transform.localRotation = Quaternion.Euler(0f, -25f, 0f);

            var lbl = new GameObject("NpcLabel");
            lbl.transform.SetParent(go.transform, false);
            lbl.transform.localPosition = new Vector3(0f, 2.25f, 0f);
            var tm = lbl.AddComponent<TextMesh>();
            tm.text = npcName; tm.fontSize = 30; tm.characterSize = 0.08f;
            tm.anchor = TextAnchor.MiddleCenter; tm.color = new Color(1f, 0.96f, 0.72f);

            var col = go.AddComponent<BoxCollider>();
            col.center = Vector3.up * 0.9f; col.size = new Vector3(1.8f, 2.0f, 1.8f); col.isTrigger = true;
            var npc = go.AddComponent<NPCInteractable>();
            npc.NPCName = npcName; npc.IsShopkeeper = isShop;
            if (!string.IsNullOrEmpty(storyKey))
            {
                go.AddComponent<BakedStoryNpcBinder>().StoryKey = storyKey;
            }
        }

        private static string GetDefaultBgForBiome(BiomeType biome) => biome switch
        {
            BiomeType.Grasslands => "grasslandsbackground_day",
            BiomeType.Village => "grasslandsbackground_day",
            BiomeType.Keep => "woodkeep_bg",
            BiomeType.Evernight => "forest_background",
            BiomeType.Graveyard => "graveyardback",
            BiomeType.City => "florennum_night_bg",
            BiomeType.Wastelands => "wasteland_bg",
            BiomeType.Ice => "atlon",
            _ => "cavesbackground2"
        };
    }
}
#endif
