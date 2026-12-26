using System;
using System.Collections.Generic;
using UnityEngine;

namespace Swordigo.World
{
    public enum WorldRegion
    {
        Western,
        EvernightAndEndgame,
        Central,
        EasternUpperIce,
        EasternMiddleCave,
        EasternLowerVolcanic
    }

    public enum BiomeType
    {
        Grasslands,
        Village,
        Keep,
        Evernight,
        Graveyard,
        City,
        Dungeon,
        Wastelands,
        Caves,
        Ice,
        Volcanic,
        Corrupted
    }

    [Serializable]
    public class MapNode
    {
        public string Id;
        public string Name;
        public Vector2Int Coord; // +X East, +Y North, Cairnwood Village = (0, 0)
        public WorldRegion Region;
        public BiomeType Biome;
        public bool IsHub;
        public bool HasPortal;
        public bool IsBoss;
        public bool IsFinalBoss;
        public int TotalChests;
        public int SubRoomCount = 1; // Multi-room compression (>1 stays on same MapNodeId!)
        public string RequiredAbility = ""; // "", "MagicBomb", "DragonsGrasp", "DimensionRift", "4MagebladeShards"
        public string Landmark = "";
        public string BossKey = "";
        public string NorthId;
        public string SouthId;
        public string EastId;
        public string WestId;
        public bool IsUnmarked;
        public bool ExcludedFrom100Percent;
    }

    /// <summary>
    /// Complete 52-hexagon Swordigo world graph using the exact (X, Y) coordinates,
    /// directional connections, hubs, portals, bosses, chest stars, multi-room compression,
    /// and ability gating from the GDD.
    /// </summary>
    public static class WorldGraphDatabase
    {
        private static List<MapNode> allNodes;
        private static Dictionary<string, MapNode> byId;
        private static Dictionary<Vector2Int, MapNode> byCoord;

        public static IReadOnlyList<MapNode> AllNodes
        {
            get
            {
                EnsureInitialized();
                return allNodes;
            }
        }

        public static MapNode GetNode(string id)
        {
            EnsureInitialized();
            if (string.IsNullOrEmpty(id)) return null;
            byId.TryGetValue(id, out var node);
            return node;
        }

        public static MapNode GetByCoord(Vector2Int c)
        {
            EnsureInitialized();
            byCoord.TryGetValue(c, out var node);
            return node;
        }

        public static string StartNodeId => "cairnwood_village";

        private static void EnsureInitialized()
        {
            if (allNodes != null) return;
            allNodes = new List<MapNode>(64);
            byId = new Dictionary<string, MapNode>();
            byCoord = new Dictionary<Vector2Int, MapNode>();

            // =========================================================
            // 1. WESTERN REGION: Cairnwood, The Plains & Forgotten Keep
            // =========================================================
            Add("cairnwood_forest_w", "Cairnwood Forest (West)", -1, 1, WorldRegion.Western, BiomeType.Grasslands,
                e: "cairnwood_forest_e", chests: 0,
                landmark: "Master's body, Magic Bolt tutorial, Corruptor ambush.");

            Add("cairnwood_forest_e", "Cairnwood Forest (East)", 0, 1, WorldRegion.Western, BiomeType.Grasslands,
                w: "cairnwood_forest_w", s: "cairnwood_village", chests: 1,
                landmark: "Connects village to prologue forest.");

            Add("cairnwood_village", "Cairnwood Village", 0, 0, WorldRegion.Western, BiomeType.Village,
                n: "cairnwood_forest_e", e: "plains_1", hub: true, portal: true, chests: 0,
                landmark: "Hero's House (unmarked start), Shop, Dusty Hut (Healer), Elder.");

            Add("plains_1", "The Plains (Sec. 1)", 1, 0, WorldRegion.Western, BiomeType.Grasslands,
                w: "cairnwood_village", e: "plains_2", chests: 2,
                landmark: "Murky Small Cave; 2 chests.");

            Add("plains_2", "The Plains (Sec. 2)", 2, 0, WorldRegion.Western, BiomeType.Grasslands,
                w: "plains_1", n: "plains_3", chests: 2,
                landmark: "Ferryman's House & Abandoned Guard Tower (Vase quest).");

            Add("plains_3", "The Plains (Sec. 3)", 2, 1, WorldRegion.Western, BiomeType.Grasslands,
                s: "plains_2", e: "plains_4", chests: 2, req: "MagicBomb",
                landmark: "Marblemist Cave; early Magic Bomb revisit chests.");

            Add("plains_4", "The Plains (Sec. 4)", 3, 1, WorldRegion.Western, BiomeType.Grasslands,
                w: "plains_3", n: "keep_1", e: "plains_5", portal: true, chests: 1,
                landmark: "Cairnwood Valley Caves → Sinister Cave (Boulder, The Golem).");

            Add("plains_5", "The Plains (Sec. 5)", 4, 1, WorldRegion.Western, BiomeType.Grasslands,
                w: "plains_4", s: "evernight_1", chests: 0,
                landmark: "Eastern Plains transition leading south into Evernight Forest.");

            Add("keep_1", "Forgotten Keep (Sec. 1)", 3, 2, WorldRegion.Western, BiomeType.Keep,
                s: "plains_4", e: "keep_2", portal: true, chests: 0,
                landmark: "Keep entrance; locked gates and switches.");

            Add("keep_2", "Forgotten Keep (Sec. 2)", 4, 2, WorldRegion.Western, BiomeType.Keep,
                w: "keep_1", e: "keep_inner", chests: 3, subRooms: 2,
                landmark: "Forgotten Keep Cellar (Magic Bomb spell); 3 chests.");

            Add("keep_inner", "Forgotten Keep (Inner)", 5, 2, WorldRegion.Western, BiomeType.Keep,
                w: "keep_2", e: "chamber_mageblade", portal: true, chests: 0,
                landmark: "Pre-boss keep section and checkpoint portal.");

            Add("chamber_mageblade", "Chamber of The Mageblade", 6, 2, WorldRegion.Western, BiomeType.Keep,
                w: "keep_inner", portal: true, boss: true, bossKey: "corruptor_1", chests: 0,
                landmark: "Boss 1: Dual-Bladed Corruptor (Golem → Corruptor); Mageblade Shard 1.");

            // =========================================================
            // 2. EVERNIGHT, WELLCLIFF & THE ENDGAME BRANCH (SOUTH)
            // =========================================================
            Add("evernight_1", "Evernight Forest (Sec. 1)", 4, 0, WorldRegion.EvernightAndEndgame, BiomeType.Evernight,
                n: "plains_5", e: "evernight_2", portal: true, chests: 1, subRooms: 2,
                landmark: "Push-block chest (The Needle), hidden secret & Evernight Caves (4 rooms total).");

            Add("evernight_2", "Evernight Forest (Sec. 2)", 5, 0, WorldRegion.EvernightAndEndgame, BiomeType.Evernight,
                w: "evernight_1", e: "evernight_3", chests: 0, subRooms: 2,
                landmark: "Interwoven with Evernight Caves falling-platform & switch segments.");

            Add("evernight_3", "Evernight Forest (Sec. 3)", 6, 0, WorldRegion.EvernightAndEndgame, BiomeType.Evernight,
                w: "evernight_2", e: "wellcliff_campsite", portal: true, chests: 0,
                landmark: "Rotating wheel & swinging platform puzzle; Root, The Guardian.");

            Add("wellcliff_campsite", "Wellcliff Campsite", 7, 0, WorldRegion.EvernightAndEndgame, BiomeType.Evernight,
                w: "evernight_3", n: "wellcliff_graveyard", e: "kings_road", s: "corrupted_grove",
                portal: true, chests: 0,
                landmark: "Major 4-way crossroads; southern exit leads toward World's End Keep.");

            Add("wellcliff_graveyard", "Wellcliff Graveyard", 7, 1, WorldRegion.EvernightAndEndgame, BiomeType.Graveyard,
                s: "wellcliff_campsite", chests: 1,
                landmark: "Tombstone orb switches → Corrupted Crypt (Gnaw → Trinket of Shadow).");

            Add("kings_road", "King's Road", 8, 0, WorldRegion.EvernightAndEndgame, BiomeType.Grasslands,
                w: "wellcliff_campsite", e: "florennum_outskirts_w", chests: 0,
                landmark: "Bridge/roadway leading east toward Florennum's walls.");

            Add("corrupted_grove", "Corrupted Grove", 7, -1, WorldRegion.EvernightAndEndgame, BiomeType.Corrupted,
                n: "wellcliff_campsite", e: "worlds_end_1", req: "DimensionRift", chests: 0,
                landmark: "Endgame gate: Homing Corruptor + Dimension Rift chasm.");

            Add("worlds_end_1", "World's End Keep (Sec. 1)", 8, -1, WorldRegion.EvernightAndEndgame, BiomeType.Corrupted,
                w: "corrupted_grove", e: "worlds_end_2", portal: true, subRooms: 5, chests: 1,
                landmark: "First 5 rooms of the 10-room fortress (Projectile Wall, key mazes, crushers).");

            Add("worlds_end_2", "World's End Keep (Sec. 2)", 9, -1, WorldRegion.EvernightAndEndgame, BiomeType.Corrupted,
                w: "worlds_end_1", e: "lair_of_death", portal: true, subRooms: 5, chests: 1,
                landmark: "Final 5 rooms (Bishop, The Destroyer & statue projectile gauntlet).");

            Add("lair_of_death", "Lair of Death", 10, -1, WorldRegion.EvernightAndEndgame, BiomeType.Corrupted,
                w: "worlds_end_2", boss: true, finalBoss: true, bossKey: "master_of_chaos", chests: 0,
                landmark: "Final Boss: The Guardian & Master of Chaos (beneath Florennum).");

            // =========================================================
            // 3. CENTRAL REGION: Florennum, Wastelands & Greyhedge
            // =========================================================
            Add("florennum_outskirts_w", "Outskirts of Florennum (West)", 9, 0, WorldRegion.Central, BiomeType.City,
                w: "kings_road", e: "florennum_city", portal: true, chests: 2,
                landmark: "Walls of Florennum, City Sewers, unmarked '...' transit house.");

            Add("florennum_city", "City of Florennum", 10, 0, WorldRegion.Central, BiomeType.City,
                w: "florennum_outskirts_w", n: "florennum_dungeon_1", e: "florennum_outskirts_e",
                hub: true, portal: true, chests: 2,
                landmark: "Marketplace, Healer, West & East Guard Towers (Trinket of Ice).");

            Add("florennum_dungeon_1", "Dungeon of Florennum (Sec. 1)", 10, 1, WorldRegion.Central, BiomeType.Dungeon,
                s: "florennum_city", n: "florennum_dungeon_2", portal: true, chests: 0,
                landmark: "Imprisoned King of Florennum and Dark Knights.");

            Add("florennum_dungeon_2", "Dungeon of Florennum (Sec. 2)", 10, 2, WorldRegion.Central, BiomeType.Dungeon,
                s: "florennum_dungeon_1", e: "overseers_lair", chests: 1,
                landmark: "Upper dungeon / switch-tower key puzzle leading to The Overseer.");

            Add("overseers_lair", "Overseer's Lair", 11, 2, WorldRegion.Central, BiomeType.Dungeon,
                w: "florennum_dungeon_2", portal: true, boss: true, bossKey: "overseer_2", chests: 0,
                landmark: "Boss 2: The Overseer; Mageblade Shard 2.");

            Add("florennum_outskirts_e", "Outskirts of Florennum (East)", 11, 0, WorldRegion.Central, BiomeType.City,
                w: "florennum_city", e: "wastelands_1", chests: 1,
                landmark: "Archway platforming heading east to Wastelands.");

            Add("wastelands_1", "Wastelands (Sec. 1)", 12, 0, WorldRegion.Central, BiomeType.Wastelands,
                w: "florennum_outskirts_e", n: "wastelands_2", chests: 3,
                landmark: "Huge Cavern → Thieves' Hideout (Zak, The Bandit Leader).");

            Add("wastelands_2", "Wastelands (Sec. 2)", 12, 1, WorldRegion.Central, BiomeType.Wastelands,
                s: "wastelands_1", e: "greyhedge_village", portal: true, chests: 2,
                landmark: "Dangling platform + background-house Magic Bomb chest.");

            Add("greyhedge_village", "Greyhedge Village", 13, 1, WorldRegion.Central, BiomeType.Village,
                w: "wastelands_2", e: "greyhedge_crossing", hub: true, portal: true, chests: 1,
                landmark: "Shop (Plate/Magic Armor), Healer, 3-pot roof puzzle (Areon → The Thorn).");

            Add("greyhedge_crossing", "Greyhedge Crossing", 14, 1, WorldRegion.Central, BiomeType.Wastelands,
                w: "greyhedge_village", n: "greyhedge_caves", s: "great_caves_1", chests: 2, req: "DragonsGrasp",
                landmark: "Eastern Split: North to Snowy Peaks, South to Great Caves & Fiery Depths.");

            // =========================================================
            // 4A. EASTERN UPPER CORRIDOR: Snowy Slopes & Frozen Temple
            // =========================================================
            Add("greyhedge_caves", "Greyhedge Caves", 14, 2, WorldRegion.EasternUpperIce, BiomeType.Caves,
                s: "greyhedge_crossing", e: "icy_cave", chests: 1,
                landmark: "Mountain cave ascent; drop-in pitfall chest.");

            Add("icy_cave", "Icy Cave", 15, 2, WorldRegion.EasternUpperIce, BiomeType.Ice,
                w: "greyhedge_caves", e: "snowy_slopes_1", portal: true, chests: 0,
                landmark: "Slippery ice transition into alpine zone (Mount Atlon area).");

            Add("snowy_slopes_1", "Snowy Slopes (Sec. 1)", 16, 2, WorldRegion.EasternUpperIce, BiomeType.Ice,
                w: "icy_cave", e: "snowy_slopes_2", s: "great_caves_vert", portal: true, chests: 2,
                landmark: "Infested Gold Mine (Szz, The Nest Queen → Golden Boulder).");

            Add("snowy_slopes_2", "Snowy Slopes (Sec. 2)", 17, 2, WorldRegion.EasternUpperIce, BiomeType.Ice,
                w: "snowy_slopes_1", e: "snowy_slopes_3", chests: 2,
                landmark: "Corrupted Ice Dwarves & Snow Bug wall-burrow secret.");

            Add("snowy_slopes_3", "Snowy Summit", 18, 2, WorldRegion.EasternUpperIce, BiomeType.Ice,
                w: "snowy_slopes_2", e: "frozen_temple_1", chests: 0,
                landmark: "High-altitude approach to the Frozen Temple.");

            Add("frozen_temple_1", "Frozen Temple (Sec. 1)", 19, 2, WorldRegion.EasternUpperIce, BiomeType.Ice,
                w: "snowy_slopes_3", e: "frozen_temple_2", portal: true, subRooms: 2, chests: 0,
                landmark: "Ice floors + Edogani, The Deadly mini-boss (5 rooms in 3 hexes).");

            Add("frozen_temple_2", "Frozen Temple (Sec. 2)", 20, 2, WorldRegion.EasternUpperIce, BiomeType.Ice,
                w: "frozen_temple_1", e: "frozen_temple_3", subRooms: 2, chests: 2,
                landmark: "Massive vertical ice room & moving-slab ceiling puzzle.");

            Add("frozen_temple_3", "Frozen Temple (Sec. 3)", 21, 2, WorldRegion.EasternUpperIce, BiomeType.Ice,
                w: "frozen_temple_2", s: "hall_of_trials", e: "hall_dwarven_kings", portal: true, chests: 0,
                landmark: "Falling ice platforms; Rift-only Lesser Corruptor unlocks boss gate.");

            Add("hall_of_trials", "Hall of Trials", 21, 1, WorldRegion.EasternUpperIce, BiomeType.Corrupted,
                n: "frozen_temple_3", chests: 0,
                landmark: "Dark-realm trial room; teaches Dimension Rift spell.");

            Add("hall_dwarven_kings", "Hall of The Dwarven Kings", 22, 2, WorldRegion.EasternUpperIce, BiomeType.Ice,
                w: "frozen_temple_3", portal: true, boss: true, bossKey: "dwarven_king_4", chests: 0,
                landmark: "Boss 4: Corrupted Dwarven King (Rift shield towers); Mageblade Shard 4.");

            // =========================================================
            // 4B. EASTERN MIDDLE CORRIDOR: Great Caves & Purplemoor
            // =========================================================
            Add("great_caves_1", "Great Caves (Sec. 1)", 14, 0, WorldRegion.EasternMiddleCave, BiomeType.Caves,
                n: "greyhedge_crossing", e: "great_caves_2", chests: 0,
                landmark: "Entrance to the sprawling subterranean labyrinth.");

            Add("great_caves_2", "Great Caves (Sec. 2)", 15, 0, WorldRegion.EasternMiddleCave, BiomeType.Caves,
                w: "great_caves_1", e: "great_caves_3", s: "fiery_depths_1", portal: true, chests: 2,
                landmark: "Fel/Fire Beetle bomb-wall chests; torch puzzle drop to Fiery Depths.");

            Add("great_caves_3", "Great Caves (Sec. 3)", 16, 0, WorldRegion.EasternMiddleCave, BiomeType.Caves,
                w: "great_caves_2", n: "great_caves_vert", e: "chambers_of_power", chests: 3, subRooms: 2,
                landmark: "Endless falling loop, Fire Blob arena & 3-switch strange-box puzzle.");

            Add("great_caves_vert", "Great Caves (Vertical Shaft)", 16, 1, WorldRegion.EasternMiddleCave, BiomeType.Caves,
                s: "great_caves_3", n: "snowy_slopes_1", portal: true, chests: 0,
                landmark: "Vertical cavern linking Great Caves directly up to Snowy Slopes.");

            Add("chambers_of_power", "Chambers of Power", 17, 0, WorldRegion.EasternMiddleCave, BiomeType.Volcanic,
                w: "great_caves_3", e: "purplemoor_crypt", portal: true, req: "4MagebladeShards", chests: 0,
                landmark: "Lava bridge rises with all 4 shards to reforge The Mageblade.");

            Add("purplemoor_crypt", "Purplemoor Crypt", 18, 0, WorldRegion.EasternMiddleCave, BiomeType.Graveyard,
                w: "chambers_of_power", portal: true, chests: 1,
                landmark: "3-switch puzzle, pot-stack chest, Skeleton Lord → Magic Sword.");

            // =========================================================
            // 4C. EASTERN LOWER CORRIDOR: Fiery Depths & Flame Boss
            // =========================================================
            Add("fiery_depths_1", "Fiery Depths (Sec. 1)", 15, -1, WorldRegion.EasternLowerVolcanic, BiomeType.Volcanic,
                n: "great_caves_2", e: "fiery_depths_2", subRooms: 2, chests: 0,
                landmark: "Upper volcanic descent below Great Caves.");

            Add("fiery_depths_2", "Fiery Depths (Sec. 2)", 16, -1, WorldRegion.EasternLowerVolcanic, BiomeType.Volcanic,
                w: "fiery_depths_1", e: "fiery_depths_3", portal: true, chests: 0,
                landmark: "Lava pools & grapple points; Master teaches Dragon's Grasp.");

            Add("fiery_depths_3", "Fiery Depths (Sec. 3)", 17, -1, WorldRegion.EasternLowerVolcanic, BiomeType.Volcanic,
                w: "fiery_depths_2", e: "fiery_depths_4", chests: 1,
                landmark: "Magmatar encounter guarding 1 chest.");

            Add("fiery_depths_4", "Fiery Depths (Sec. 4)", 18, -1, WorldRegion.EasternLowerVolcanic, BiomeType.Volcanic,
                w: "fiery_depths_3", e: "chambers_flame_1", chests: 0,
                landmark: "Deep volcanic gauntlet (flame jets, rotating lava rocks).");

            Add("chambers_flame_1", "Chambers of The Flame (Sec. 1)", 19, -1, WorldRegion.EasternLowerVolcanic, BiomeType.Volcanic,
                w: "fiery_depths_4", e: "chambers_flame_2", portal: true, chests: 1,
                landmark: "Chasm chest next to portal + upper Dragon's Grasp route.");

            Add("chambers_flame_2", "Chambers of The Flame (Sec. 2)", 20, -1, WorldRegion.EasternLowerVolcanic, BiomeType.Volcanic,
                w: "chambers_flame_1", e: "chambers_flame_approach", chests: 1,
                landmark: "High lava grapple platforming (chest above grapple anchor).");

            Add("chambers_flame_approach", "Chambers of The Flame (Approach)", 21, -1, WorldRegion.EasternLowerVolcanic, BiomeType.Volcanic,
                w: "chambers_flame_2", e: "chambers_flame_boss", portal: true, chests: 0,
                landmark: "Final pre-boss checkpoint portal.");

            Add("chambers_flame_boss", "Chambers of The Flame (Boss)", 22, -1, WorldRegion.EasternLowerVolcanic, BiomeType.Volcanic,
                w: "chambers_flame_approach", boss: true, bossKey: "flame_boss_3", chests: 0,
                landmark: "Boss 3: Flame Boss (Dragon's Grasp yank); Mageblade Shard 3.");
        }

        private static void Add(
            string id, string name, int x, int y, WorldRegion region, BiomeType biome,
            string n = null, string s = null, string e = null, string w = null,
            bool hub = false, bool portal = false, bool boss = false, bool finalBoss = false,
            int chests = 0, int subRooms = 1, string req = "", string landmark = "", string bossKey = "",
            bool unmarked = false, bool excluded100 = false)
        {
            var node = new MapNode
            {
                Id = id,
                Name = name,
                Coord = new Vector2Int(x, y),
                Region = region,
                Biome = biome,
                NorthId = n,
                SouthId = s,
                EastId = e,
                WestId = w,
                IsHub = hub,
                HasPortal = portal,
                IsBoss = boss,
                IsFinalBoss = finalBoss,
                TotalChests = chests,
                SubRoomCount = Mathf.Max(1, subRooms),
                RequiredAbility = req,
                Landmark = landmark,
                BossKey = bossKey,
                IsUnmarked = unmarked,
                ExcludedFrom100Percent = excluded100
            };
            allNodes.Add(node);
            byId[id] = node;
            byCoord[node.Coord] = node;
        }
    }
}
