using UnityEngine;
using Swordigo.Core;

namespace Swordigo.Player
{
    /// <summary>
    /// Low-poly articulated 3D Hero matching Swordigo's iconic look:
    /// spiky royal blue hair, green tunic (or Plate/Magic armor tint), brown boots,
    /// expressive sword swings with glowing crescent slash arc!
    /// </summary>
    public class HeroVisuals : MonoBehaviour
    {
        private Transform bodyRoot;
        private Transform head;
        private Transform armR;
        private Transform armL;
        private Transform legL;
        private Transform legR;
        private Transform swordPivot;
        private Renderer bladeRenderer;
        private Renderer tunicRenderer;
        private Renderer trimRenderer;
        private Renderer slashArcRenderer;

        private float walkCycle = 0f;
        private float slashAnimTimer = 0f;
        private float hurtFlashTimer = 0f;

        private void Awake()
        {
            BuildModel();
            RefreshGear();
        }

        private void Start()
        {
            if (GameState.Instance != null)
            {
                GameState.Instance.OnGearChanged += RefreshGear;
            }
        }

        private void OnDestroy()
        {
            if (GameState.Instance != null)
            {
                GameState.Instance.OnGearChanged -= RefreshGear;
            }
        }

        private GameObject realHeroObj;
        private int currentArmorTierLoaded = 1;

        private void BuildModel()
        {
            bodyRoot = new GameObject("BodyRoot").transform;
            bodyRoot.SetParent(transform, false);

            // Try loading the EXACT Swordigo APK 3D Hero mesh ('hiro', 'hiro_plated', 'hiro_magicplated')!
            int tier = GameState.Instance != null ? GameState.Instance.ArmorTier : 1;
            string heroPod = tier >= 3 ? "hiro_magicplated" : (tier == 2 ? "hiro_plated" : "hiro");
            currentArmorTierLoaded = tier;
            realHeroObj = Swordigo.World.ExactApkSceneLoader.InstantiatePodModel(heroPod, bodyRoot);
            if (realHeroObj != null)
            {
                realHeroObj.transform.localPosition = Vector3.zero;
                realHeroObj.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                realHeroObj.transform.localScale = Vector3.one;
                // Keep dummy animation pivots so UpdateAnimation never throws null refs
                head = new GameObject("Head").transform; head.SetParent(bodyRoot, false);
                legL = new GameObject("LegL").transform; legL.SetParent(bodyRoot, false);
                legR = new GameObject("LegR").transform; legR.SetParent(bodyRoot, false);
                armL = new GameObject("ArmL").transform; armL.SetParent(bodyRoot, false);
                armR = new GameObject("ArmR").transform; armR.SetParent(bodyRoot, false);
                armR.localPosition = new Vector3(0.05f, 0.88f, 0.26f);

                swordPivot = new GameObject("SwordPivot").transform;
                swordPivot.SetParent(armR, false);
                swordPivot.localPosition = new Vector3(0.04f, -0.34f, 0f);
                var rHiltMat = ProceduralTextures.MakeLitMaterial(new Color(0.55f, 0.38f, 0.16f), null, 0.3f, 0.4f);
                var rGuardMat = ProceduralTextures.MakeLitMaterial(new Color(0.88f, 0.72f, 0.22f), null, 0.5f, 0.6f);
                var rBladeMat = ProceduralTextures.MakeEmissiveMaterial(new Color(0.85f, 0.90f, 0.95f), new Color(0.6f, 0.9f, 1f), 0.7f);
                CreatePart(PrimitiveType.Cube, "Hilt", swordPivot, new Vector3(0f, 0.08f, 0f), new Vector3(0.08f, 0.22f, 0.08f), rHiltMat);
                CreatePart(PrimitiveType.Cube, "Guard", swordPivot, new Vector3(0f, 0.20f, 0f), new Vector3(0.28f, 0.08f, 0.12f), rGuardMat);
                var bMesh = CreatePart(PrimitiveType.Cube, "Blade", swordPivot, new Vector3(0f, 0.78f, 0f), new Vector3(0.12f, 1.12f, 0.04f), rBladeMat);
                bladeRenderer = bMesh.GetComponent<Renderer>();

                var arcGo2 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(arcGo2.GetComponent<Collider>());
                arcGo2.transform.SetParent(transform, false);
                arcGo2.transform.localPosition = new Vector3(0.95f, 0.88f, 0.1f);
                arcGo2.transform.localScale = new Vector3(1.55f, 1.25f, 0.12f);
                slashArcRenderer = arcGo2.GetComponent<Renderer>();
                slashArcRenderer.material = ProceduralTextures.MakeEmissiveMaterial(new Color(0.85f, 0.98f, 1f, 0.6f), new Color(0.65f, 0.95f, 1f), 2.5f);
                slashArcRenderer.enabled = false;
                return;
            }

            var skinMat = ProceduralTextures.MakeLitMaterial(new Color(0.96f, 0.80f, 0.66f), null, 0.1f);
            var hairMat = ProceduralTextures.MakeLitMaterial(new Color(0.08f, 0.24f, 0.82f), null, 0.2f);
            var bootMat = ProceduralTextures.MakeLitMaterial(new Color(0.32f, 0.18f, 0.08f), null, 0.1f);
            var tunicMat = ProceduralTextures.MakeLitMaterial(new Color(0.18f, 0.68f, 0.16f), null, 0.15f);
            var trimMat = ProceduralTextures.MakeLitMaterial(new Color(0.72f, 0.22f, 0.14f), null, 0.2f);
            var eyeMat = ProceduralTextures.MakeLitMaterial(new Color(0.06f, 0.06f, 0.10f), null, 0.5f);

            // Legs
            legL = CreateLimb("LegL", bodyRoot, new Vector3(0f, 0.38f, -0.14f), new Vector3(0.20f, 0.44f, 0.20f), bootMat);
            legR = CreateLimb("LegR", bodyRoot, new Vector3(0f, 0.38f, 0.14f), new Vector3(0.20f, 0.44f, 0.20f), bootMat);

            // Torso / Tunic
            var torso = CreatePart(PrimitiveType.Cube, "Torso", bodyRoot, new Vector3(0f, 0.72f, 0f), new Vector3(0.38f, 0.52f, 0.42f), tunicMat);
            tunicRenderer = torso.GetComponent<Renderer>();

            // Belt / Scarf trim
            var belt = CreatePart(PrimitiveType.Cube, "Belt", bodyRoot, new Vector3(0f, 0.52f, 0f), new Vector3(0.42f, 0.10f, 0.46f), bootMat);
            var scarf = CreatePart(PrimitiveType.Cube, "Scarf", bodyRoot, new Vector3(-0.02f, 0.96f, 0f), new Vector3(0.44f, 0.12f, 0.44f), trimMat);
            trimRenderer = scarf.GetComponent<Renderer>();

            // Head
            head = new GameObject("Head").transform;
            head.SetParent(bodyRoot, false);
            head.localPosition = new Vector3(0f, 1.24f, 0f);
            CreatePart(PrimitiveType.Cube, "Face", head, Vector3.zero, new Vector3(0.44f, 0.44f, 0.44f), skinMat);

            // Eyes (facing +X)
            CreatePart(PrimitiveType.Cube, "EyeR", head, new Vector3(0.23f, 0.04f, 0.10f), new Vector3(0.05f, 0.11f, 0.07f), eyeMat);
            CreatePart(PrimitiveType.Cube, "EyeL", head, new Vector3(0.23f, 0.04f, -0.10f), new Vector3(0.05f, 0.11f, 0.07f), eyeMat);

            // Iconic Spiky Royal Blue Hair!
            CreatePart(PrimitiveType.Cube, "HairCap", head, new Vector3(-0.04f, 0.16f, 0f), new Vector3(0.50f, 0.22f, 0.50f), hairMat);
            var spike1 = CreatePart(PrimitiveType.Cube, "Spike1", head, new Vector3(-0.22f, 0.30f, 0f), new Vector3(0.42f, 0.18f, 0.28f), hairMat);
            spike1.transform.localRotation = Quaternion.Euler(0f, 0f, 32f);
            var spike2 = CreatePart(PrimitiveType.Cube, "Spike2", head, new Vector3(-0.34f, 0.16f, 0.10f), new Vector3(0.36f, 0.15f, 0.22f), hairMat);
            spike2.transform.localRotation = Quaternion.Euler(0f, 12f, 14f);
            var spike3 = CreatePart(PrimitiveType.Cube, "Spike3", head, new Vector3(-0.30f, 0.02f, -0.08f), new Vector3(0.32f, 0.14f, 0.22f), hairMat);
            spike3.transform.localRotation = Quaternion.Euler(0f, -10f, -18f);
            var bangs = CreatePart(PrimitiveType.Cube, "Bangs", head, new Vector3(0.18f, 0.18f, 0f), new Vector3(0.22f, 0.14f, 0.44f), hairMat);
            bangs.transform.localRotation = Quaternion.Euler(0f, 0f, -15f);

            // Left arm (background arm)
            armL = CreateLimb("ArmL", bodyRoot, new Vector3(0f, 0.88f, -0.26f), new Vector3(0.16f, 0.38f, 0.16f), tunicMat);

            // Right arm + Sword
            armR = CreateLimb("ArmR", bodyRoot, new Vector3(0.05f, 0.88f, 0.26f), new Vector3(0.16f, 0.38f, 0.16f), tunicMat);

            swordPivot = new GameObject("SwordPivot").transform;
            swordPivot.SetParent(armR, false);
            swordPivot.localPosition = new Vector3(0.04f, -0.34f, 0f);
            swordPivot.localRotation = Quaternion.Euler(0f, 0f, -55f);

            var hiltMat = ProceduralTextures.MakeLitMaterial(new Color(0.55f, 0.38f, 0.16f), null, 0.3f, 0.4f);
            var guardMat = ProceduralTextures.MakeLitMaterial(new Color(0.88f, 0.72f, 0.22f), null, 0.5f, 0.6f);
            var bladeMat = ProceduralTextures.MakeEmissiveMaterial(new Color(0.85f, 0.90f, 0.95f), new Color(0.6f, 0.9f, 1f), 0.7f);

            CreatePart(PrimitiveType.Cube, "Hilt", swordPivot, new Vector3(0f, 0.08f, 0f), new Vector3(0.08f, 0.22f, 0.08f), hiltMat);
            CreatePart(PrimitiveType.Cube, "Guard", swordPivot, new Vector3(0f, 0.20f, 0f), new Vector3(0.28f, 0.08f, 0.12f), guardMat);
            var blade = CreatePart(PrimitiveType.Cube, "Blade", swordPivot, new Vector3(0f, 0.78f, 0f), new Vector3(0.12f, 1.12f, 0.04f), bladeMat);
            bladeRenderer = blade.GetComponent<Renderer>();

            // Glowing Slash Arc Mesh (quad in front of hero)
            var arcGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            arcGo.name = "SlashArc";
            Destroy(arcGo.GetComponent<Collider>());
            arcGo.transform.SetParent(transform, false);
            arcGo.transform.localPosition = new Vector3(0.95f, 0.88f, 0.1f);
            arcGo.transform.localScale = new Vector3(1.55f, 1.25f, 0.12f);
            var arcMat = ProceduralTextures.MakeEmissiveMaterial(new Color(0.85f, 0.98f, 1f, 0.6f), new Color(0.65f, 0.95f, 1f), 2.5f);
            slashArcRenderer = arcGo.GetComponent<Renderer>();
            slashArcRenderer.material = arcMat;
            slashArcRenderer.enabled = false;
        }

        public void RefreshGear()
        {
            if (GameState.Instance == null) return;
            var armor = SwordigoDatabase.GetArmor(GameState.Instance.ArmorTier);
            var sword = SwordigoDatabase.GetSword(GameState.Instance.SwordTier);

            if (realHeroObj != null)
            {
                if (GameState.Instance.ArmorTier != currentArmorTierLoaded)
                {
                    currentArmorTierLoaded = GameState.Instance.ArmorTier;
                    string heroPod = currentArmorTierLoaded >= 3 ? "hiro_magicplated" : (currentArmorTierLoaded == 2 ? "hiro_plated" : "hiro");
                    Destroy(realHeroObj);
                    realHeroObj = Swordigo.World.ExactApkSceneLoader.InstantiatePodModel(heroPod, bodyRoot);
                    if (realHeroObj != null)
                    {
                        realHeroObj.transform.localPosition = Vector3.zero;
                        realHeroObj.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                    }
                }
            }
            if (tunicRenderer != null) tunicRenderer.material.color = armor.TunicColor;
            if (trimRenderer != null) trimRenderer.material.color = armor.TrimColor;

            Color glow = sword.GlowColor;
            if (GameState.Instance.SwordTrinket == TrinketType.Fire) glow = new Color(1f, 0.42f, 0.1f);
            else if (GameState.Instance.SwordTrinket == TrinketType.Ice) glow = new Color(0.25f, 0.9f, 1f);
            else if (GameState.Instance.SwordTrinket == TrinketType.Shadow) glow = new Color(0.75f, 0.25f, 1f);

            if (bladeRenderer != null)
            {
                bladeRenderer.material.color = sword.BladeColor;
                bladeRenderer.material.EnableKeyword("_EMISSION");
                bladeRenderer.material.SetColor("_EmissionColor", glow * (sword.IsMageblade ? 2.4f : 1.1f));
            }
            if (slashArcRenderer != null)
            {
                slashArcRenderer.material.color = glow;
                slashArcRenderer.material.SetColor("_EmissionColor", glow * 3.0f);
            }
        }

        public void TriggerSlash()
        {
            slashAnimTimer = 0.20f;
            if (slashArcRenderer != null) slashArcRenderer.enabled = true;
        }

        public void TriggerHurtFlash()
        {
            hurtFlashTimer = 0.30f;
        }

        public void UpdateAnimation(float moveSpeedRatio, bool isGrounded, bool isSprinting, float verticalVel)
        {
            // Running / Idle leg & arm swing
            if (isGrounded && Mathf.Abs(moveSpeedRatio) > 0.05f)
            {
                walkCycle += Time.deltaTime * (isSprinting ? 18f : 12f);
                float swing = Mathf.Sin(walkCycle) * (isSprinting ? 48f : 32f);
                legL.localRotation = Quaternion.Euler(0f, 0f, swing);
                legR.localRotation = Quaternion.Euler(0f, 0f, -swing);
                armL.localRotation = Quaternion.Euler(0f, 0f, -swing * 0.6f);
                bodyRoot.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(walkCycle)) * 0.08f, 0f);
                bodyRoot.localRotation = Quaternion.Euler(0f, 0f, isSprinting ? -14f : -6f);
            }
            else if (!isGrounded)
            {
                legL.localRotation = Quaternion.Euler(0f, 0f, verticalVel > 0 ? 28f : -22f);
                legR.localRotation = Quaternion.Euler(0f, 0f, verticalVel > 0 ? -18f : 20f);
                armL.localRotation = Quaternion.Euler(0f, 0f, -35f);
                bodyRoot.localPosition = Vector3.zero;
                bodyRoot.localRotation = Quaternion.Euler(0f, 0f, verticalVel > 0 ? -10f : 10f);
            }
            else
            {
                legL.localRotation = Quaternion.Lerp(legL.localRotation, Quaternion.identity, Time.deltaTime * 12f);
                legR.localRotation = Quaternion.Lerp(legR.localRotation, Quaternion.identity, Time.deltaTime * 12f);
                armL.localRotation = Quaternion.Lerp(armL.localRotation, Quaternion.identity, Time.deltaTime * 12f);
                bodyRoot.localPosition = Vector3.Lerp(bodyRoot.localPosition, new Vector3(0f, Mathf.Sin(Time.time * 2.5f) * 0.03f, 0f), Time.deltaTime * 10f);
                bodyRoot.localRotation = Quaternion.Lerp(bodyRoot.localRotation, Quaternion.identity, Time.deltaTime * 10f);
            }

            // Sword Slash animation
            if (slashAnimTimer > 0f)
            {
                slashAnimTimer -= Time.deltaTime;
                float u = 1f - Mathf.Clamp01(slashAnimTimer / 0.20f);
                float armAngle = Mathf.Lerp(115f, -95f, u);
                armR.localRotation = Quaternion.Euler(0f, 0f, armAngle);
                swordPivot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(15f, -85f, u));
                if (slashArcRenderer != null)
                {
                    float s = Mathf.Lerp(0.8f, 1.85f, u);
                    slashArcRenderer.transform.localScale = new Vector3(s, s * 0.72f, 0.1f);
                    slashArcRenderer.enabled = slashAnimTimer > 0.04f;
                }
            }
            else
            {
                armR.localRotation = Quaternion.Lerp(armR.localRotation, Quaternion.Euler(0f, 0f, 15f), Time.deltaTime * 14f);
                swordPivot.localRotation = Quaternion.Lerp(swordPivot.localRotation, Quaternion.Euler(0f, 0f, -55f), Time.deltaTime * 14f);
                if (slashArcRenderer != null) slashArcRenderer.enabled = false;
            }

            // Hurt flash
            if (hurtFlashTimer > 0f)
            {
                hurtFlashTimer -= Time.deltaTime;
                bool visible = Mathf.FloorToInt(hurtFlashTimer * 24f) % 2 == 0;
                bodyRoot.gameObject.SetActive(visible || hurtFlashTimer <= 0f);
            }
            else if (!bodyRoot.gameObject.activeSelf)
            {
                bodyRoot.gameObject.SetActive(true);
            }
        }

        private Transform CreateLimb(string name, Transform parent, Vector3 pivotPos, Vector3 size, Material mat)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = pivotPos;
            CreatePart(PrimitiveType.Cube, name + "_Mesh", pivot, new Vector3(0f, -size.y * 0.45f, 0f), size, mat);
            return pivot;
        }

        private GameObject CreatePart(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().material = mat;
            return go;
        }
    }
}
