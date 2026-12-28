using UnityEngine;
using UnityEngine.SceneManagement;
using Swordigo.Player;
using Swordigo.UI;
using Swordigo.World;

namespace Swordigo.Core
{
    /// <summary>
    /// Auto-bootstraps the persistent Swordigo Hero, HUD, GameState, and Grimoire,
    /// and synchronizes seamlessly whenever any of the 112 baked .unity hexagon scenes loads!
    /// </summary>
    public class SwordigoBootstrap : MonoBehaviour
    {
        public static SwordigoBootstrap Instance { get; private set; }
        private bool nightmarePlayed = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoStart()
        {
            if (Instance != null || FindAnyObjectByType<SwordigoBootstrap>() != null) return;
            var root = new GameObject("SwordigoGameRoot");
            DontDestroyOnLoad(root);
            root.AddComponent<SwordigoBootstrap>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            AudioSynthesizer.EnsureExists();
            if (GameState.Instance == null) gameObject.AddComponent<GameState>();
            if (GrimoireSystem.Instance == null) gameObject.AddComponent<GrimoireSystem>();
            if (WorldBuilder.Instance == null) gameObject.AddComponent<WorldBuilder>();

            // Persistent Hero across all .unity scenes
            if (PlayerController.Instance == null)
            {
                var hero = new GameObject("Hero");
                DontDestroyOnLoad(hero);
                hero.transform.position = new Vector3(77.77f, 9.5f, 0f);
                hero.AddComponent<CharacterController>();
                hero.AddComponent<PlayerController>();
            }

            if (SwordigoHUD.Instance == null)
            {
                gameObject.AddComponent<SwordigoHUD>();
            }

            SceneManager.sceneLoaded += OnUnitySceneLoaded;
            OnUnitySceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                SceneManager.sceneLoaded -= OnUnitySceneLoaded;
            }
        }

        private void OnUnitySceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // Clean editor-only preview if present
            var preview = GameObject.Find("SwordigoScenePreview");
            if (preview != null) Destroy(preview);

            var meta = FindAnyObjectByType<BakedRoomMeta>();
            if (meta != null)
            {
                SetupBakedScene(meta);
                return;
            }

            // If opened on SampleScene (not a baked room): jump into baked town_herohouse if available, else runtime load!
            string heroHousePath = WorldBuilder.ResolveUnityScenePath("town_herohouse");
            if (!string.IsNullOrEmpty(heroHousePath))
            {
                SceneManager.LoadScene(heroHousePath);
                return;
            }

            EnsureCameraAndLight();
            string startId = ExactApkWorldDatabase.IsAvailable ? "town_herohouse" : WorldGraphDatabase.StartNodeId;
            WorldBuilder.Instance.LoadNode(startId, new Vector3(77.77f, 9.5f, 0f), 0);
            MaybePlayOpeningNightmare();
        }

        private void SetupBakedScene(BakedRoomMeta meta)
        {
            string prevScene = GameState.Instance != null ? GameState.Instance.CurrentNodeId : "";
            EnsureCameraAndLight();

            if (GameState.Instance != null)
            {
                GameState.Instance.RegisterNodeVisit(meta.SceneId);
                GameState.Instance.SetDimensionRift(false);
            }
            if (CameraController.Instance != null)
            {
                CameraController.Instance.SetBiomeMood(meta.Biome);
                CameraController.Instance.MinY = meta.MinCameraY;
                CameraController.Instance.Target = PlayerController.Instance != null ? PlayerController.Instance.transform : null;
            }

            // Bind baked story NPCs
            foreach (var binder in FindObjectsByType<BakedStoryNpcBinder>(FindObjectsSortMode.None))
            {
                var npc = binder.GetComponent<NPCInteractable>();
                if (npc != null && WorldBuilder.Instance != null)
                {
                    WorldBuilder.Instance.BindStoryNpc(npc, binder.StoryKey);
                }
            }

            // Resolve spawn marker matching previous scene -> spawn_default
            Vector3 chosenSpawn = new Vector3(0f, 2f, 0f);
            var markers = FindObjectsByType<SceneSpawnMarker>(FindObjectsSortMode.None);
            if (markers.Length > 0)
            {
                SceneSpawnMarker match = null;
                if (!string.IsNullOrEmpty(prevScene))
                {
                    foreach (var m in markers)
                    {
                        if (m.SpawnId != null && m.SpawnId.Contains(prevScene)) { match = m; break; }
                    }
                }
                if (match == null)
                {
                    foreach (var m in markers)
                    {
                        if (m.SpawnId == "spawn_default") { match = m; break; }
                    }
                }
                if (match == null) match = markers[0];
                chosenSpawn = match.transform.position;
            }

            if (GameState.Instance != null)
            {
                GameState.Instance.CheckpointNodeId = meta.SceneId;
                GameState.Instance.CheckpointPos = chosenSpawn;
            }
            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.FallLimitY = meta.FallLimitY;
                PlayerController.Instance.TeleportTo(chosenSpawn);
            }

            var apk = ExactApkWorldDatabase.GetRoom(meta.SceneId);
            if (apk != null)
            {
                GameState.Instance?.Toast($"{apk.name} [{apk.id}]  •  {apk.biome}");
            }

            if (meta.SceneId == "town_herohouse")
            {
                MaybePlayOpeningNightmare();
            }
        }

        private void EnsureCameraAndLight()
        {
            var light = FindAnyObjectByType<Light>();
            if (light == null)
            {
                var lgo = new GameObject("Directional Light");
                light = lgo.AddComponent<Light>();
                light.type = LightType.Directional;
            }
            light.intensity = 1.25f;
            light.color = new Color(1f, 0.96f, 0.88f);
            light.transform.rotation = Quaternion.Euler(32f, -24f, 0f);

            var cam = Camera.main;
            if (cam == null)
            {
                var cgo = new GameObject("Main Camera");
                cgo.tag = "MainCamera";
                cam = cgo.AddComponent<Camera>();
                cgo.AddComponent<AudioListener>();
            }
            if (cam.GetComponent<CameraController>() == null)
            {
                cam.gameObject.AddComponent<CameraController>();
            }
            CameraController.Instance.Target = PlayerController.Instance != null ? PlayerController.Instance.transform : null;
        }

        private void MaybePlayOpeningNightmare()
        {
            if (nightmarePlayed || GrimoireSystem.Instance == null || GrimoireSystem.Instance.HasGrimoire) return;
            nightmarePlayed = true;

            var camCtrl = CameraController.Instance;
            if (camCtrl != null)
            {
                camCtrl.CutscenePoint = new Vector3(-52.2f, 48.2f, 0f);
            }

            GrimoireSystem.Instance.ShowDialogue(
                "Nightmare Vision — Master (Arch-Scribe)",
                "Stay back! My ink circles are shattering—his chaos breaks every ring I draw! Someone... help!",
                new Color(0.45f, 0.85f, 1f),
                () =>
                {
                    camCtrl?.Shake(0.28f, 0.25f);
                    GrimoireSystem.Instance.ShowDialogue(
                        "Nightmare Vision — Dual-Bladed Corruptor",
                        "A mere Arch-Scribe's parchment cannot withstand Unbound Chaos. Your Runic Pen snaps tonight!",
                        new Color(0.92f, 0.18f, 0.20f),
                        () =>
                        {
                            if (camCtrl != null) camCtrl.CutscenePoint = null;
                            var bedHero = GameObject.Find("POD_bed_hero");
                            if (bedHero != null) bedHero.SetActive(false);
                            camCtrl?.Shake(0.16f, 0.15f);
                            GrimoireSystem.Instance.ShowDialogue(
                                "Cairnwood Village — Hero's House",
                                "You jolt awake in bed! Your Master is facing that villain in Cairnwood Forest. Head through your bedroom door into Cairnwood Village and rescue him!",
                                new Color(0.95f, 0.80f, 0.28f));
                        });
                });
        }
    }
}
