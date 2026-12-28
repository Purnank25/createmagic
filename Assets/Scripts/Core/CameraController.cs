using UnityEngine;

namespace Swordigo.Core
{
    public class CameraController : MonoBehaviour
    {
        public static CameraController Instance { get; private set; }

        public Transform Target;
        public Transform CutsceneTarget;
        public Vector3? CutscenePoint;
        public Vector3 BaseOffset = new Vector3(0f, 1.8f, -17.5f);
        public float SmoothTimeX = 0.16f;
        public float SmoothTimeY = 0.22f;
        public float LookAheadX = 1.4f;
        public float MinY = -20f;

        private float shakeTimer = 0f;
        private float shakeStrength = 0f;
        private float curLookAhead = 0f;
        private Vector3 smoothVelocity = Vector3.zero;
        private Camera cam;

        private Color normalBg = new Color(0.06f, 0.24f, 0.88f);
        private Color riftBg = new Color(0.32f, 0.03f, 0.06f);
        private bool isDungeon = false;

        private void Awake()
        {
            Instance = this;
            cam = GetComponent<Camera>();
            if (cam != null)
            {
                cam.fieldOfView = 36f;
                cam.nearClipPlane = 0.3f;
                cam.farClipPlane = 260f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = normalBg;
            }
        }

        private void Start()
        {
            if (GameState.Instance != null)
            {
                GameState.Instance.OnDimensionRiftToggled += HandleRift;
            }
        }

        private void OnDestroy()
        {
            if (GameState.Instance != null)
            {
                GameState.Instance.OnDimensionRiftToggled -= HandleRift;
            }
        }

        public void SetBiomeMood(Swordigo.World.BiomeType biome)
        {
            isDungeon = biome != Swordigo.World.BiomeType.Grasslands && biome != Swordigo.World.BiomeType.Village;
            switch (biome)
            {
                case Swordigo.World.BiomeType.Grasslands:
                case Swordigo.World.BiomeType.Village:
                    normalBg = new Color(0.05f, 0.28f, 0.90f); break;
                case Swordigo.World.BiomeType.Keep:
                case Swordigo.World.BiomeType.Dungeon:
                    normalBg = new Color(0.09f, 0.06f, 0.05f); break;
                case Swordigo.World.BiomeType.Evernight:
                case Swordigo.World.BiomeType.Graveyard:
                    normalBg = new Color(0.06f, 0.08f, 0.14f); break;
                case Swordigo.World.BiomeType.City:
                    normalBg = new Color(0.18f, 0.28f, 0.52f); break;
                case Swordigo.World.BiomeType.Wastelands:
                    normalBg = new Color(0.42f, 0.28f, 0.18f); break;
                case Swordigo.World.BiomeType.Caves:
                    normalBg = new Color(0.07f, 0.07f, 0.09f); break;
                case Swordigo.World.BiomeType.Ice:
                    normalBg = new Color(0.55f, 0.78f, 0.94f); break;
                case Swordigo.World.BiomeType.Volcanic:
                    normalBg = new Color(0.24f, 0.06f, 0.04f); break;
                case Swordigo.World.BiomeType.Corrupted:
                    normalBg = new Color(0.14f, 0.04f, 0.16f); break;
            }
            UpdateLighting();
        }

        public void SetZoneMood(ZoneId zone)
        {
            isDungeon = zone != ZoneId.Cairnwood;
            if (zone == ZoneId.Cairnwood) normalBg = new Color(0.04f, 0.25f, 0.90f);
            else if (zone == ZoneId.ForgottenKeepCellar) normalBg = new Color(0.08f, 0.05f, 0.04f);
            else if (zone == ZoneId.ChamberOfMageblade) normalBg = new Color(0.10f, 0.05f, 0.09f);
            else normalBg = new Color(0.09f, 0.06f, 0.16f);

            UpdateLighting();
        }

        private void HandleRift(bool active)
        {
            UpdateLighting();
            Shake(active ? 0.22f : 0.14f, active ? 0.22f : 0.1f);
        }

        private void UpdateLighting()
        {
            bool rift = GameState.Instance != null && GameState.Instance.DimensionRiftActive;
            if (cam != null) cam.backgroundColor = rift ? riftBg : normalBg;

            RenderSettings.fog = rift || isDungeon;
            RenderSettings.fogColor = rift ? new Color(0.45f, 0.04f, 0.06f) : normalBg;
            RenderSettings.fogDensity = rift ? 0.032f : (isDungeon ? 0.012f : 0.002f);
            RenderSettings.ambientLight = rift ? new Color(0.95f, 0.25f, 0.25f) : (isDungeon ? new Color(0.55f, 0.48f, 0.42f) : new Color(0.75f, 0.82f, 0.95f));
        }

        public void Shake(float strength, float duration)
        {
            shakeStrength = Mathf.Max(shakeStrength, strength);
            shakeTimer = Mathf.Max(shakeTimer, duration);
        }

        private void LateUpdate()
        {
            Transform activeTarget = CutsceneTarget != null ? CutsceneTarget : Target;
            if (activeTarget == null && !CutscenePoint.HasValue) return;

            Vector3 focusPos = CutscenePoint.HasValue ? CutscenePoint.Value : activeTarget.position;
            float facing = (CutscenePoint.HasValue || CutsceneTarget != null) ? 0f : (Target.localScale.x >= 0 ? 1f : -1f);
            curLookAhead = Mathf.Lerp(curLookAhead, facing * LookAheadX, Time.deltaTime * 2.8f);

            float rawY = focusPos.y + BaseOffset.y;
            Vector3 desired = new Vector3(
                focusPos.x + BaseOffset.x + curLookAhead,
                CutscenePoint.HasValue ? rawY : Mathf.Max(MinY, rawY),
                BaseOffset.z
            );

            // Snap immediately if far away (e.g. scene transition / teleport)
            if (Vector3.Distance(transform.position, desired) > 18f)
            {
                transform.position = desired;
                smoothVelocity = Vector3.zero;
            }

            float sx = Mathf.SmoothDamp(transform.position.x, desired.x, ref smoothVelocity.x, SmoothTimeX);
            float sy = Mathf.SmoothDamp(transform.position.y, desired.y, ref smoothVelocity.y, SmoothTimeY);
            float sz = Mathf.SmoothDamp(transform.position.z, desired.z, ref smoothVelocity.z, SmoothTimeX);
            Vector3 smoothed = new Vector3(sx, sy, sz);

            if (shakeTimer > 0f)
            {
                shakeTimer -= Time.deltaTime;
                smoothed += (Vector3)(Random.insideUnitCircle * shakeStrength);
                if (shakeTimer <= 0f) shakeStrength = 0f;
            }

            transform.position = smoothed;
            transform.rotation = Quaternion.Euler(2f, 0f, 0f);
        }
    }
}
