using UnityEngine;
using Swordigo.Player;
using Swordigo.UI;
using Swordigo.World;

namespace Swordigo.Core
{
    /// <summary>
    /// Auto-bootstraps the entire playable Swordigo game whenever any scene starts!
    /// Zero manual inspector wiring required.
    /// </summary>
    public class SwordigoBootstrap : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoStart()
        {
            if (FindAnyObjectByType<SwordigoBootstrap>() != null) return;
            var root = new GameObject("SwordigoGameRoot");
            root.AddComponent<SwordigoBootstrap>();
        }

        private void Awake()
        {
            // Remove any editor-only scene preview so there are zero duplicates in Play mode
            var preview = GameObject.Find("SwordigoScenePreview");
            if (preview != null) Destroy(preview);

            AudioSynthesizer.EnsureExists();

            if (GameState.Instance == null)
            {
                gameObject.AddComponent<GameState>();
            }

            // Ensure crisp directional sun light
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

            // Attach CameraController to Main Camera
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

            // Spawn Hero
            if (PlayerController.Instance == null)
            {
                var hero = new GameObject("Hero");
                hero.transform.position = new Vector3(-8f, 1.5f, 0f);
                hero.AddComponent<CharacterController>();
                hero.AddComponent<PlayerController>();
            }

            // Build World & Load Cairnwood Forest
            if (WorldBuilder.Instance == null)
            {
                gameObject.AddComponent<WorldBuilder>();
            }
            WorldBuilder.Instance.LoadNode(WorldGraphDatabase.StartNodeId, new Vector3(-8f, 1.2f, 0f), 0);

            // Spawn Authentic Swordigo HUD
            if (SwordigoHUD.Instance == null)
            {
                gameObject.AddComponent<SwordigoHUD>();
            }
        }
    }
}
