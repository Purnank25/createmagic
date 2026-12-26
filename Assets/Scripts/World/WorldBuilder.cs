using UnityEngine;
using Swordigo.Core;
using Swordigo.Enemies;
using Swordigo.Player;

namespace Swordigo.World
{
    /// <summary>
    /// Builds all 4 interconnected Swordigo zones procedurally with exact
    /// visual fidelity to the reference screenshots:
    ///   0: Cairnwood Village & Forest (lush green hills, royal blue sky, mountains, fountain, Bush Beetle)
    ///   1: Forgotten Keep Cellar (dark brick wall, ladders, Mage, Skeleton, Cracked Barrier, Grapple Blob, Rift Bridge)
    ///   2: Chamber of The Mageblade (Boss 1: Dual-Bladed Corruptor)
    ///   3: Florennum / Overseer's Lair (Boss 2: The Overseer)
    /// </summary>
    public class WorldBuilder : MonoBehaviour
    {
        public static WorldBuilder Instance { get; private set; }
        private Transform zoneRoot;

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

        public void LoadZone(ZoneId zone, Vector3 spawnPos)
        {
            if (zoneRoot != null) Destroy(zoneRoot.gameObject);
            zoneRoot = new GameObject("Zone_" + zone).transform;

            if (GameState.Instance != null)
            {
                GameState.Instance.CurrentZone = zone;
                GameState.Instance.DiscoveredZones.Add(zone);
                GameState.Instance.SetDimensionRift(false);
            }

            CameraController.Instance?.SetZoneMood(zone);

            switch (zone)
            {
                case ZoneId.Cairnwood: BuildCairnwood(); break;
                case ZoneId.ForgottenKeepCellar: BuildForgottenKeep(); break;
                case ZoneId.ChamberOfMageblade: BuildChamberOfMageblade(); break;
                case ZoneId.FlorennumOverseerLair: BuildOverseerLair(); break;
            }

            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.TeleportTo(spawnPos);
            }

            var info = SwordigoDatabase.GetZone(zone);
            GameState.Instance?.Toast($"Entered {info.DisplayName}");
        }

        private void BuildCairnwood()
        {
            // Vibrant sky-backdrop mountains & clouds matching screenshot 1!
            BuildSkyMountainsAndClouds();

            // Main terrain platforms (mossy brown rock + thick bright green grass cap)
            BuildGrassPlatform(new Vector3(-14f, -2.5f, 0f), new Vector3(14f, 5f, 4f));
            BuildGrassPlatform(new Vector3(4f, -2.0f, 0f), new Vector3(24f, 4.6f, 4f));
            BuildGrassPlatform(new Vector3(24f, -1.5f, 0f), new Vector3(18f, 5f, 4f));

            // Iconic floating & upper ledges matching screenshot 1!
            BuildGrassPlatform(new Vector3(-4.5f, 3.2f, 0f), new Vector3(12f, 1.4f, 3.6f));
            BuildGrassPlatform(new Vector3(4.5f, 5.2f, 0f), new Vector3(4.2f, 1.1f, 3.0f));
            BuildGrassPlatform(new Vector3(11.5f, 6.2f, 0f), new Vector3(9.0f, 1.1f, 3.2f));

            // Decorative trees & wooden signpost
            BuildTree(new Vector3(-9.2f, 3.9f, -1.2f));
            BuildTree(new Vector3(-15.5f, 0f, -1.6f));
            BuildTree(new Vector3(26.0f, 1.0f, -1.6f));
            BuildSignpost(new Vector3(15.2f, 0.8f, 1.2f), "East → Forgotten Keep Cellar");

            // Healing Fountain on the upper left ledge (exact match to screenshot 1!)
            BuildFountain(new Vector3(-3.8f, 3.9f, 0.4f));

            // Treasure Chest on top-right floating ledge!
            BuildChest(new Vector3(11.2f, 6.75f, 0f), "cairnwood_upper", 30, 0, TrinketType.None);

            // Fast-Travel Portal at Cairnwood start
            BuildPortal(new Vector3(-12.2f, 0.1f, 1.2f), ZoneId.Cairnwood);

            // Breakable pots & grass tufts
            BuildPot(new Vector3(-6.0f, 0.55f, 0f));
            BuildPot(new Vector3(17.5f, 0.8f, 0f));
            BuildPot(new Vector3(18.6f, 0.8f, 0f));

            // NPCs: Master Spirit (gives Shadow Trinket lore) & Shopkeeper
            BuildNPC(new Vector3(-10.0f, 0.05f, 0.8f), "Master (Spirit)", "Deflect fireballs with your sword! Take this Trinket of Shadow.", false, true, new Color(0.55f, 0.85f, 1f));
            BuildNPC(new Vector3(-14.8f, 0.05f, 0.8f), "Shopkeeper", "Buy Swords, Armor & Fire Trinket!", true, false, new Color(0.88f, 0.56f, 0.18f));

            // Iconic Enemies: Bush Beetle (Lv 2) & Grasswalkers!
            SpawnEnemy<GrasswalkerEnemy>(new Vector3(-2.5f, 0.35f, 0f));
            SpawnEnemy<BushBeetleEnemy>(new Vector3(4.2f, 2.2f, 0f));
            SpawnEnemy<GrasswalkerEnemy>(new Vector3(13.0f, 0.35f, 0f));
            SpawnEnemy<BushBeetleEnemy>(new Vector3(21.5f, 2.6f, 0f));

            // Zone Door to Forgotten Keep Cellar
            BuildDoor(new Vector3(29.0f, 1.0f, 0.2f), ZoneId.ForgottenKeepCellar, new Vector3(-14f, 1.2f, 0f), "Forgotten Keep Cellar");

            // Side Door shortcut directly to Overseer's Lair on high right? Let's put a second door past the cellar or right here for easy testing!
            BuildDoor(new Vector3(13.8f, 6.75f, 0.2f), ZoneId.FlorennumOverseerLair, new Vector3(-11f, 1.2f, 0f), "Overseer's Lair");
        }

        private void BuildForgottenKeep()
        {
            // Dark brown brick dungeon background wall matching screenshot 2!
            var bg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(bg.GetComponent<Collider>());
            bg.name = "DungeonBackWall";
            bg.transform.SetParent(zoneRoot, false);
            bg.transform.position = new Vector3(6f, 4f, 4.2f);
            bg.transform.localScale = new Vector3(66f, 26f, 0.5f);
            bg.GetComponent<Renderer>().material = brickBgMat;

            // Background wooden racks/ladders matching screenshot 2!
            for (int i = -12; i <= 24; i += 9)
            {
                BuildDungeonRack(new Vector3(i, 1.8f, 2.8f));
            }

            // Main dungeon floor & platforms
            BuildStonePlatform(new Vector3(-6f, -1.6f, 0f), new Vector3(26f, 3.2f, 4f));
            BuildStonePlatform(new Vector3(16f, -1.6f, 0f), new Vector3(16f, 3.2f, 4f));
            BuildStonePlatform(new Vector3(31f, -1.6f, 0f), new Vector3(16f, 3.2f, 4f));

            // Ceiling beam overhang
            BuildStonePlatform(new Vector3(8f, 8.6f, 0f), new Vector3(22f, 2.2f, 4f));

            // Pots & props
            BuildPot(new Vector3(-1.5f, 0.5f, 0f));
            BuildPot(new Vector3(-0.6f, 0.5f, 0f));
            BuildPot(new Vector3(18.0f, 0.5f, 0f));

            // Portal & Door back to Cairnwood
            BuildPortal(new Vector3(-15.5f, 0.1f, 1.2f), ZoneId.ForgottenKeepCellar);
            BuildDoor(new Vector3(-17.5f, 0f, 0.2f), ZoneId.Cairnwood, new Vector3(26.5f, 1.6f, 0f), "Cairnwood Forest");

            // Iconic Hooded Green-and-Gold MAGE (Lv 10) firing glowing red fireballs!
            SpawnEnemy<MageEnemy>(new Vector3(3.5f, 0.1f, 0f));
            SpawnEnemy<SkeletonEnemy>(new Vector3(12.5f, 0.1f, 0f));
            SpawnEnemy<MageEnemy>(new Vector3(25.5f, 0.1f, 0f));

            // Cracked Barrier puzzle (destroy with Magic Bomb [2] + [K]!)
            BuildCrackedBarrier(new Vector3(21.5f, 1.6f, 0f));
            BuildSignpost(new Vector3(19.2f, 0.1f, 1.2f), "Cracked Wall → Use Magic Bomb [2]");

            // Purple Grapple Blob (Dragon's Grasp [3] + [K]!)
            BuildGrappleBlob(new Vector3(9.5f, 5.2f, 0f));

            // Hidden Dimension Rift bridge (toggle [4] + [K]!) leading to Trinket of Ice secret chest!
            BuildRiftPlatform(new Vector3(10.5f, 4.0f, 0f), new Vector3(5.5f, 0.6f, 2.6f));
            BuildRiftPlatform(new Vector3(16.5f, 5.2f, 0f), new Vector3(5.0f, 0.6f, 2.6f));
            BuildChest(new Vector3(17.5f, 5.5f, 0f), "keep_ice_trinket", 45, 0, TrinketType.Ice);

            // Wall Switch + Locked Gate
            var gate = BuildStonePlatform(new Vector3(34.5f, 2.0f, 0f), new Vector3(0.9f, 4.2f, 3.2f));
            gate.GetComponent<Renderer>().material = ProceduralTextures.MakeLitMaterial(new Color(0.28f, 0.28f, 0.34f));
            BuildWallSwitch(new Vector3(31.8f, 1.8f, 1.2f), "keep_gate_1", gate);

            // Door to Boss 1: Chamber of The Mageblade
            BuildDoor(new Vector3(36.8f, 0f, 0.2f), ZoneId.ChamberOfMageblade, new Vector3(-11f, 1.2f, 0f), "Chamber of The Mageblade");
        }

        private void BuildChamberOfMageblade()
        {
            var bg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(bg.GetComponent<Collider>());
            bg.transform.SetParent(zoneRoot, false);
            bg.transform.position = new Vector3(0f, 5f, 4.5f);
            bg.transform.localScale = new Vector3(44f, 22f, 0.5f);
            bg.GetComponent<Renderer>().material = ProceduralTextures.MakeLitMaterial(new Color(0.22f, 0.14f, 0.18f), ProceduralTextures.GetDungeonBrickTexture(), 0.08f, 0f, new Vector2(8f, 4f));

            BuildStonePlatform(new Vector3(0f, -1.6f, 0f), new Vector3(32f, 3.2f, 4.2f));
            BuildStonePlatform(new Vector3(-7.5f, 2.6f, 0f), new Vector3(5f, 0.9f, 3.2f));
            BuildStonePlatform(new Vector3(7.5f, 2.6f, 0f), new Vector3(5f, 0.9f, 3.2f));

            BuildPortal(new Vector3(-13f, 0.1f, 1.2f), ZoneId.ChamberOfMageblade);
            BuildDoor(new Vector3(-14.5f, 0f, 0.2f), ZoneId.ForgottenKeepCellar, new Vector3(34f, 1.2f, 0f), "Forgotten Keep Cellar");
            BuildDoor(new Vector3(14.5f, 0f, 0.2f), ZoneId.FlorennumOverseerLair, new Vector3(-11f, 1.2f, 0f), "Overseer's Lair");

            if (GameState.Instance == null || !GameState.Instance.DefeatedBosses.Contains("corruptor_1"))
            {
                SpawnEnemy<CorruptorBoss>(new Vector3(5.5f, 0.05f, 0f));
            }
            BuildFountain(new Vector3(-10.5f, 0.05f, 1.0f));
        }

        private void BuildOverseerLair()
        {
            var bg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(bg.GetComponent<Collider>());
            bg.transform.SetParent(zoneRoot, false);
            bg.transform.position = new Vector3(0f, 6f, 4.5f);
            bg.transform.localScale = new Vector3(44f, 24f, 0.5f);
            bg.GetComponent<Renderer>().material = ProceduralTextures.MakeLitMaterial(new Color(0.24f, 0.18f, 0.34f), ProceduralTextures.GetDungeonBrickTexture(), 0.08f, 0f, new Vector2(8f, 4f));

            BuildStonePlatform(new Vector3(0f, -1.6f, 0f), new Vector3(32f, 3.2f, 4.2f));
            BuildRiftPlatform(new Vector3(-6.0f, 3.4f, 0f), new Vector3(5.5f, 0.7f, 2.8f));
            BuildRiftPlatform(new Vector3(6.0f, 3.4f, 0f), new Vector3(5.5f, 0.7f, 2.8f));
            BuildGrappleBlob(new Vector3(0f, 6.2f, 0f));

            BuildPortal(new Vector3(-13f, 0.1f, 1.2f), ZoneId.FlorennumOverseerLair);
            BuildDoor(new Vector3(-14.5f, 0f, 0.2f), ZoneId.Cairnwood, new Vector3(-8f, 1.2f, 0f), "Cairnwood Forest");
            BuildFountain(new Vector3(-10.2f, 0.05f, 1.0f));
            BuildChest(new Vector3(12.2f, 0.0f, 0f), "overseer_bonus", 80, 6, TrinketType.None); // Magic Sword chest!

            if (GameState.Instance == null || !GameState.Instance.DefeatedBosses.Contains("overseer_2"))
            {
                SpawnEnemy<OverseerBoss>(new Vector3(4.5f, 3.5f, 0f));
            }
        }

        private GameObject BuildGrassPlatform(Vector3 center, Vector3 size)
        {
            var rock = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rock.name = "GrassPlatform";
            rock.transform.SetParent(zoneRoot, false);
            rock.transform.position = center;
            rock.transform.localScale = size;
            rock.GetComponent<Renderer>().material = earthMat;

            // Thick lush green grass cap overhanging the brown rock!
            var cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(cap.GetComponent<Collider>());
            cap.transform.SetParent(rock.transform, false);
            cap.transform.localPosition = new Vector3(0f, 0.46f, 0f);
            cap.transform.localScale = new Vector3(1.03f, Mathf.Clamp(0.45f / size.y, 0.14f, 0.35f), 1.04f);
            cap.GetComponent<Renderer>().material = grassMat;

            return rock;
        }

        private GameObject BuildStonePlatform(Vector3 center, Vector3 size)
        {
            var st = GameObject.CreatePrimitive(PrimitiveType.Cube);
            st.name = "StonePlatform";
            st.transform.SetParent(zoneRoot, false);
            st.transform.position = center;
            st.transform.localScale = size;
            st.GetComponent<Renderer>().material = stoneMat;
            return st;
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

        private void BuildSkyMountainsAndClouds()
        {
            var greenHillMat = ProceduralTextures.MakeLitMaterial(new Color(0.06f, 0.48f, 0.08f), null, 0.05f);
            var whiteSnowMat = ProceduralTextures.MakeLitMaterial(new Color(0.96f, 0.98f, 1f), null, 0.05f);
            var cloudMat = ProceduralTextures.MakeEmissiveMaterial(Color.white, Color.white, 0.35f);

            // Distant green mountains
            for (int i = -24; i <= 40; i += 14)
            {
                var hill = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(hill.GetComponent<Collider>());
                hill.transform.SetParent(zoneRoot, false);
                hill.transform.position = new Vector3(i, -4f, 16f);
                hill.transform.localScale = new Vector3(16f, 18f, 6f);
                hill.GetComponent<Renderer>().material = greenHillMat;
            }

            // Crisp low-poly snow-capped mountains matching screenshot 1!
            Vector3[] peaks = { new Vector3(-11f, 2f, 22f), new Vector3(3.5f, 3f, 22f), new Vector3(22f, 2.5f, 22f) };
            foreach (var p in peaks)
            {
                var mnt = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(mnt.GetComponent<Collider>());
                mnt.transform.SetParent(zoneRoot, false);
                mnt.transform.position = p;
                mnt.transform.localScale = new Vector3(10f, 10f, 3f);
                mnt.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                mnt.GetComponent<Renderer>().material = whiteSnowMat;
            }

            // Fluffy white clouds
            Vector3[] clouds = { new Vector3(-8f, 9f, 18f), new Vector3(1f, 8.2f, 19f), new Vector3(14f, 9.5f, 18f), new Vector3(26f, 8.8f, 18f) };
            foreach (var c in clouds)
            {
                var cl = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(cl.GetComponent<Collider>());
                cl.transform.SetParent(zoneRoot, false);
                cl.transform.position = c;
                cl.transform.localScale = new Vector3(4.5f, 1.8f, 1.4f);
                cl.GetComponent<Renderer>().material = cloudMat;
            }
        }

        private void BuildTree(Vector3 basePos)
        {
            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(trunk.GetComponent<Collider>());
            trunk.transform.SetParent(zoneRoot, false);
            trunk.transform.position = basePos + Vector3.up * 2.1f;
            trunk.transform.localScale = new Vector3(0.65f, 2.1f, 0.65f);
            trunk.GetComponent<Renderer>().material = woodMat;

            var crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(crown.GetComponent<Collider>());
            crown.transform.SetParent(zoneRoot, false);
            crown.transform.position = basePos + Vector3.up * 4.4f;
            crown.transform.localScale = new Vector3(3.2f, 2.8f, 2.6f);
            crown.GetComponent<Renderer>().material = ProceduralTextures.MakeLitMaterial(new Color(0.14f, 0.62f, 0.12f), null, 0.08f);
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
            col.center = Vector3.up * 0.7f;
            col.size = new Vector3(1.8f, 1.5f, 1.8f);
            col.isTrigger = true;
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
            col.center = Vector3.up * 0.9f;
            col.size = new Vector3(1.6f, 1.6f, 1.2f);
            col.isTrigger = true;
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
            col.center = Vector3.up * 0.55f;
            col.size = new Vector3(1.4f, 1.1f, 1.2f);
            col.isTrigger = true;
            var chest = go.AddComponent<TreasureChest>();
            chest.ChestId = id;
            chest.ShardReward = shards;
            chest.SwordRewardTier = swordTier;
            chest.TrinketReward = trinket;
            chest.InitLid(lid);
        }

        private void BuildPortal(Vector3 pos, ZoneId zone)
        {
            var go = new GameObject("Portal_" + zone);
            go.transform.SetParent(zoneRoot, false);
            go.transform.position = pos + Vector3.up * 1.4f;

            var ring = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(ring.GetComponent<Collider>());
            ring.transform.SetParent(go.transform, false);
            ring.transform.localScale = new Vector3(1.6f, 2.2f, 0.2f);
            ring.GetComponent<Renderer>().material = ProceduralTextures.MakeEmissiveMaterial(new Color(0.28f, 0.78f, 1f), new Color(0.35f, 0.88f, 1f), 2.5f);

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(1.8f, 2.4f, 1.5f);
            col.isTrigger = true;
            go.AddComponent<FastTravelPortal>().ZoneId = zone;
            go.GetComponent<FastTravelPortal>().SetRing(ring.transform);
        }

        private void BuildDoor(Vector3 pos, ZoneId target, Vector3 spawn, string label)
        {
            var go = new GameObject("Door_" + target);
            go.transform.SetParent(zoneRoot, false);
            go.transform.position = pos + Vector3.up * 1.35f;

            var arch = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(arch.GetComponent<Collider>());
            arch.transform.SetParent(go.transform, false);
            arch.transform.localScale = new Vector3(1.8f, 2.7f, 0.6f);
            arch.GetComponent<Renderer>().material = ProceduralTextures.MakeEmissiveMaterial(new Color(0.18f, 0.14f, 0.22f), new Color(0.95f, 0.82f, 0.35f), 0.75f);

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(2.2f, 2.9f, 2.0f);
            col.isTrigger = true;
            var door = go.AddComponent<ZoneDoor>();
            door.TargetZone = target;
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
            col.center = Vector3.up * 0.9f;
            col.size = new Vector3(1.8f, 2.0f, 1.8f);
            col.isTrigger = true;
            var npc = go.AddComponent<NPCInteractable>();
            npc.NPCName = npcName;
            npc.Dialogue = dialogue;
            npc.IsShopkeeper = isShop;
            npc.GrantsShadowTrinket = grantsShadow;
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

        private void BuildWallSwitch(Vector3 pos, string id, GameObject linkedGate)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Switch_" + id;
            go.transform.SetParent(zoneRoot, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(0.65f, 0.65f, 0.35f);
            go.GetComponent<Renderer>().material = ProceduralTextures.MakeLitMaterial(new Color(0.95f, 0.24f, 0.20f));
            var sw = go.AddComponent<WallSwitch>();
            sw.SwitchId = id;
            sw.LinkedGate = linkedGate;
        }

        private void BuildDungeonRack(Vector3 pos)
        {
            for (int i = -1; i <= 1; i += 2)
            {
                var rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(rail.GetComponent<Collider>());
                rail.transform.SetParent(zoneRoot, false);
                rail.transform.position = pos + new Vector3(i * 0.6f, 0f, 0f);
                rail.transform.localScale = new Vector3(0.14f, 3.2f, 0.14f);
                rail.GetComponent<Renderer>().material = woodMat;
            }
            for (int r = -1; r <= 1; r++)
            {
                var rung = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(rung.GetComponent<Collider>());
                rung.transform.SetParent(zoneRoot, false);
                rung.transform.position = pos + new Vector3(0f, r * 0.85f, 0f);
                rung.transform.localScale = new Vector3(1.4f, 0.14f, 0.14f);
                rung.GetComponent<Renderer>().material = woodMat;
            }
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
