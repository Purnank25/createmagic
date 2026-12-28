using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Swordigo.World
{
    [Serializable]
    public class ApkPlatformData
    {
        public float x;
        public float y;
        public float w;
        public float h;
    }

    [Serializable]
    public class ApkRoomData
    {
        public string id;
        public string name;
        public string biome;
        public string[] portals;
        public string[] neighbors;
        public int chestCount;
        public bool hasCheckpointPortal;
        public string[] npcs;
        public string[] enemies;
        public float mapX;
        public float mapY;
        public ApkPlatformData[] platforms;
    }

    [Serializable]
    public class ApkWorldMapData
    {
        public string sourceApk;
        public int totalScenes;
        public int totalLinks;
        public string startScene;
        public ApkRoomData[] rooms;
    }

    /// <summary>
    /// Loads the exact 112-scene, 237-portal-link Swordigo world map extracted directly
    /// from the APK's .scene protobuf files into Assets/StreamingAssets/swordigo_exact_map.json.
    /// </summary>
    public static class ExactApkWorldDatabase
    {
        private static ApkWorldMapData loaded;
        private static Dictionary<string, ApkRoomData> byId;

        public static bool IsAvailable
        {
            get
            {
                EnsureLoaded();
                return loaded != null && loaded.rooms != null && loaded.rooms.Length > 0;
            }
        }

        public static int TotalScenes
        {
            get { EnsureLoaded(); return loaded != null ? loaded.totalScenes : 0; }
        }

        public static int TotalLinks
        {
            get { EnsureLoaded(); return loaded != null ? loaded.totalLinks : 0; }
        }

        public static string StartScene
        {
            get { EnsureLoaded(); return loaded != null && !string.IsNullOrEmpty(loaded.startScene) ? loaded.startScene : "town_part1"; }
        }

        public static IReadOnlyList<ApkRoomData> Rooms
        {
            get
            {
                EnsureLoaded();
                return loaded != null && loaded.rooms != null ? (IReadOnlyList<ApkRoomData>)loaded.rooms : Array.Empty<ApkRoomData>();
            }
        }

        public static ApkRoomData GetRoom(string id)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(id) || byId == null) return null;
            byId.TryGetValue(id, out var r);
            return r;
        }

        public static BiomeType ParseBiome(string biome)
        {
            if (Enum.TryParse<BiomeType>(biome, true, out var b)) return b;
            return BiomeType.Grasslands;
        }

        private static void EnsureLoaded()
        {
            if (byId != null) return;
            byId = new Dictionary<string, ApkRoomData>(StringComparer.OrdinalIgnoreCase);

            string path = Path.Combine(Application.streamingAssetsPath, "swordigo_exact_map.json");
            if (!File.Exists(path))
            {
                Debug.LogWarning($"[ExactApkWorldDatabase] Missing {path}");
                return;
            }

            try
            {
                string json = File.ReadAllText(path);
                loaded = JsonUtility.FromJson<ApkWorldMapData>(json);
                if (loaded != null && loaded.rooms != null)
                {
                    foreach (var r in loaded.rooms)
                    {
                        if (r != null && !string.IsNullOrEmpty(r.id))
                            byId[r.id] = r;
                    }
                    Debug.Log($"[ExactApkWorldDatabase] Loaded {byId.Count} exact Swordigo scenes ({loaded.totalLinks} portal links) from APK JSON.");
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ExactApkWorldDatabase] Failed to parse map JSON: {ex.Message}");
            }
        }
    }
}
