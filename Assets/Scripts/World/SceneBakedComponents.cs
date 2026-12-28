using UnityEngine;

namespace Swordigo.World
{
    /// <summary>
    /// Baked into each .unity scene by SwordigoSceneBaker so persistent managers
    /// know the room's ID, biome mood, and camera floor clamp.
    /// </summary>
    public class BakedRoomMeta : MonoBehaviour
    {
        public string SceneId;
        public BiomeType Biome;
        public float MinCameraY = -20f;
        public float FallLimitY = -32f;
    }

    /// <summary>
    /// Placed at every real Swordigo SpawnPoint inside each baked .unity scene
    /// so you can move player entry points visually in the Unity Scene View.
    /// </summary>
    public class SceneSpawnMarker : MonoBehaviour
    {
        public string SpawnId = "spawn_default";

        private void OnDrawGizmos()
        {
            Gizmos.color = SpawnId == "spawn_default" ? Color.green : Color.cyan;
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.5f, 0.45f);
        }
    }

    /// <summary>
    /// Placed on baked story NPCs inside .unity scenes to bind their exact
    /// Grimoire/Quest dialogue interaction at runtime.
    /// </summary>
    public class BakedStoryNpcBinder : MonoBehaviour
    {
        public string StoryKey; // "villager", "shop", "wounded_master", "rupture_tablet", "king", "ferryman", "forge_pillar", "axe_wielder", "rift_trial", "reforge_altar"
    }
}
