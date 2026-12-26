using UnityEngine;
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

        public void LoadNode(string nodeId, Vector3 spawnPos, int subRoom = 0)
        {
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
                BuildNPC(new Vector3(-2.5f, 0.05f, 0.8f), "Shopkeeper", "Browse Swords, Armor & Fire Trinket!", true, false, new Color(0.88f, 0.56f, 0.18f));
                BuildNPC(new Vector3(2.0f, 0.05f, 0.8f), node.Id == "cairnwood_village" ? "The Elder" : "Town Elder", node.Landmark, false, node.Id == "cairnwood_village", new Color(0.42f, 0.72f, 1f));
            }
            else if (node.Id == "cairnwood_forest_w")
            {
                BuildNPC(new Vector3(0f, 0.05f, 0.8f), "Master (Spirit)", "Take Magic Bolt! Beware the returning Corruptors.", false, true, new Color(0.55f, 0.85f, 1f));
            }
            else if (node.Id == "hall_of_trials")
            {
                BuildNPC(new Vector3(0f, 0.05f, 0.8f), "Master (Spirit)", "Use Dimension Rift [4] to see the hidden Realm of the Corruptors!", false, false, new Color(1f, 0.35f, 0.35f));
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
                case BiomeType.Graveyard:
                    groundMat = ProceduralTextures.MakeLitMaterial(new Color(0.28f, 0.24f, 0.30f), ProceduralTextures.GetEarthRockTexture());
                    capMat = ProceduralTextures.MakeLitMaterial(new Color(0.14f, 0.42f, 0.18f), ProceduralTextures.GetGrassTopTexture());
                    bgMat = ProceduralTextures.MakeLitMaterial(new Color(0.10f, 0.12f, 0.18f), ProceduralTextures.GetDungeonBrickTexture(), 0.05f, 0f, new Vector2(12f, 5f));
                    break;
                case BiomeType.Keep:
                case BiomeType.Dungeon:
                    groundMat = stoneMat; capMat = null; bgMat = brickBgMat; break;
                case BiomeType.City:
                    groundMat = ProceduralTextures.MakeLitMaterial(new Color(0.72f, 0.70f, 0.65f), ProceduralTextures.GetStoneFloorTexture());
                    capMat = null; bgMat = brickBgMat; break;
                case BiomeType.Wastelands:
                    groundMat = ProceduralTextures.MakeLitMaterial(new Color(0.58f, 0.38f, 0.22f), ProceduralTextures.GetEarthRockTexture());
                    capMat = ProceduralTextures.MakeLitMaterial(new Color(0.46f, 0.34f, 0.16f));
                    bgMat = brickBgMat; break;
                case BiomeType.Caves:
                    groundMat = ProceduralTextures.MakeLitMaterial(new Color(0.32f, 0.30f, 0.34f), ProceduralTextures.GetEarthRockTexture());
                    capMat = null;
                    bgMat = ProceduralTextures.MakeLitMaterial(new Color(0.14f, 0.13f, 0.16f), ProceduralTextures.GetDungeonBrickTexture(), 0.05f, 0f, new Vector2(14f, 6f));
                    break;
                case BiomeType.Ice:
                    groundMat = ProceduralTextures.MakeLitMaterial(new Color(0.55f, 0.78f, 0.94f), ProceduralTextures.GetStoneFloorTexture(), 0.45f);
                    capMat = ProceduralTextures.MakeLitMaterial(new Color(0.95f, 0.98f, 1f), null, 0.3f);
                    bgMat = brickBgMat; break;
                case BiomeType.Volcanic:
                    groundMat = ProceduralTextures.MakeLitMaterial(new Color(0.26f, 0.16f, 0.14f), ProceduralTextures.GetStoneFloorTexture());
                    capMat = ProceduralTextures.MakeEmissiveMaterial(new Color(0.95f, 0.32f, 0.08f), new Color(1f, 0.28f, 0.05f), 0.7f);
                    bgMat = ProceduralTextures.MakeLitMaterial(new Color(0.28f, 0.10f, 0.06f), ProceduralTextures.GetDungeonBrickTexture(), 0.05f, 0f, new Vector2(12f, 5f));
                    break;
                case BiomeType.Corrupted:
                default:
                    groundMat = ProceduralTextures.MakeLitMaterial(new Color(0.26f, 0.12f, 0.26f), ProceduralTextures.GetStoneFloorTexture());
                    capMat = ProceduralTextures.MakeEmissiveMaterial(new Color(0.75f, 0.12f, 0.28f), new Color(0.9f, 0.1f, 0.25f), 0.6f);
                    bgMat = ProceduralTextures.MakeLitMaterial(new Color(0.18f, 0.06f, 0.14f), ProceduralTextures.GetDungeonBrickTexture(), 0.05f, 0f, new Vector2(12f, 5f));
                    break;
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

        private void BuildSkySilhouettes(BiomeType biome)
        {
            Color hillCol = biome == BiomeType.Ice ? new Color(0.68f, 0.84f, 0.95f) :
                            biome == BiomeType.Wastelands ? new Color(0.38f, 0.24f, 0.14f) :
                            new Color(0.06f, 0.48f, 0.08f);
            var hillMat = ProceduralTextures.MakeLitMaterial(hillCol, null, 0.05f);
            var peakMat = ProceduralTextures.MakeLitMaterial(new Color(0.96f, 0.98f, 1f), null, 0.05f);
            for (int i = -24; i <= 28; i += 14)
            {
                var hill = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(hill.GetComponent<Collider>());
                hill.transform.SetParent(zoneRoot, false);
                hill.transform.position = new Vector3(i, -4f, 16f);
                hill.transform.localScale = new Vector3(16f, 18f, 6f);
                hill.GetComponent<Renderer>().material = hillMat;
            }
            for (int i = -12; i <= 18; i += 15)
            {
                var mnt = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(mnt.GetComponent<Collider>());
                mnt.transform.SetParent(zoneRoot, false);
                mnt.transform.position = new Vector3(i, 2.5f, 22f);
                mnt.transform.localScale = new Vector3(10f, 10f, 3f);
                mnt.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                mnt.GetComponent<Renderer>().material = peakMat;
            }
        }

        private void BuildFountain(Vector3 pos)
        {
            var go = new GameObject("HealingFountain");
            go.transform.SetParent(zoneRoot, false);
            go.transform.position = pos;
            var baseCyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(baseCyl.GetComponent<Collider>());
            baseCyl.transform.SetParent(go.transform, false);
            baseCyl.transform.localPosition = Vector3.up * 0.4f;
            baseCyl.transform.localScale = new Vector3(1.5f, 0.45f, 1.5f);
            baseCyl.GetComponent<Renderer>().material = stoneMat;
            var water = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(water.GetComponent<Collider>());
            water.transform.SetParent(go.transform, false);
            water.transform.localPosition = Vector3.up * 0.85f;
            water.transform.localScale = new Vector3(1.25f, 0.08f, 1.25f);
            water.GetComponent<Renderer>().material = ProceduralTextures.MakeEmissiveMaterial(new Color(0.2f, 0.7f, 1f), new Color(0.25f, 0.82f, 1f), 1.8f);
            var col = go.AddComponent<BoxCollider>();
            col.center = Vector3.up * 0.7f; col.size = new Vector3(1.8f, 1.5f, 1.8f); col.isTrigger = true;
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
            board.GetComponent<Renderer>().material = woodMat;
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
            go.GetComponent<Renderer>().material = ProceduralTextures.MakeLitMaterial(new Color(0.58f, 0.36f, 0.20f), null, 0.12f);
            go.AddComponent<BreakableProp>();
        }

        private void BuildChest(Vector3 pos, string id, int shards, int swordTier, TrinketType trinket)
        {
            var go = new GameObject("Chest_" + id);
            go.transform.SetParent(zoneRoot, false);
            go.transform.position = pos;
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(go.transform, false);
            body.transform.localPosition = Vector3.up * 0.4f;
            body.transform.localScale = new Vector3(1.25f, 0.8f, 0.9f);
            body.GetComponent<Renderer>().material = woodMat;
            var lid = new GameObject("Lid").transform;
            lid.SetParent(go.transform, false);
            lid.localPosition = new Vector3(0f, 0.8f, 0.45f);
            var lidMesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(lidMesh.GetComponent<Collider>());
            lidMesh.transform.SetParent(lid, false);
            lidMesh.transform.localPosition = new Vector3(0f, 0.14f, -0.45f);
            lidMesh.transform.localScale = new Vector3(1.28f, 0.32f, 0.94f);
            lidMesh.GetComponent<Renderer>().material = ProceduralTextures.MakeLitMaterial(new Color(0.92f, 0.72f, 0.18f), null, 0.45f);
            var col = go.AddComponent<BoxCollider>();
            col.center = Vector3.up * 0.55f; col.size = new Vector3(1.4f, 1.1f, 1.2f); col.isTrigger = true;
            var chest = go.AddComponent<TreasureChest>();
            chest.ChestId = id; chest.ShardReward = shards; chest.SwordRewardTier = swordTier; chest.TrinketReward = trinket;
            chest.InitLid(lid);
        }

        private void BuildPortal(Vector3 pos, string nodeId)
        {
            var go = new GameObject("Portal_" + nodeId);
            go.transform.SetParent(zoneRoot, false);
            go.transform.position = pos + Vector3.up * 1.4f;
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(ring.GetComponent<Collider>());
            ring.transform.SetParent(go.transform, false);
            ring.transform.localScale = new Vector3(1.6f, 2.2f, 0.2f);
            ring.GetComponent<Renderer>().material = ProceduralTextures.MakeEmissiveMaterial(new Color(0.28f, 0.78f, 1f), new Color(0.35f, 0.88f, 1f), 2.5f);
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
            arch.transform.localScale = new Vector3(1.8f, 2.7f, 0.6f);
            arch.GetComponent<Renderer>().material = ProceduralTextures.MakeEmissiveMaterial(new Color(0.18f, 0.14f, 0.22f), new Color(0.95f, 0.82f, 0.35f), 0.75f);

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

        private void BuildNPC(Vector3 pos, string npcName, string dialogue, bool isShop, bool grantsShadow, Color robeCol)
        {
            var go = new GameObject("NPC_" + npcName);
            go.transform.SetParent(zoneRoot, false);
            go.transform.position = pos;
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
            var col = go.AddComponent<BoxCollider>();
            col.center = Vector3.up * 0.9f; col.size = new Vector3(1.8f, 2.0f, 1.8f); col.isTrigger = true;
            var npc = go.AddComponent<NPCInteractable>();
            npc.NPCName = npcName; npc.Dialogue = dialogue; npc.IsShopkeeper = isShop; npc.GrantsShadowTrinket = grantsShadow;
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
