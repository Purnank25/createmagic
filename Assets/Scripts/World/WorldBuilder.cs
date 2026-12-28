using UnityEngine;
using UnityEngine.SceneManagement;
using Swordigo.Core;
using Swordigo.Enemies;
using Swordigo.Player;

namespace Swordigo.World
{
    /// <summary>
    /// Procedural world & room builder for the ENTIRE 52-hexagon Swordigo world graph.
    /// Every node builds biome-matched platforms, directional N/S/E/W exit doors with
    /// destination labels, compressed sub-rooms, hubs, portals, exact chest star counts,
    /// ability-gated obstacles, enemies, and all 5 major bosses.
    /// </summary>
    public class WorldBuilder : MonoBehaviour
    {
        public static WorldBuilder Instance { get; private set; }
        private Transform zoneRoot;

        public MapNode CurrentNode { get; private set; }
        public int CurrentSubRoom { get; private set; }

        private Material earthMat;
        private Material grassMat;
        private Material stoneMat;
        private Material brickBgMat;
        private Material woodMat;

        private void Awake()
        {
            Instance = this;
            earthMat = ProceduralTextures.MakeLitMaterial(Color.white, ProceduralTextures.GetEarthRockTexture(), 0.08f, 0f, new Vector2(1.5f, 1.0f));
            grassMat = ProceduralTextures.MakeLitMaterial(Color.white, ProceduralTextures.GetGrassTopTexture(), 0.12f, 0f, new Vector2(2f, 1f));
            stoneMat = ProceduralTextures.MakeLitMaterial(new Color(0.68f, 0.68f, 0.72f), ProceduralTextures.GetStoneFloorTexture(), 0.18f, 0f, new Vector2(2f, 1f));
            brickBgMat = ProceduralTextures.MakeLitMaterial(new Color(0.85f, 0.75f, 0.68f), ProceduralTextures.GetDungeonBrickTexture(), 0.06f, 0f, new Vector2(14f, 6f));
            woodMat = ProceduralTextures.MakeLitMaterial(Color.white, ProceduralTextures.GetWoodTexture(), 0.1f);
        }

        // Legacy ZoneId shim for older callers
        public void LoadZone(ZoneId zone, Vector3 spawnPos)
        {
            string id = zone switch
            {
                ZoneId.Cairnwood => "cairnwood_village",
                ZoneId.ForgottenKeepCellar => "keep_2",
                ZoneId.ChamberOfMageblade => "chamber_mageblade",
                ZoneId.FlorennumOverseerLair => "overseers_lair",
                _ => "cairnwood_village"
            };
            LoadNode(id, spawnPos, 0);
        }

        private static System.Collections.Generic.Dictionary<string, string> unityScenePathById;

        public static string ResolveUnityScenePath(string sceneId)
        {
            if (string.IsNullOrEmpty(sceneId)) return null;
            if (unityScenePathById == null)
            {
                unityScenePathById = new System.Collections.Generic.Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase);
                int count = SceneManager.sceneCountInBuildSettings;
                for (int i = 0; i < count; i++)
                {
                    string path = SceneUtility.GetScenePathByBuildIndex(i);
                    if (string.IsNullOrEmpty(path)) continue;
                    string file = System.IO.Path.GetFileNameWithoutExtension(path);
                    unityScenePathById[file] = path;
                    // Also index without leading "001_" numeric prefix!
                    int us = file.IndexOf('_');
                    if (us > 0 && int.TryParse(file.Substring(0, us), out _))
                    {
                        unityScenePathById[file.Substring(us + 1)] = path;
                    }
                }
            }
            unityScenePathById.TryGetValue(sceneId, out string found);
            return found;
        }

        public void LoadNode(string nodeId, Vector3 spawnPos, int subRoom = 0)
        {
            // If a dedicated baked .unity scene exists in Build Settings (supports "001_town_herohouse" or "town_herohouse")!
            string scenePath = ResolveUnityScenePath(nodeId);
            if (!string.IsNullOrEmpty(scenePath))
            {
                var active = SceneManager.GetActiveScene();
                if (!string.Equals(active.path, scenePath, System.StringComparison.OrdinalIgnoreCase))
                {
                    SceneManager.LoadScene(scenePath);
                    return;
                }
            }

            // Prefer exact 112-scene APK map whenever the ID matches an authentic Swordigo .scene!
            var apkRoom = ExactApkWorldDatabase.GetRoom(nodeId);
            if (apkRoom != null)
            {
                LoadApkScene(apkRoom.id, spawnPos);
                return;
            }

            var node = WorldGraphDatabase.GetNode(nodeId) ?? WorldGraphDatabase.GetNode(WorldGraphDatabase.StartNodeId);
            if (node == null) return;

            CurrentNode = node;
            CurrentSubRoom = Mathf.Clamp(subRoom, 0, Mathf.Max(0, node.SubRoomCount - 1));

            if (zoneRoot != null) Destroy(zoneRoot.gameObject);
            zoneRoot = new GameObject($"Room_{node.Id}_sub{CurrentSubRoom}").transform;

            if (GameState.Instance != null)
            {
                GameState.Instance.CurrentSubRoom = CurrentSubRoom;
                GameState.Instance.RegisterNodeVisit(node.Id);
                GameState.Instance.SetDimensionRift(false);
            }

            CameraController.Instance?.SetBiomeMood(node.Biome);
            BuildNodeGeometry(node, CurrentSubRoom);

            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.TeleportTo(spawnPos);
            }

            string subSuffix = node.SubRoomCount > 1 ? $"  [Room {CurrentSubRoom + 1}/{node.SubRoomCount}]" : "";
            if (!node.IsUnmarked)
            {
                GameState.Instance?.Toast($"{node.Name} ({node.Coord.x}, {node.Coord.y}){subSuffix}");
            }
        }

        /// <summary>
        /// Loads one of the 112 EXACT Swordigo .scene rooms extracted directly from the APK
        /// (with every real portal link, chest count, biome mood, hub NPCs, and bosses!).
        /// </summary>
        public void LoadApkScene(string sceneId, Vector3 spawnPos)
        {
            var room = ExactApkWorldDatabase.GetRoom(sceneId);
            if (room == null) return;

            string prevSceneId = GameState.Instance != null ? GameState.Instance.CurrentNodeId : "";
            CurrentNode = null;
            CurrentSubRoom = 0;

            if (zoneRoot != null) Destroy(zoneRoot.gameObject);
            zoneRoot = new GameObject($"APK_{room.id}").transform;

            BiomeType biome = ExactApkWorldDatabase.ParseBiome(room.biome);
            if (GameState.Instance != null)
            {
                GameState.Instance.CurrentSubRoom = 0;
                GameState.Instance.RegisterNodeVisit(room.id);
                GameState.Instance.SetDimensionRift(false);
            }

            CameraController.Instance?.SetBiomeMood(biome);
            GetBiomeMaterials(biome, out Material groundMat, out Material capMat, out Material bgMat, out bool hasSky);

            var exact = ExactApkSceneLoader.GetScene(room.id);
            float minGroundY = -18f;
            Vector3 chosenSpawn = spawnPos;

            if (exact != null && exact.groundPolygons != null && exact.groundPolygons.Length > 0)
            {
                // 1. Exact Painted APK Backdrop (moves smoothly in background behind camera)
                BuildExactBackdrop(exact.bg, biome);

                // 2. Exact 2.5D Extruded GroundPolygons with real rock + grass cap textures!
                float bestGroundX = 0f, bestGroundY = 0f;
                bool foundGround = false;
                foreach (var gp in exact.groundPolygons)
                {
                    ExactApkSceneLoader.BuildGroundPolygonObject(gp, zoneRoot);
                    if (gp.pts != null)
                    {
                        for (int i = 1; i < gp.pts.Length; i += 2)
                        {
                            float wy = gp.y + gp.pts[i];
                            if (wy < minGroundY) minGroundY = wy;
                            if (!foundGround || wy > bestGroundY)
                            {
                                foundGround = true;
                                bestGroundX = gp.x + gp.pts[i - 1];
                                bestGroundY = wy;
                            }
                        }
                    }
                }

                // 3. All real 3D .POD structures, houses, trees, rocks, fences, lamps!
                // Note: Swordigo uses OpenGL Z (+Z toward camera, -Z background), Unity uses -Z toward camera, +Z background!
                // Model.f101.f2 (stored in m.rx) is vertical-axis yaw rotation in Swordigo!
                if (exact.models != null)
                {
                    foreach (var m in exact.models)
                    {
                        // Hide sleeping hero-in-bed mesh once woken up (or during gameplay)
                        if (room.id == "town_herohouse" && m.pod == "bed_hero" && GrimoireSystem.Instance != null && GrimoireSystem.Instance.HasBrassSword)
                            continue;
                        var podGo = ExactApkSceneLoader.InstantiatePodModel(m.pod, zoneRoot, m.tex);
                        if (podGo == null) continue;
                        float unityZ = -m.z;
                        if (unityZ < -8.5f) unityZ = -8.5f;
                        Vector3 mPos = new Vector3(m.x, m.y, unityZ);
                        // Snap decorative NPCs standing on gameplay ground so they never float
                        if (m.pod.StartsWith("npc_") && Mathf.Abs(unityZ) < 2.5f)
                        {
                            mPos = SnapToGround(new Vector3(m.x, m.y + 2f, 0f), 0f);
                            mPos.z = unityZ;
                        }
                        podGo.transform.position = mPos;
                        podGo.transform.rotation = Quaternion.Euler(0f, -m.rx, m.rotZ + m.rz);
                        podGo.transform.localScale = Vector3.one * (m.scale > 0.01f ? m.scale : 1f);
                    }
                }

                // Add walkable stone/wood steps in Cairnwood Village (town_part1) between lower street and upper cliffs
                if (room.id == "town_part1")
                {
                    BuildSteps(new Vector3(22.5f, -5.4f, 0f), new Vector3(31.2f, 4.3f, 0f), 7, groundMat, capMat);
                    BuildSteps(new Vector3(33.5f, 4.3f, 0f), new Vector3(45.5f, 10.6f, 0f), 5, groundMat, capMat);
                    BuildSteps(new Vector3(58.8f, 4.3f, 0f), new Vector3(70.0f, 9.6f, 0f), 4, groundMat, capMat);
                }

                // 4. Exact Spawn Point resolution (spawn_from_<prev> -> spawn_default -> first spawn)
                if (exact.spawns != null && exact.spawns.Length > 0)
                {
                    ExactSpawnData match = null;
                    if (!string.IsNullOrEmpty(prevSceneId))
                    {
                        foreach (var sp in exact.spawns)
                        {
                            if (sp.id != null && sp.id.Contains(prevSceneId)) { match = sp; break; }
                        }
                    }
                    if (match == null)
                    {
                        foreach (var sp in exact.spawns)
                        {
                            if (sp.id == "spawn_default") { match = sp; break; }
                        }
                    }
                    if (match == null) match = exact.spawns[0];
                    chosenSpawn = new Vector3(match.x, match.y + 0.6f, 0f);
                }
                else if (foundGround)
                {
                    chosenSpawn = new Vector3(bestGroundX, bestGroundY + 1.5f, 0f);
                }

                // 5. Exact Portals at their real coordinates!
                if (exact.portals != null)
                {
                    foreach (var p in exact.portals)
                    {
                        var tRoom = ExactApkWorldDatabase.GetRoom(p.target);
                        string lbl = tRoom != null ? tRoom.name : p.target;
                        BuildDoor(new Vector3(p.x, p.y - p.h * 0.35f, 0.2f), p.target, 0, Vector3.zero, lbl);
                    }
                }

                // 6. Exact Chests & Pots at real coordinates!
                if (exact.chests != null)
                {
                    for (int i = 0; i < exact.chests.Length; i++)
                    {
                        var c = exact.chests[i];
                        BuildChest(new Vector3(c.x, c.y, 0f), $"{room.id}_chest_{i}", 25, 0, TrinketType.None);
                    }
                }
                if (exact.pots != null)
                {
                    foreach (var p in exact.pots) BuildPot(new Vector3(p.x, p.y, 0f));
                }
                if (exact.monsters != null)
                {
                    foreach (var m in exact.monsters)
                    {
                        string ml = (m.name ?? "").ToLowerInvariant();
                        Vector3 gPos = SnapToGround(new Vector3(m.x, m.y + 3f, 0f), 0f);
                        if (ml.Contains("mage")) SpawnEnemy<MageEnemy>(gPos);
                        else if (ml.Contains("skeleton")) SpawnEnemy<SkeletonEnemy>(gPos);
                        else if (ml.Contains("beetle")) SpawnEnemy<BushBeetleEnemy>(gPos + Vector3.up * 1.8f);
                        else SpawnEnemy<GrasswalkerEnemy>(gPos);
                    }
                }
            }
            else
            {
                BuildExactBackdrop("", biome);
                float halfW = Mathf.Max(22f, (room.neighbors != null ? room.neighbors.Length : 2) * 3.8f);
                BuildPlatform(new Vector3(0f, -1.6f, 0f), new Vector3(halfW * 2f + 4f, 3.2f, 4f), groundMat, capMat);
                if (room.neighbors != null && room.neighbors.Length > 0)
                {
                    int n = room.neighbors.Length;
                    float span = Mathf.Max(14f, (halfW - 3.5f) * 2f);
                    for (int i = 0; i < n; i++)
                    {
                        string targetId = room.neighbors[i];
                        var target = ExactApkWorldDatabase.GetRoom(targetId);
                        BuildDoor(new Vector3(n == 1 ? halfW - 3.5f : Mathf.Lerp(-span * 0.5f, span * 0.5f, i / (float)(n - 1)), 0f, 0.4f), targetId, 0, Vector3.zero, target != null ? target.name : targetId);
                    }
                }
                chosenSpawn = new Vector3(0f, 1.4f, 0f);
            }

            if (room.hasCheckpointPortal || room.id == "town_part1" || room.id == "wasteland_town" || room.id == "florennum_part1")
            {
                BuildPortal(chosenSpawn + new Vector3(-2.4f, 0f, 1.0f), room.id);
            }

            // Story Hubs & Grimoire NPCs inside real APK scene IDs!
            if (room.id == "town_part1")
            {
                BuildFountain(SnapToGround(new Vector3(-16.5f, -4.0f, 0f), 0f) + new Vector3(0f, 0f, 0.8f));
                var villager = BuildNPC(SnapToGround(new Vector3(-56.0f, -6.0f, 0f), 0f) + new Vector3(0f, 0f, 0.6f), "Cairnwood Villager", "", false, false, new Color(0.32f, 0.72f, 0.36f));
                villager.OnInteractOverride = () =>
                {
                    var gr = GrimoireSystem.Instance;
                    if (gr != null && !gr.HasBrassSword)
                    {
                        gr.HasBrassSword = true;
                        gr.ShowDialogue("Cairnwood Villager",
                            "Good, you're awake! Your Master hurried into the woods hours ago with his satchel and hasn't come back. Go look for him—and take this Brass Sword!",
                            new Color(0.35f, 0.78f, 0.38f));
                    }
                    else
                    {
                        gr?.ShowDialogue("Cairnwood Villager", "Head into Cairnwood Woods (town_woods1 → town_woods_end) to save your Master!", new Color(0.35f, 0.78f, 0.38f));
                    }
                };
                BuildNPC(SnapToGround(new Vector3(10.0f, -4.0f, 0f), 0f) + new Vector3(0f, 0f, 0.6f), "Shopkeeper", "Buy Swords, Armor & Ink Pigments!", true, false, new Color(0.88f, 0.56f, 0.18f));
            }
            else if (room.id == "town_woods_end")
            {
                var master = BuildNPC(SnapToGround(chosenSpawn + new Vector3(3.0f, 2.0f, 0f), 0f) + new Vector3(0f, 0f, 0.6f), "Wounded Master", "", false, false, new Color(0.45f, 0.85f, 1f));
                master.OnInteractOverride = () =>
                {
                    var gr = GrimoireSystem.Instance;
                    if (gr == null) return;
                    gr.BestowGrimoire();
                    gr.ShowDialogue("Master (Final Words)",
                        "Stay back... the Corruptor overwhelmed me. Take my Grimoire and silver-nibbed Runic Pen. A symbol shapes the force, and a closed ring gives it life. Draw a Projection Sigil now!",
                        new Color(0.45f, 0.85f, 1f),
                        () =>
                        {
                            // Spawn the ambushing Dual-Bladed Corruptor facing the Hero!
                            SpawnEnemy<CorruptorBoss>(chosenSpawn + new Vector3(8.5f, 0.05f, 0f));
                            gr.OpenCanvas(SigilType.Projection, false);
                        });
                };
            }
            else if (room.id == "plains_woodkeep_cellar")
            {
                var tablet = BuildNPC(chosenSpawn + new Vector3(3.0f, -0.5f, 0.8f), "Master's Spirit (Rupture Tablet)", "", false, false, new Color(0.32f, 0.68f, 1f));
                tablet.OnInteractOverride = () =>
                {
                    var gr = GrimoireSystem.Instance;
                    if (gr == null) return;
                    gr.UnlockSigil(SigilType.Rupture);
                    gr.ShowDialogue("Master (Spirit)", "Copy the Rupture Sigil from this tablet to shatter cracked barriers!", new Color(0.32f, 0.68f, 1f), () => gr.OpenCanvas(SigilType.Rupture, false));
                };
            }
            else if (room.id == "florennum_jail_boss") SpawnEnemy<OverseerBoss>(chosenSpawn + new Vector3(6.0f, 3.0f, 0f));
            else if (room.id == "fire_partBoss") { var b = SpawnEnemy<OverseerBoss>(chosenSpawn + new Vector3(6.0f, 3.0f, 0f)); b.EnemyName = "Flame Boss"; b.Level = 16; b.BossId = "flame_boss_3"; }
            else if (room.id == "icecastle_partBoss") { var b = SpawnEnemy<CorruptorBoss>(chosenSpawn + new Vector3(6.0f, 0.05f, 0f)); b.EnemyName = "Corrupted Dwarven King"; b.Level = 18; b.BossId = "dwarven_king_4"; }
            else if (room.id == "worldsend_part9") { var b = SpawnEnemy<CorruptorBoss>(chosenSpawn + new Vector3(6.0f, 0.05f, 0f)); b.EnemyName = "Master of Chaos"; b.Level = 22; b.MaxHP = 220; b.BossId = "master_of_chaos"; }
            else if (room.id == "plains_woodkeep3") SpawnEnemy<CorruptorBoss>(chosenSpawn + new Vector3(6.0f, 0.05f, 0f));

            if (GameState.Instance != null)
            {
                GameState.Instance.CheckpointNodeId = room.id;
                GameState.Instance.CheckpointPos = chosenSpawn;
            }
            if (CameraController.Instance != null)
            {
                CameraController.Instance.MinY = minGroundY - 2.0f;
            }
            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.FallLimitY = minGroundY - 14f;
                PlayerController.Instance.TeleportTo(chosenSpawn);
            }
            GameState.Instance?.Toast($"{room.name} [{room.id}]  •  {room.biome}");
        }

        private void BuildExactBackdrop(string bgName, BiomeType biome)
        {
            string texName = !string.IsNullOrEmpty(bgName) ? bgName : biome switch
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

            var tex = ExactApkSceneLoader.LoadTexture(texName, true);
            var bg = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(bg.GetComponent<Collider>());
            bg.name = "ExactBackdrop_" + texName;
            if (CameraController.Instance != null)
            {
                for (int i = CameraController.Instance.transform.childCount - 1; i >= 0; i--)
                {
                    var ch = CameraController.Instance.transform.GetChild(i);
                    if (ch.name.StartsWith("ExactBackdrop_")) Destroy(ch.gameObject);
                }
                bg.transform.SetParent(CameraController.Instance.transform, false);
                bg.transform.localPosition = new Vector3(0f, 0f, 95f);
                bg.transform.localRotation = Quaternion.identity;
                bg.transform.localScale = new Vector3(135f, 82f, 1f);
            }
            else
            {
                bg.transform.SetParent(zoneRoot, false);
                bg.transform.position = new Vector3(0f, 5f, 24f);
                bg.transform.localScale = new Vector3(120f, 64f, 1f);
            }

            if (tex != null)
            {
                var mat = ProceduralTextures.MakeEmissiveMaterial(Color.white, Color.white, 0.9f);
                mat.mainTexture = tex;
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_EmissionMap")) mat.SetTexture("_EmissionMap", tex);
                bg.GetComponent<Renderer>().material = mat;
            }
        }

        private void BuildNodeGeometry(MapNode node, int subRoom)
        {
            // Biome color palette (kept simple & readable — visuals can be refined later!)
            GetBiomeMaterials(node.Biome, out Material groundMat, out Material capMat, out Material bgMat, out bool hasSky);

            // Background wall or distant silhouettes
            if (hasSky)
            {
                BuildSkySilhouettes(node.Biome);
            }
            else
            {
                var bg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(bg.GetComponent<Collider>());
                bg.name = "RoomBackWall";
                bg.transform.SetParent(zoneRoot, false);
                bg.transform.position = new Vector3(0f, 5f, 4.5f);
                bg.transform.localScale = new Vector3(62f, 24f, 0.5f);
                bg.GetComponent<Renderer>().material = bgMat;
            }

            // Room width scales cleanly with content
            float halfW = node.IsBoss ? 16f : 22f;
            float floorY = -1.6f;

            // Main floor segments (with a gap if Dragon's Grasp / Dimension Rift gate room)
            bool hasMidGap = !node.IsBoss && (node.RequiredAbility == "DragonsGrasp" || node.RequiredAbility == "DimensionRift");
            if (hasMidGap)
            {
                BuildPlatform(new Vector3(-halfW * 0.55f, floorY, 0f), new Vector3(halfW * 0.9f, 3.2f, 4f), groundMat, capMat);
                BuildPlatform(new Vector3(halfW * 0.55f, floorY, 0f), new Vector3(halfW * 0.9f, 3.2f, 4f), groundMat, capMat);
                if (node.RequiredAbility == "DragonsGrasp")
                {
                    BuildGrappleBlob(new Vector3(0f, 4.6f, 0f));
                }
                else
                {
                    BuildRiftPlatform(new Vector3(0f, 0.0f, 0f), new Vector3(7.5f, 0.8f, 3.2f));
                }
            }
            else
            {
                BuildPlatform(new Vector3(0f, floorY, 0f), new Vector3(halfW * 2f + 4f, 3.2f, 4f), groundMat, capMat);
            }

            // Solid boundary walls so player stays in room bounds
            BuildPlatform(new Vector3(-halfW - 1.5f, 5f, 0f), new Vector3(1.5f, 16f, 4f), groundMat, null);
            BuildPlatform(new Vector3(halfW + 1.5f, 5f, 0f), new Vector3(1.5f, 16f, 4f), groundMat, null);

            // Upper platforms for verticality, chests & North exits
            bool hasNorth = !string.IsNullOrEmpty(node.NorthId);
            BuildPlatform(new Vector3(-8.5f, 3.0f, 0f), new Vector3(7.5f, 1.0f, 3.2f), groundMat, capMat);
            BuildPlatform(new Vector3(8.5f, 3.0f, 0f), new Vector3(7.5f, 1.0f, 3.2f), groundMat, capMat);
            if (hasNorth || node.TotalChests >= 2)
            {
                BuildPlatform(new Vector3(0f, 5.8f, 0f), new Vector3(8.0f, 1.0f, 3.2f), groundMat, capMat);
            }

            // Required Magic Bomb cracked barrier
            if (node.RequiredAbility == "MagicBomb")
            {
                BuildCrackedBarrier(new Vector3(4.5f, 1.6f, 0f));
                BuildSignpost(new Vector3(2.2f, 0.05f, 1.2f), "Cracked Barrier → Use Magic Bomb [2]");
            }

            // Chambers of Power: 4 Mageblade Shards rising bridge
            if (node.RequiredAbility == "4MagebladeShards")
            {
                bool has4 = GameState.Instance != null && GameState.Instance.MagebladeShards >= 4;
                if (has4)
                {
                    BuildPlatform(new Vector3(0f, 0.6f, 0f), new Vector3(10f, 0.8f, 3.5f), ProceduralTextures.MakeEmissiveMaterial(new Color(1f, 0.82f, 0.25f), new Color(1f, 0.72f, 0.1f), 1.5f), null);
                    BuildSignpost(new Vector3(-2.5f, 0.05f, 1.2f), "Mageblade Bridge Raised! Reforge complete.");
                }
                else
                {
                    BuildSignpost(new Vector3(-2.5f, 0.05f, 1.2f), $"Requires 4 Mageblade Shards ({GameState.Instance?.MagebladeShards ?? 0}/4)");
                }
            }

            // Multi-room compression navigation inside same MapNodeId
            bool atFirstSub = subRoom == 0;
            bool atLastSub = subRoom == node.SubRoomCount - 1;

            // West Exit (either previous sub-room OR connected West node)
            if (!atFirstSub)
            {
                BuildDoor(new Vector3(-halfW + 1.8f, 0.0f, 0.2f), node.Id, subRoom - 1, new Vector3(halfW - 4.0f, 1.2f, 0f), $"← {node.Name} [{subRoom}/{node.SubRoomCount}]");
            }
            else if (!string.IsNullOrEmpty(node.WestId))
            {
                var west = WorldGraphDatabase.GetNode(node.WestId);
                BuildDoor(new Vector3(-halfW + 1.8f, 0.0f, 0.2f), west.Id, Mathf.Max(0, west.SubRoomCount - 1), new Vector3(16f, 1.2f, 0f), $"← {west.Name}");
            }

            // East Exit (either next sub-room OR connected East node)
            if (!atLastSub)
            {
                BuildDoor(new Vector3(halfW - 1.8f, 0.0f, 0.2f), node.Id, subRoom + 1, new Vector3(-halfW + 4.0f, 1.2f, 0f), $"{node.Name} [{subRoom + 2}/{node.SubRoomCount}] →");
            }
            else if (!string.IsNullOrEmpty(node.EastId))
            {
                var east = WorldGraphDatabase.GetNode(node.EastId);
                BuildDoor(new Vector3(halfW - 1.8f, 0.0f, 0.2f), east.Id, 0, new Vector3(-16f, 1.2f, 0f), $"{east.Name} →");
            }

            // North Exit (only on first/main sub-room for clean graph routing)
            if (atFirstSub && hasNorth)
            {
                var north = WorldGraphDatabase.GetNode(node.NorthId);
                BuildDoor(new Vector3(0f, 6.3f, 0.2f), north.Id, 0, new Vector3(0f, 1.2f, 0f), $"↑ {north.Name}");
            }

            // South Exit
            if (atFirstSub && !string.IsNullOrEmpty(node.SouthId))
            {
                var south = WorldGraphDatabase.GetNode(node.SouthId);
                BuildDoor(new Vector3(-4.0f, 0.0f, 0.2f), south.Id, 0, new Vector3(0f, 4.5f, 0f), $"↓ {south.Name}");
            }

            // Signpost displaying this node's exact landmarks from the GDD
            if (!string.IsNullOrEmpty(node.Landmark))
            {
                BuildSignpost(new Vector3(-11.5f, 0.05f, 1.2f), node.Landmark);
            }

            // Portal (checkpoint + fast travel)
            if (node.HasPortal && atFirstSub)
            {
                BuildPortal(new Vector3(-14.2f, 0.1f, 1.2f), node.Id);
            }

            // Hub NPCs & Healer Fountain
            if (node.IsHub && atFirstSub)
            {
                BuildFountain(new Vector3(-6.5f, 0.05f, 0.8f));
                BuildNPC(new Vector3(-2.5f, 0.05f, 0.8f), "Shopkeeper", "Browse Swords, Armor & Elemental Ink Pigments!", true, false, new Color(0.88f, 0.56f, 0.18f));
                if (node.Id == "cairnwood_village")
                {
                    var villager = BuildNPC(new Vector3(4.5f, 0.05f, 0.8f), "Cairnwood Villager", "", false, false, new Color(0.32f, 0.72f, 0.36f));
                    villager.OnInteractOverride = () =>
                    {
                        var gr = GrimoireSystem.Instance;
                        if (gr != null && !gr.HasBrassSword)
                        {
                            gr.HasBrassSword = true;
                            gr.ShowDialogue("Cairnwood Villager",
                                "Good, you're awake! Your Master hurried into the woods hours ago with his satchel and hasn't come back. Go look for him—and take this Brass Sword. You shouldn't walk those trees unarmed.",
                                new Color(0.35f, 0.78f, 0.38f));
                        }
                        else
                        {
                            gr?.ShowDialogue("Cairnwood Villager", "Head north into Cairnwood Forest (0, 1 → -1, 1) to find your Master!", new Color(0.35f, 0.78f, 0.38f));
                        }
                    };

                    var elder = BuildNPC(new Vector3(2.0f, 0.05f, 0.8f), "The Elder", "", false, false, new Color(0.42f, 0.72f, 1f));
                    elder.OnInteractOverride = () =>
                    {
                        var gr = GrimoireSystem.Instance;
                        if (gr == null) return;
                        if (GameState.Instance != null && GameState.Instance.MagebladeShards >= 1 && !gr.ElderVisitedWithShard1)
                        {
                            gr.ElderVisitedWithShard1 = true;
                            gr.SetQuest(QuestId.Q04_SpeakToKing);
                            gr.ShowDialogue("The Elder",
                                "The Mageblade... shattered! And the Master Seal etched along its metal is broken with it. Only the King of Florennum holds the ancient archives. Head east through Evernight Forest—and hide that Grimoire near the city gates!",
                                new Color(0.42f, 0.72f, 1f));
                        }
                        else if (gr.ElderVisitedWithShard1)
                        {
                            gr.ShowDialogue("The Elder", "This game has no Error.", new Color(0.42f, 0.72f, 1f));
                        }
                        else if (gr.HasGrimoire)
                        {
                            gr.VillageIsDaytime = true;
                            gr.SetQuest(QuestId.Q02_LegendaryWeapon);
                            gr.ShowDialogue("The Elder",
                                "So your Master passed his Grimoire to you... Your ink alone won't fell a Corruptor—their chaos unravels ordinary circles. You need the Mageblade, sealed inside Forgotten Keep east across The Plains. Go claim it!",
                                new Color(0.42f, 0.72f, 1f));
                        }
                        else
                        {
                            gr.ShowDialogue("The Elder", "Find your Master in Cairnwood Forest (-1, 1) first, apprentice.", new Color(0.42f, 0.72f, 1f));
                        }
                    };
                }
                else
                {
                    var townNpc = BuildNPC(new Vector3(2.0f, 0.05f, 0.8f), node.Id == "florennum_city" ? "Florennum Citizen" : "Greyhedge Villager", "", false, false, new Color(0.42f, 0.72f, 1f));
                    townNpc.OnInteractOverride = () =>
                    {
                        string line = node.Id == "florennum_city"
                            ? "Put that book away before the patrol sees it! The Overseer and his Scribe-Mages outlawed private Grimoires, confiscated everyone's ink, and threw our King into his own dungeon."
                            : "The Overseer's thugs never bothered marching this far east. Past town, south drops into Great Caves & Fiery Depths, and north climbs into the Snowy Peaks.";
                        GrimoireSystem.Instance?.ShowDialogue(townNpc.NPCName, line, new Color(0.65f, 0.78f, 1f));
                    };
                }
            }
            else if (node.Id == "cairnwood_forest_w")
            {
                var master = BuildNPC(new Vector3(0f, 0.05f, 0.8f), "Dying Master", "", false, false, new Color(0.55f, 0.85f, 1f));
                master.OnInteractOverride = () =>
                {
                    var gr = GrimoireSystem.Instance;
                    if (gr == null) return;
                    gr.BestowGrimoire();
                    gr.ShowDialogue("Master (Final Words)",
                        "Stay back... the Corruptors have returned. Take my Grimoire and silver-nibbed Runic Pen. A symbol shapes the force, and a closed ring gives it life. You must draw your own spells from here! (Opening your Grimoire now...)",
                        new Color(0.45f, 0.85f, 1f),
                        () => gr.OpenCanvas(SigilType.Projection, false));
                };
            }
            else if (node.Id == "plains_2")
            {
                var ferry = BuildNPC(new Vector3(-3.0f, 0.05f, 0.8f), "The Ferryman", "", false, false, new Color(0.65f, 0.48f, 0.25f));
                ferry.OnInteractOverride = () =>
                {
                    var gr = GrimoireSystem.Instance;
                    if (gr == null) return;
                    if (!gr.CompletedQuests.Contains(QuestId.Q03_RecoverVase))
                    {
                        gr.CompleteSubQuest(QuestId.Q03_RecoverVase);
                        gr.ShowDialogue("The Ferryman",
                            "Want across the river? Not until I get my Vase back! A beast locked itself in the Abandoned Guard Tower. Take this key and bring it back unbroken—the raft's yours!",
                            new Color(0.85f, 0.65f, 0.30f));
                    }
                    else
                    {
                        gr.ShowDialogue("The Ferryman", "Not even a crack! The raft's moving now. Keep that Grimoire dry across the water!", new Color(0.85f, 0.65f, 0.30f));
                    }
                };
            }
            else if (node.Id == "keep_2" && atFirstSub)
            {
                var tablet = BuildNPC(new Vector3(-3.5f, 0.05f, 0.8f), "Master's Spirit (Rupture Tablet)", "", false, false, new Color(0.32f, 0.65f, 1f));
                tablet.OnInteractOverride = () =>
                {
                    var gr = GrimoireSystem.Instance;
                    if (gr == null) return;
                    gr.UnlockSigil(SigilType.Rupture);
                    gr.ShowDialogue("Master (Spirit)",
                        "The old builders carved a Rupture Sigil into this wall—it stores force inside a vessel before bursting outward. Copy its strokes into your Grimoire and shatter the cracked barriers ahead!",
                        new Color(0.32f, 0.68f, 1f),
                        () => gr.OpenCanvas(SigilType.Rupture, false));
                };
            }
            else if (node.Id == "wellcliff_campsite")
            {
                var camper = BuildNPC(new Vector3(0f, 0.05f, 0.8f), "Lone Camper", "", false, false, new Color(0.88f, 0.56f, 0.72f));
                camper.OnInteractOverride = () => GrimoireSystem.Instance?.ShowDialogue("Lone Camper",
                    "A great evil lurks on the lower route. Even the air down there smells of burnt ink. Do not go there!", new Color(0.95f, 0.42f, 0.55f));
            }
            else if (node.Id == "florennum_dungeon_1")
            {
                var king = BuildNPC(new Vector3(0f, 0.05f, 0.8f), "King of Florennum", "", false, false, new Color(0.95f, 0.78f, 0.22f));
                king.OnInteractOverride = () =>
                {
                    var gr = GrimoireSystem.Instance;
                    if (gr == null) return;
                    if (GameState.Instance != null && GameState.Instance.MagebladeShards >= 2)
                    {
                        gr.SetQuest(QuestId.Q06_FieryDepths);
                        gr.ShowDialogue("King of Florennum",
                            "You bested the Overseer with your own ink and blade! A third shard lies beneath the eastern mountains. Cross the Wastelands, pass through Great Caves, and descend into the Fiery Depths.",
                            new Color(1f, 0.84f, 0.28f));
                    }
                    else
                    {
                        gr.SetQuest(QuestId.Q05_SecondShard);
                        gr.ShowDialogue("King of Florennum",
                            "That silver-nibbed pen... you were trained by my oldest friend? The traitor calling himself The Overseer seized my throne and took the Second Shard above. Stop him and reclaim it!",
                            new Color(1f, 0.84f, 0.28f));
                    }
                };
            }
            else if (node.Id == "fiery_depths_2")
            {
                var forge = BuildNPC(new Vector3(0f, 0.05f, 0.8f), "Master's Spirit (Forge Pillar)", "", false, false, new Color(0.85f, 0.35f, 1f));
                forge.OnInteractOverride = () =>
                {
                    var gr = GrimoireSystem.Instance;
                    if (gr == null) return;
                    gr.UnlockSigil(SigilType.Tether);
                    gr.ShowDialogue("Master (Spirit)",
                        "Study the Tether Sigil etched on this forge pillar—draw a binding-chain spell in your Grimoire to swing across chasms or pull flying beasts straight into your reach!",
                        new Color(0.85f, 0.38f, 1f),
                        () => gr.OpenCanvas(SigilType.Tether, false));
                };
            }
            else if (node.Id == "snowy_slopes_1")
            {
                var smith = BuildNPC(new Vector3(0f, 0.05f, 0.8f), "Unknown Axe Wielder", "", false, false, new Color(0.65f, 0.78f, 0.92f));
                smith.OnInteractOverride = () =>
                {
                    var gr = GrimoireSystem.Instance;
                    if (gr == null) return;
                    if (!gr.CompletedQuests.Contains(QuestId.Q08_GoldenBoulder))
                    {
                        gr.CompleteSubQuest(QuestId.Q08_GoldenBoulder);
                        gr.ShowDialogue("Unknown Axe Wielder",
                            "Gate ahead's sealed solid! I'll hammer out a heavy gold key for you for a Golden Boulder from the Infested Gold Mine. Here—take it once you clear Szz, The Nest Queen!",
                            new Color(0.95f, 0.82f, 0.32f));
                    }
                    else
                    {
                        gr.ShowDialogue("Unknown Axe Wielder", "There's your gold key. Good luck inside the Frozen Temple!", new Color(0.95f, 0.82f, 0.32f));
                    }
                };
            }
            else if (node.Id == "hall_of_trials")
            {
                var riftMaster = BuildNPC(new Vector3(0f, 0.05f, 0.8f), "Master's Spirit (Broken Circle)", "", false, false, new Color(1f, 0.25f, 0.28f));
                riftMaster.OnInteractOverride = () =>
                {
                    var gr = GrimoireSystem.Instance;
                    if (gr == null) return;
                    gr.UnlockSigil(SigilType.Rift);
                    gr.ShowDialogue("Master (Spirit)",
                        "Remember the first law: always close the ring. Yet beyond this door lies a Broken Circle—leaving the outer ring UNCLOSED tears a rift into the Corruptors' dimension. Keep it open too long, and Dark Energy will hunt you!",
                        new Color(1f, 0.28f, 0.28f),
                        () => gr.OpenCanvas(SigilType.Rift, false));
                };
            }
            else if (node.Id == "chambers_of_power")
            {
                var altar = BuildNPC(new Vector3(0f, 0.05f, 0.8f), "Reforging Altar", "", false, false, new Color(1f, 0.85f, 0.25f));
                altar.OnInteractOverride = () =>
                {
                    var gr = GrimoireSystem.Instance;
                    if (gr == null) return;
                    if (GameState.Instance != null && GameState.Instance.MagebladeShards >= 4)
                    {
                        gr.ShowDialogue("Master (Spirit)",
                            "Every sigil you learned—Force, Rupture, Tether, and Rift—was only a piece of the ancient Master Seal. Take your pen and draw the binding circle around the 4 shards yourself!",
                            new Color(1f, 0.85f, 0.25f),
                            () => gr.OpenCanvas(SigilType.MasterSeal, true));
                    }
                    else
                    {
                        gr.ShowDialogue("Reforging Altar", $"You need all 4 Mageblade Shards to reforge the blade ({GameState.Instance?.MagebladeShards ?? 0}/4).", new Color(1f, 0.72f, 0.25f));
                    }
                };
            }

            // Treasure Chests matching exact node star count (1 to 3!)
            if (atFirstSub && node.TotalChests > 0)
            {
                Vector3[] chestSpots =
                {
                    new Vector3(8.5f, 3.55f, 0f),
                    new Vector3(-8.5f, 3.55f, 0f),
                    new Vector3(0f, 6.35f, 0f)
                };
                for (int i = 0; i < Mathf.Min(node.TotalChests, 3); i++)
                {
                    string chestId = $"{node.Id}_chest_{i}";
                    int swordReward = (node.Id == "evernight_1" && i == 0) ? 3 :
                                      (node.Id == "greyhedge_village" && i == 0) ? 5 :
                                      (node.Id == "purplemoor_crypt" && i == 0) ? 6 : 0;
                    TrinketType trinketReward = (node.Id == "wellcliff_graveyard" && i == 0) ? TrinketType.Shadow :
                                                (node.Id == "florennum_city" && i == 0) ? TrinketType.Ice : TrinketType.None;
                    BuildChest(chestSpots[i], chestId, 25 + Mathf.Abs(node.Coord.x) * 4, swordReward, trinketReward);
                }
            }

            // Breakable pots
            BuildPot(new Vector3(5.5f, 0.5f, 0f));
            BuildPot(new Vector3(6.6f, 0.5f, 0f));

            // Enemies & Bosses
            if (node.IsBoss)
            {
                SpawnBossForNode(node);
            }
            else if (!node.IsHub && node.Id != "hall_of_trials")
            {
                SpawnEnemiesForBiome(node.Biome, halfW);
            }
        }

        private void GetBiomeMaterials(BiomeType biome, out Material groundMat, out Material capMat, out Material bgMat, out bool hasSky)
        {
            hasSky = biome == BiomeType.Grasslands || biome == BiomeType.Village || biome == BiomeType.City || biome == BiomeType.Wastelands || biome == BiomeType.Ice;
            switch (biome)
            {
                case BiomeType.Grasslands:
                case BiomeType.Village:
                    groundMat = earthMat; capMat = grassMat; bgMat = brickBgMat; break;
                case BiomeType.Evernight:
                    groundMat = ProceduralTextures.MakeLitMaterial(Color.white, ProceduralTextures.LoadApkTexture("forest_ground_2x") ?? ProceduralTextures.GetEarthRockTexture());
                    capMat = ProceduralTextures.MakeLitMaterial(Color.white, ProceduralTextures.LoadApkTexture("forest_grass_2x") ?? ProceduralTextures.GetGrassTopTexture());
                    bgMat = brickBgMat; break;
                case BiomeType.Graveyard:
                    groundMat = ProceduralTextures.MakeLitMaterial(Color.white, ProceduralTextures.LoadApkTexture("graveyard_ground_2x") ?? ProceduralTextures.GetEarthRockTexture());
                    capMat = ProceduralTextures.MakeLitMaterial(Color.white, ProceduralTextures.LoadApkTexture("graveyard_wood_2x") ?? ProceduralTextures.GetWoodTexture());
                    bgMat = brickBgMat; break;
                case BiomeType.Keep:
                case BiomeType.Dungeon:
                    groundMat = ProceduralTextures.MakeLitMaterial(Color.white, ProceduralTextures.LoadApkTexture("cavewalls2_2x") ?? ProceduralTextures.GetStoneFloorTexture());
                    capMat = null; bgMat = brickBgMat; break;
                case BiomeType.City:
                    groundMat = ProceduralTextures.MakeLitMaterial(Color.white, ProceduralTextures.LoadApkTexture("florennum_ground_2x") ?? ProceduralTextures.GetStoneFloorTexture());
                    capMat = ProceduralTextures.MakeLitMaterial(Color.white, ProceduralTextures.LoadApkTexture("florennum_grass_2x") ?? ProceduralTextures.GetGrassTopTexture());
                    bgMat = brickBgMat; break;
                case BiomeType.Wastelands:
                    groundMat = ProceduralTextures.MakeLitMaterial(Color.white, ProceduralTextures.LoadApkTexture("atlon_ground_2x") ?? ProceduralTextures.GetEarthRockTexture());
                    capMat = ProceduralTextures.MakeLitMaterial(Color.white, ProceduralTextures.LoadApkTexture("boards2_2x"));
                    bgMat = brickBgMat; break;
                case BiomeType.Caves:
                    groundMat = ProceduralTextures.MakeLitMaterial(Color.white, ProceduralTextures.LoadApkTexture("cavewalls_2x") ?? ProceduralTextures.GetEarthRockTexture());
                    capMat = null; bgMat = brickBgMat; break;
                case BiomeType.Ice:
                    groundMat = ProceduralTextures.MakeLitMaterial(Color.white, ProceduralTextures.LoadApkTexture("icecastle_ground_2x") ?? ProceduralTextures.GetStoneFloorTexture(), 0.45f);
                    capMat = ProceduralTextures.MakeLitMaterial(Color.white, ProceduralTextures.LoadApkTexture("snowy_ice_2x"), 0.35f);
                    bgMat = brickBgMat; break;
                case BiomeType.Volcanic:
                    groundMat = ProceduralTextures.MakeLitMaterial(Color.white, ProceduralTextures.LoadApkTexture("Lavamonster_2x") ?? ProceduralTextures.GetStoneFloorTexture());
                    capMat = ProceduralTextures.MakeLitMaterial(Color.white, ProceduralTextures.LoadApkTexture("fire_grass_2x"));
                    bgMat = brickBgMat; break;
                case BiomeType.Corrupted:
                default:
                    groundMat = ProceduralTextures.MakeLitMaterial(new Color(0.65f, 0.28f, 0.52f), ProceduralTextures.LoadApkTexture("bluebricks_2x") ?? ProceduralTextures.GetStoneFloorTexture());
                    capMat = ProceduralTextures.MakeEmissiveMaterial(new Color(0.75f, 0.12f, 0.28f), new Color(0.9f, 0.1f, 0.25f), 0.6f);
                    bgMat = brickBgMat; break;
            }
        }

        private void SpawnBossForNode(MapNode node)
        {
            if (GameState.Instance != null && !string.IsNullOrEmpty(node.BossKey) && GameState.Instance.DefeatedBosses.Contains(node.BossKey))
            {
                BuildFountain(new Vector3(0f, 0.05f, 0.8f));
                return;
            }

            if (node.Id == "chamber_mageblade")
                SpawnEnemy<CorruptorBoss>(new Vector3(5.5f, 0.05f, 0f));
            else if (node.Id == "overseers_lair")
                SpawnEnemy<OverseerBoss>(new Vector3(4.5f, 3.2f, 0f));
            else if (node.Id == "chambers_flame_boss")
            {
                var b = SpawnEnemy<OverseerBoss>(new Vector3(4.5f, 3.0f, 0f));
                b.EnemyName = "Flame Boss"; b.Level = 16; b.BossId = "flame_boss_3";
            }
            else if (node.Id == "hall_dwarven_kings")
            {
                var b = SpawnEnemy<CorruptorBoss>(new Vector3(5.0f, 0.05f, 0f));
                b.EnemyName = "Corrupted Dwarven King"; b.Level = 18; b.BossId = "dwarven_king_4";
            }
            else if (node.IsFinalBoss)
            {
                var b = SpawnEnemy<CorruptorBoss>(new Vector3(5.5f, 0.05f, 0f));
                b.EnemyName = "Master of Chaos"; b.Level = 22; b.MaxHP = 220; b.BossId = "master_of_chaos";
            }
        }

        private void SpawnEnemiesForBiome(BiomeType biome, float halfW)
        {
            if (biome == BiomeType.Grasslands)
            {
                SpawnEnemy<GrasswalkerEnemy>(new Vector3(-3f, 0.3f, 0f));
                SpawnEnemy<BushBeetleEnemy>(new Vector3(4.5f, 2.2f, 0f));
            }
            else if (biome == BiomeType.Keep || biome == BiomeType.Dungeon)
            {
                SpawnEnemy<MageEnemy>(new Vector3(3.5f, 0.1f, 0f));
                SpawnEnemy<SkeletonEnemy>(new Vector3(11.5f, 0.1f, 0f));
            }
            else if (biome == BiomeType.Ice)
            {
                SpawnEnemy<BushBeetleEnemy>(new Vector3(4.0f, 2.4f, 0f));
                SpawnEnemy<SkeletonEnemy>(new Vector3(10.0f, 0.1f, 0f));
            }
            else
            {
                SpawnEnemy<SkeletonEnemy>(new Vector3(3.0f, 0.1f, 0f));
                SpawnEnemy<MageEnemy>(new Vector3(halfW * 0.45f, 0.1f, 0f));
            }
        }

        private Vector3 SnapToGround(Vector3 probePos, float yOffset = 0f)
        {
            if (Physics.Raycast(new Vector3(probePos.x, probePos.y + 6f, 0f), Vector3.down, out var hit, 32f, ~0, QueryTriggerInteraction.Ignore))
            {
                return new Vector3(probePos.x, hit.point.y + yOffset, probePos.z);
            }
            return probePos;
        }

        private void BuildSteps(Vector3 start, Vector3 end, int count, Material groundMat, Material capMat)
        {
            for (int i = 0; i < count; i++)
            {
                float t = (i + 0.5f) / count;
                Vector3 p = Vector3.Lerp(start, end, t);
                BuildPlatform(p, new Vector3(2.4f, 0.65f, 3.2f), groundMat, capMat);
            }
        }

        private void BuildPlatform(Vector3 center, Vector3 size, Material mainMat, Material capMat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Platform";
            go.transform.SetParent(zoneRoot, false);
            go.transform.position = center;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().material = mainMat;

            if (capMat != null)
            {
                var cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(cap.GetComponent<Collider>());
                cap.transform.SetParent(go.transform, false);
                cap.transform.localPosition = new Vector3(0f, 0.46f, 0f);
                cap.transform.localScale = new Vector3(1.03f, Mathf.Clamp(0.42f / size.y, 0.12f, 0.32f), 1.04f);
                cap.GetComponent<Renderer>().material = capMat;
            }
        }

        private void BuildRiftPlatform(Vector3 center, Vector3 size)
        {
            var rp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rp.name = "RiftPlatform";
            rp.transform.SetParent(zoneRoot, false);
            rp.transform.position = center;
            rp.transform.localScale = size;
            rp.GetComponent<Renderer>().material = ProceduralTextures.MakeEmissiveMaterial(new Color(0.95f, 0.16f, 0.24f), new Color(1f, 0.12f, 0.18f), 1.8f);
            rp.AddComponent<RiftPlatform>();
        }

        private void BuildBiomeBackdropQuad(BiomeType biome)
        {
            string texName = biome switch
            {
                BiomeType.Grasslands => "grasslandsbackground_day_2x",
                BiomeType.Village => "grasslandsbackground_day_2x",
                BiomeType.Keep => "woodkeep_bg_2x",
                BiomeType.Evernight => "forest_background_2x",
                BiomeType.Graveyard => "graveyardback_2x",
                BiomeType.City => "florennum_night_bg_2x",
                BiomeType.Dungeon => "cavesbackground2_2x",
                BiomeType.Wastelands => "wasteland_bg_2x",
                BiomeType.Caves => "cavesbackground2_2x",
                BiomeType.Ice => "atlon_2x",
                BiomeType.Volcanic => "cavesbackground2_2x",
                BiomeType.Corrupted => "graveyardback_2x",
                _ => "grasslandsbackground_day_2x"
            };

            var tex = ProceduralTextures.LoadApkTexture(texName);
            var bg = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(bg.GetComponent<Collider>());
            bg.name = "ApkBackdrop_" + texName;
            bg.transform.SetParent(zoneRoot, false);
            bg.transform.position = new Vector3(0f, 5.0f, 12.0f);
            bg.transform.localScale = new Vector3(88f, 36f, 1f);

            var mat = tex != null
                ? ProceduralTextures.MakeLitMaterial(Color.white, tex, 0.0f)
                : ProceduralTextures.MakeLitMaterial(new Color(0.14f, 0.14f, 0.18f));
            if (tex != null)
            {
                tex.wrapMode = TextureWrapMode.Clamp;
                mat.EnableKeyword("_EMISSION");
                mat.SetTexture("_EmissionMap", tex);
                mat.SetColor("_EmissionColor", Color.white * 0.65f);
            }
            bg.GetComponent<Renderer>().material = mat;
        }

        private void BuildSkySilhouettes(BiomeType biome)
        {
            // Render the authentic Swordigo APK painted sky & mountain backdrop!
            BuildBiomeBackdropQuad(biome);
        }

        private void BuildFountain(Vector3 pos)
        {
            var go = new GameObject("HealingFountain");
            go.transform.SetParent(zoneRoot, false);
            go.transform.position = pos;
            var pod = ExactApkSceneLoader.InstantiatePodModel("fountain", go.transform);
            if (pod == null)
            {
                var baseCyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(baseCyl.GetComponent<Collider>());
                baseCyl.transform.SetParent(go.transform, false);
                baseCyl.transform.localPosition = Vector3.up * 0.4f;
                baseCyl.transform.localScale = new Vector3(1.5f, 0.45f, 1.5f);
                baseCyl.GetComponent<Renderer>().material = stoneMat;
            }
            var col = go.AddComponent<BoxCollider>();
            col.center = Vector3.up * 0.7f; col.size = new Vector3(2.2f, 2.0f, 2.0f); col.isTrigger = true;
            go.AddComponent<HealingFountain>();
        }

        private void BuildSignpost(Vector3 pos, string msg)
        {
            var go = new GameObject("Signpost");
            go.transform.SetParent(zoneRoot, false);
            go.transform.position = pos;
            var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(post.GetComponent<Collider>());
            post.transform.SetParent(go.transform, false);
            post.transform.localPosition = Vector3.up * 0.65f;
            post.transform.localScale = new Vector3(0.22f, 1.3f, 0.22f);
            post.GetComponent<Renderer>().material = woodMat;
            var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(board.GetComponent<Collider>());
            board.transform.SetParent(go.transform, false);
            board.transform.localPosition = Vector3.up * 1.15f;
            board.transform.localScale = new Vector3(1.5f, 0.65f, 0.16f);
            var signTex = ProceduralTextures.LoadApkTexture("signpost_2x");
            board.GetComponent<Renderer>().material = signTex != null ? ProceduralTextures.MakeLitMaterial(Color.white, signTex, 0.1f) : woodMat;
            var col = go.AddComponent<BoxCollider>();
            col.center = Vector3.up * 0.9f; col.size = new Vector3(1.6f, 1.6f, 1.2f); col.isTrigger = true;
            go.AddComponent<Signpost>().Message = msg;
        }

        private void BuildPot(Vector3 pos)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "BreakablePot";
            go.transform.SetParent(zoneRoot, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(0.72f, 0.45f, 0.72f);
            var potTex = ProceduralTextures.LoadApkTexture("pottery2_2x");
            go.GetComponent<Renderer>().material = potTex != null ? ProceduralTextures.MakeLitMaterial(Color.white, potTex, 0.15f) : ProceduralTextures.MakeLitMaterial(new Color(0.58f, 0.36f, 0.20f), null, 0.12f);
            go.AddComponent<BreakableProp>();
        }

        private void BuildChest(Vector3 pos, string id, int shards, int swordTier, TrinketType trinket)
        {
            var go = new GameObject("Chest_" + id);
            go.transform.SetParent(zoneRoot, false);
            go.transform.position = pos;
            var lid = new GameObject("Lid").transform;
            lid.SetParent(go.transform, false);
            lid.localPosition = new Vector3(0f, 0.8f, 0.45f);

            var pod = ExactApkSceneLoader.InstantiatePodModel("chest", go.transform);
            if (pod == null)
            {
                var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(body.GetComponent<Collider>());
                body.transform.SetParent(go.transform, false);
                body.transform.localPosition = Vector3.up * 0.4f;
                body.transform.localScale = new Vector3(1.25f, 0.8f, 0.9f);
                var chestTex = ProceduralTextures.LoadApkTexture("chest_2x");
                body.GetComponent<Renderer>().material = chestTex != null ? ProceduralTextures.MakeLitMaterial(Color.white, chestTex, 0.25f) : woodMat;
                var lidMesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(lidMesh.GetComponent<Collider>());
                lidMesh.transform.SetParent(lid, false);
                lidMesh.transform.localPosition = new Vector3(0f, 0.14f, -0.45f);
                lidMesh.transform.localScale = new Vector3(1.28f, 0.32f, 0.94f);
                lidMesh.GetComponent<Renderer>().material = ProceduralTextures.MakeLitMaterial(new Color(0.92f, 0.72f, 0.18f), null, 0.45f);
            }
            var col = go.AddComponent<BoxCollider>();
            col.center = Vector3.up * 0.55f; col.size = new Vector3(1.5f, 1.3f, 1.2f); col.isTrigger = true;
            var chest = go.AddComponent<TreasureChest>();
            chest.ChestId = id; chest.ShardReward = shards; chest.SwordRewardTier = swordTier; chest.TrinketReward = trinket;
            chest.InitLid(lid);
        }

        private void BuildPortal(Vector3 pos, string nodeId)
        {
            Vector3 ground = SnapToGround(pos, 0f);
            var go = new GameObject("Portal_" + nodeId);
            go.transform.SetParent(zoneRoot, false);
            go.transform.position = ground + Vector3.up * 1.15f;
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(ring.GetComponent<Collider>());
            ring.transform.SetParent(go.transform, false);
            ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ring.transform.localScale = new Vector3(1.5f, 0.08f, 1.5f);
            ring.GetComponent<Renderer>().material = ProceduralTextures.MakeEmissiveMaterial(new Color(0.20f, 0.68f, 1f), new Color(0.30f, 0.82f, 1f), 1.4f);
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(1.8f, 2.4f, 1.5f); col.isTrigger = true;
            var p = go.AddComponent<FastTravelPortal>();
            p.NodeId = nodeId;
            p.SetRing(ring.transform);
        }

        private void BuildDoor(Vector3 pos, string targetNodeId, int targetSubRoom, Vector3 spawn, string label)
        {
            var go = new GameObject("Door_" + targetNodeId);
            go.transform.SetParent(zoneRoot, false);
            go.transform.position = pos + Vector3.up * 1.35f;

            var arch = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(arch.GetComponent<Collider>());
            arch.transform.SetParent(go.transform, false);
            arch.transform.localScale = new Vector3(1.25f, 2.1f, 0.22f);
            var doorTex = ProceduralTextures.LoadApkTexture("housewood_door_2x");
            arch.GetComponent<Renderer>().material = doorTex != null
                ? ProceduralTextures.MakeLitMaterial(new Color(0.85f, 0.78f, 0.68f), doorTex, 0.15f)
                : ProceduralTextures.MakeLitMaterial(new Color(0.45f, 0.28f, 0.14f), ProceduralTextures.GetWoodTexture(), 0.15f);

            // Floating world label showing where the door leads!
            var lblGo = new GameObject("DoorLabel");
            lblGo.transform.SetParent(go.transform, false);
            lblGo.transform.localPosition = new Vector3(0f, 2.15f, -0.5f);
            var tm = lblGo.AddComponent<TextMesh>();
            tm.text = label;
            tm.fontSize = 36;
            tm.characterSize = 0.11f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(1f, 0.94f, 0.65f);

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(2.2f, 2.9f, 2.0f); col.isTrigger = true;
            var door = go.AddComponent<ZoneDoor>();
            door.TargetNodeId = targetNodeId;
            door.TargetSubRoom = targetSubRoom;
            door.SpawnPosition = spawn;
            door.Label = label;
        }

        public void BindStoryNpc(NPCInteractable npc, string storyKey)
        {
            if (npc == null || string.IsNullOrEmpty(storyKey)) return;
            switch (storyKey)
            {
                case "villager":
                    npc.OnInteractOverride = () =>
                    {
                        var gr = GrimoireSystem.Instance;
                        if (gr != null && !gr.HasBrassSword)
                        {
                            gr.HasBrassSword = true;
                            gr.ShowDialogue("Cairnwood Villager",
                                "Good, you're awake! Your Master hurried into the woods hours ago with his satchel and hasn't come back. Go look for him—and take this Brass Sword!",
                                new Color(0.35f, 0.78f, 0.38f));
                        }
                        else
                        {
                            gr?.ShowDialogue("Cairnwood Villager", "Head into Cairnwood Woods (town_woods1 → town_woods_end) to save your Master!", new Color(0.35f, 0.78f, 0.38f));
                        }
                    };
                    break;
                case "wounded_master":
                    npc.OnInteractOverride = () =>
                    {
                        var gr = GrimoireSystem.Instance;
                        if (gr == null) return;
                        gr.BestowGrimoire();
                        gr.ShowDialogue("Master (Final Words)",
                            "Stay back... the Corruptor overwhelmed me. Take my Grimoire and silver-nibbed Runic Pen. A symbol shapes the force, and a closed ring gives it life. Draw a Projection Sigil now!",
                            new Color(0.45f, 0.85f, 1f),
                            () =>
                            {
                                SpawnEnemy<CorruptorBoss>(npc.transform.position + new Vector3(5.5f, 0.05f, 0f));
                                gr.OpenCanvas(SigilType.Projection, false);
                            });
                    };
                    break;
                case "rupture_tablet":
                    npc.OnInteractOverride = () =>
                    {
                        var gr = GrimoireSystem.Instance;
                        if (gr == null) return;
                        gr.UnlockSigil(SigilType.Rupture);
                        gr.ShowDialogue("Master (Spirit)", "Copy the Rupture Sigil from this tablet to shatter cracked barriers!", new Color(0.32f, 0.68f, 1f), () => gr.OpenCanvas(SigilType.Rupture, false));
                    };
                    break;
                case "forge_pillar":
                    npc.OnInteractOverride = () =>
                    {
                        var gr = GrimoireSystem.Instance;
                        if (gr == null) return;
                        gr.UnlockSigil(SigilType.Tether);
                        gr.ShowDialogue("Master (Spirit)", "Study the Tether Sigil etched on this forge pillar—draw a binding-chain spell to cross chasms or pull beasts!", new Color(0.85f, 0.38f, 1f), () => gr.OpenCanvas(SigilType.Tether, false));
                    };
                    break;
                case "rift_trial":
                    npc.OnInteractOverride = () =>
                    {
                        var gr = GrimoireSystem.Instance;
                        if (gr == null) return;
                        gr.UnlockSigil(SigilType.Rift);
                        gr.ShowDialogue("Master (Spirit)", "Leave the outer ring UNCLOSED to tear open the Broken / Rift Circle!", new Color(1f, 0.28f, 0.28f), () => gr.OpenCanvas(SigilType.Rift, false));
                    };
                    break;
                case "reforge_altar":
                    npc.OnInteractOverride = () =>
                    {
                        var gr = GrimoireSystem.Instance;
                        if (gr == null) return;
                        if (GameState.Instance != null && GameState.Instance.MagebladeShards >= 4)
                            gr.ShowDialogue("Master (Spirit)", "Draw the Master Seal around all 4 shards to reforge The Mageblade!", new Color(1f, 0.85f, 0.25f), () => gr.OpenCanvas(SigilType.MasterSeal, true));
                        else
                            gr.ShowDialogue("Reforging Altar", $"Requires 4 Mageblade Shards ({GameState.Instance?.MagebladeShards ?? 0}/4).", new Color(1f, 0.72f, 0.25f));
                    };
                    break;
            }
        }

        private NPCInteractable BuildNPC(Vector3 pos, string npcName, string dialogue, bool isShop, bool grantsShadow, Color robeCol)
        {
            var go = new GameObject("NPC_" + npcName);
            go.transform.SetParent(zoneRoot, false);
            go.transform.position = pos;

            // Use real Swordigo NPC 3D mesh with exact NPC materials!
            string nLow = npcName.ToLowerInvariant();
            string podModel = nLow.Contains("master") ? "npc_oldman1" :
                              nLow.Contains("elder") ? "npc_elder" :
                              nLow.Contains("healer") ? "npc_healer" :
                              nLow.Contains("king") ? "npc_king" :
                              (nLow.Contains("axe") || nLow.Contains("dwarf")) ? "npc_dwarf1" :
                              isShop || nLow.Contains("shop") ? "npc_shopkeeper" : "npc_male1";
            var realNpc = ExactApkSceneLoader.InstantiatePodModel(podModel, go.transform);
            if (realNpc != null)
            {
                realNpc.transform.localPosition = Vector3.zero;
                realNpc.transform.localRotation = Quaternion.Euler(0f, -25f, 0f);
            }
            else
            {
                var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(body.GetComponent<Collider>());
                body.transform.SetParent(go.transform, false);
                body.transform.localPosition = Vector3.up * 0.75f;
                body.transform.localScale = new Vector3(0.65f, 1.35f, 0.55f);
                body.GetComponent<Renderer>().material = ProceduralTextures.MakeEmissiveMaterial(robeCol, robeCol, 0.45f);
                var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(head.GetComponent<Collider>());
                head.transform.SetParent(go.transform, false);
                head.transform.localPosition = Vector3.up * 1.65f;
                head.transform.localScale = Vector3.one * 0.5f;
                head.GetComponent<Renderer>().material = ProceduralTextures.MakeLitMaterial(new Color(0.95f, 0.82f, 0.68f));
            }

            // Floating NPC name tag
            var lbl = new GameObject("NpcLabel");
            lbl.transform.SetParent(go.transform, false);
            lbl.transform.localPosition = new Vector3(0f, 2.25f, 0f);
            var tm = lbl.AddComponent<TextMesh>();
            tm.text = npcName;
            tm.fontSize = 30;
            tm.characterSize = 0.08f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.color = new Color(1f, 0.96f, 0.72f);

            var col = go.AddComponent<BoxCollider>();
            col.center = Vector3.up * 0.9f; col.size = new Vector3(1.8f, 2.0f, 1.8f); col.isTrigger = true;
            var npc = go.AddComponent<NPCInteractable>();
            npc.NPCName = npcName; npc.Dialogue = dialogue; npc.IsShopkeeper = isShop; npc.GrantsShadowTrinket = grantsShadow;
            return npc;
        }

        private void BuildCrackedBarrier(Vector3 pos)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "CrackedBarrier";
            go.transform.SetParent(zoneRoot, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(1.1f, 3.2f, 3.2f);
            go.GetComponent<Renderer>().material = ProceduralTextures.MakeLitMaterial(new Color(0.62f, 0.36f, 0.16f), ProceduralTextures.GetEarthRockTexture());
            go.AddComponent<CrackedBarrier>();
        }

        private void BuildGrappleBlob(Vector3 pos)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "GrappleBlob";
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(zoneRoot, false);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.95f;
            go.GetComponent<Renderer>().material = ProceduralTextures.MakeEmissiveMaterial(new Color(0.76f, 0.22f, 1f), new Color(0.92f, 0.28f, 1f), 2.5f);
            go.AddComponent<GrappleBlob>();
        }

        private T SpawnEnemy<T>(Vector3 pos) where T : EnemyBase
        {
            var go = new GameObject(typeof(T).Name);
            go.transform.SetParent(zoneRoot, false);
            go.transform.position = pos;
            return go.AddComponent<T>();
        }
    }
}
