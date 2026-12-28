using UnityEngine;
using Swordigo.Core;
using Swordigo.Player;

namespace Swordigo.Enemies
{
    /// <summary>
    /// Iconic Swordigo enemies matching the screenshots & GDD:
    /// Bush Beetle (Lv 2), Grasswalker, Mage (Lv 10), Skeleton,
    /// Dual-Bladed Corruptor (Boss 1), The Overseer (Boss 2).
    /// </summary>
    public class BushBeetleEnemy : EnemyBase
    {
        private float baseY;

        protected override void Start()
        {
            EnemyName = "Bush Beetle";
            Level = 2;
            MaxHP = 22;
            ContactDamage = 1;
            XPReward = 18;
            ShardReward = 6;
            base.Start();
            baseY = transform.position.y;
            BuildMesh();
        }

        private void BuildMesh()
        {
            var bodyMat = ProceduralTextures.MakeLitMaterial(new Color(0.54f, 0.72f, 0.36f), null, 0.15f);
            var eyeMat = ProceduralTextures.MakeLitMaterial(new Color(0.95f, 0.25f, 0.16f), null, 0.3f);
            var spikeMat = ProceduralTextures.MakeLitMaterial(new Color(0.86f, 0.76f, 0.60f), null, 0.1f);
            var leafMat = ProceduralTextures.MakeLitMaterial(new Color(0.32f, 0.66f, 0.22f), null, 0.1f);

            var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(transform, false);
            body.transform.localScale = new Vector3(1.55f, 1.32f, 1.25f);
            body.GetComponent<Renderer>().material = bodyMat;

            // Spikes
            Vector3[] dirs = { Vector3.left, Vector3.right, new Vector3(-0.7f, 0.7f, 0f), new Vector3(0.7f, 0.7f, 0f) };
            foreach (var d in dirs)
            {
                var sp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(sp.GetComponent<Collider>());
                sp.transform.SetParent(transform, false);
                sp.transform.localPosition = d * 0.85f;
                sp.transform.localScale = new Vector3(0.32f, 0.32f, 0.32f);
                sp.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                sp.GetComponent<Renderer>().material = spikeMat;
            }

            // Top foliage crown matching screenshot 1!
            for (int i = -1; i <= 1; i++)
            {
                var leaf = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(leaf.GetComponent<Collider>());
                leaf.transform.SetParent(transform, false);
                leaf.transform.localPosition = new Vector3(i * 0.45f, 0.92f, 0f);
                leaf.transform.localScale = new Vector3(0.78f, 0.22f, 0.35f);
                leaf.transform.localRotation = Quaternion.Euler(0f, 0f, -i * 28f);
                leaf.GetComponent<Renderer>().material = leafMat;
            }

            // Spots / eyes facing forward
            var e1 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(e1.GetComponent<Collider>());
            e1.transform.SetParent(transform, false);
            e1.transform.localPosition = new Vector3(-0.28f, 0.1f, -0.58f);
            e1.transform.localScale = Vector3.one * 0.28f;
            e1.GetComponent<Renderer>().material = eyeMat;

            var e2 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(e2.GetComponent<Collider>());
            e2.transform.SetParent(transform, false);
            e2.transform.localPosition = new Vector3(0.28f, 0.1f, -0.58f);
            e2.transform.localScale = Vector3.one * 0.28f;
            e2.GetComponent<Renderer>().material = eyeMat;

            var col = gameObject.AddComponent<SphereCollider>();
            col.radius = 0.85f;
            col.isTrigger = true;
            renderers = GetComponentsInChildren<Renderer>();
        }

        protected override void UpdateAI()
        {
            float hover = Mathf.Sin(Time.time * 2.8f) * 0.55f;
            transform.position = new Vector3(transform.position.x, baseY + hover, 0f);

            if (PlayerController.Instance == null) return;
            float dx = PlayerController.Instance.transform.position.x - transform.position.x;
            if (Mathf.Abs(dx) > 14f) return;

            actionTimer += Time.deltaTime;
            if (actionTimer >= 2.2f)
            {
                actionTimer = 0f;
                float dir = Mathf.Sign(dx);
                Projectile.Spawn(
                    transform.position + new Vector3(dir * 0.9f, -0.1f, 0f),
                    new Vector3(dir * 8.5f, 0f, 0f),
                    1,
                    false,
                    new Color(0.95f, 0.78f, 0.45f),
                    0.30f
                );
            }
        }
    }

    public class GrasswalkerEnemy : EnemyBase
    {
        private float patrolDir = 1f;

        protected override void Start()
        {
            EnemyName = "Grasswalker";
            Level = 1;
            MaxHP = 14;
            ContactDamage = 1;
            XPReward = 12;
            ShardReward = 4;
            base.Start();
            BuildMesh();
        }

        private void BuildMesh()
        {
            var shellMat = ProceduralTextures.MakeLitMaterial(new Color(0.28f, 0.75f, 0.18f), null, 0.2f);
            var legMat = ProceduralTextures.MakeLitMaterial(new Color(0.45f, 0.28f, 0.10f), null, 0.1f);
            var eyeMat = ProceduralTextures.MakeLitMaterial(Color.yellow, null, 0.4f);

            var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(transform, false);
            body.transform.localPosition = new Vector3(0f, 0.48f, 0f);
            body.transform.localScale = new Vector3(1.1f, 0.78f, 0.85f);
            body.GetComponent<Renderer>().material = shellMat;

            for (int i = -1; i <= 1; i += 2)
            {
                var leg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(leg.GetComponent<Collider>());
                leg.transform.SetParent(transform, false);
                leg.transform.localPosition = new Vector3(i * 0.45f, 0.2f, 0f);
                leg.transform.localScale = new Vector3(0.22f, 0.42f, 0.22f);
                leg.GetComponent<Renderer>().material = legMat;
            }

            var eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(eye.GetComponent<Collider>());
            eye.transform.SetParent(transform, false);
            eye.transform.localPosition = new Vector3(0.32f, 0.62f, -0.32f);
            eye.transform.localScale = Vector3.one * 0.18f;
            eye.GetComponent<Renderer>().material = eyeMat;

            var col = gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.45f, 0f);
            col.size = new Vector3(1.1f, 0.9f, 0.85f);
            col.isTrigger = true;
            renderers = GetComponentsInChildren<Renderer>();
        }

        protected override void UpdateAI()
        {
            // Keep Grasswalker strictly grounded & turn back at ledges so it never floats in mid-air!
            Vector3 probe = new Vector3(transform.position.x + patrolDir * 0.65f, transform.position.y + 1.8f, 0f);
            if (Physics.Raycast(probe, Vector3.down, out var aheadHit, 4.5f, ~0, QueryTriggerInteraction.Ignore))
            {
                transform.position = new Vector3(transform.position.x + patrolDir * 2.5f * Time.deltaTime, aheadHit.point.y, 0f);
            }
            else
            {
                patrolDir *= -1f;
            }
            if (Physics.Raycast(new Vector3(transform.position.x, transform.position.y + 1.8f, 0f), Vector3.down, out var curHit, 6.0f, ~0, QueryTriggerInteraction.Ignore))
            {
                transform.position = new Vector3(transform.position.x, curHit.point.y, 0f);
            }

            if (transform.position.x > homePos.x + 3.2f) patrolDir = -1f;
            if (transform.position.x < homePos.x - 3.2f) patrolDir = 1f;
            transform.rotation = Quaternion.Euler(0f, patrolDir >= 0f ? 0f : 180f, 0f);
        }
    }

    public class MageEnemy : EnemyBase
    {
        protected override void Start()
        {
            EnemyName = "Mage";
            Level = 10;
            MaxHP = 36;
            ContactDamage = 2;
            XPReward = 35;
            ShardReward = 12;
            base.Start();
            BuildMesh();
        }

        private void BuildMesh()
        {
            var realMage = Swordigo.World.ExactApkSceneLoader.InstantiatePodModel("varimage_green", transform);
            if (realMage != null)
            {
                realMage.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
                var rCol = gameObject.AddComponent<BoxCollider>();
                rCol.center = new Vector3(0f, 0.9f, 0f);
                rCol.size = new Vector3(1.05f, 1.85f, 0.95f);
                rCol.isTrigger = true;
                renderers = GetComponentsInChildren<Renderer>();
                return;
            }

            // Hooded green-and-gold robe mage matching Swordigo screenshot 2!
            var robeMat = ProceduralTextures.MakeLitMaterial(new Color(0.08f, 0.56f, 0.12f), null, 0.15f);
            var goldMat = ProceduralTextures.MakeLitMaterial(new Color(0.95f, 0.78f, 0.15f), null, 0.3f);
            var darkMat = ProceduralTextures.MakeLitMaterial(new Color(0.04f, 0.04f, 0.04f), null, 0.1f);

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(transform, false);
            body.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            body.transform.localScale = new Vector3(0.95f, 1.3f, 0.95f);
            body.GetComponent<Renderer>().material = robeMat;

            var trim = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(trim.GetComponent<Collider>());
            trim.transform.SetParent(transform, false);
            trim.transform.localPosition = new Vector3(0f, 0.18f, 0f);
            trim.transform.localScale = new Vector3(1.04f, 0.22f, 1.04f);
            trim.GetComponent<Renderer>().material = goldMat;

            var hood = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(hood.GetComponent<Collider>());
            hood.transform.SetParent(transform, false);
            hood.transform.localPosition = new Vector3(0.1f, 1.48f, 0f);
            hood.transform.localScale = new Vector3(1.1f, 0.68f, 0.95f);
            hood.transform.localRotation = Quaternion.Euler(0f, 0f, 14f);
            hood.GetComponent<Renderer>().material = robeMat;

            var hoodGold = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(hoodGold.GetComponent<Collider>());
            hoodGold.transform.SetParent(transform, false);
            hoodGold.transform.localPosition = new Vector3(-0.35f, 1.28f, 0f);
            hoodGold.transform.localScale = new Vector3(0.16f, 0.62f, 0.85f);
            hoodGold.GetComponent<Renderer>().material = goldMat;

            var faceVoid = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(faceVoid.GetComponent<Collider>());
            faceVoid.transform.SetParent(transform, false);
            faceVoid.transform.localPosition = new Vector3(-0.42f, 1.12f, 0f);
            faceVoid.transform.localScale = new Vector3(0.18f, 0.42f, 0.52f);
            faceVoid.GetComponent<Renderer>().material = darkMat;

            var col = gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.9f, 0f);
            col.size = new Vector3(1.05f, 1.85f, 0.95f);
            col.isTrigger = true;
            renderers = GetComponentsInChildren<Renderer>();
        }

        protected override void UpdateAI()
        {
            if (PlayerController.Instance == null) return;
            float dx = PlayerController.Instance.transform.position.x - transform.position.x;
            float face = dx >= 0 ? -1f : 1f;
            transform.rotation = Quaternion.Euler(0f, face >= 0f ? 0f : 180f, 0f);

            if (Mathf.Abs(dx) > 16f) return;

            actionTimer += Time.deltaTime;
            if (actionTimer >= 2.0f)
            {
                actionTimer = 0f;
                float dir = Mathf.Sign(dx);
                Projectile.Spawn(
                    transform.position + new Vector3(dir * 0.95f, 0.95f, 0f),
                    new Vector3(dir * 9.5f, 0f, 0f),
                    2,
                    false,
                    new Color(1f, 0.18f, 0.10f),
                    0.40f,
                    true // Fiery glowing fireball!
                );
            }
        }
    }

    public class SkeletonEnemy : EnemyBase
    {
        protected override void Start()
        {
            EnemyName = "Skeleton";
            Level = 4;
            MaxHP = 28;
            ContactDamage = 1;
            XPReward = 22;
            ShardReward = 8;
            base.Start();
            BuildMesh();
        }

        private void BuildMesh()
        {
            var boneMat = ProceduralTextures.MakeLitMaterial(Color.white, ProceduralTextures.LoadApkTexture("skeleton_2x") ?? null, 0.15f);
            if (boneMat.mainTexture == null) boneMat.color = new Color(0.92f, 0.90f, 0.82f);
            var eyeMat = ProceduralTextures.MakeLitMaterial(new Color(0.95f, 0.15f, 0.15f), null, 0.4f);

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(transform, false);
            body.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            body.transform.localScale = new Vector3(0.48f, 0.88f, 0.42f);
            body.GetComponent<Renderer>().material = boneMat;

            var skull = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(skull.GetComponent<Collider>());
            skull.transform.SetParent(transform, false);
            skull.transform.localPosition = new Vector3(0f, 1.38f, 0f);
            skull.transform.localScale = new Vector3(0.52f, 0.48f, 0.48f);
            skull.GetComponent<Renderer>().material = boneMat;

            var eye = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(eye.GetComponent<Collider>());
            eye.transform.SetParent(transform, false);
            eye.transform.localPosition = new Vector3(0.27f, 1.42f, 0f);
            eye.transform.localScale = new Vector3(0.06f, 0.12f, 0.28f);
            eye.GetComponent<Renderer>().material = eyeMat;

            var col = gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.85f, 0f);
            col.size = new Vector3(0.8f, 1.7f, 0.8f);
            col.isTrigger = true;
            renderers = GetComponentsInChildren<Renderer>();
        }

        protected override void UpdateAI()
        {
            if (PlayerController.Instance == null) return;
            float dx = PlayerController.Instance.transform.position.x - transform.position.x;
            if (Mathf.Abs(dx) > 9.5f) return;
            float dir = Mathf.Sign(dx);
            transform.rotation = Quaternion.Euler(0f, dir >= 0f ? 0f : 180f, 0f);
            if (Mathf.Abs(dx) > 1.0f)
            {
                Vector3 probe = new Vector3(transform.position.x + dir * 0.6f, transform.position.y + 1.8f, 0f);
                if (Physics.Raycast(probe, Vector3.down, out var hit, 4.5f, ~0, QueryTriggerInteraction.Ignore))
                {
                    transform.position = new Vector3(transform.position.x + dir * 3.1f * Time.deltaTime, hit.point.y, 0f);
                }
            }
        }
    }

    /// <summary>
    /// Major Boss 1: Dual-Bladed Corruptor (Phase 1 Stone Golem -> Phase 2 Corruptor!)
    /// Drops Mageblade Shard #1.
    /// </summary>
    public class CorruptorBoss : EnemyBase
    {
        private bool phase2 = false;
        private Renderer shellRenderer;

        protected override void Start()
        {
            EnemyName = "Dual-Bladed Corruptor";
            Level = 8;
            MaxHP = 120;
            ContactDamage = 2;
            XPReward = 140;
            ShardReward = 65;
            IsBoss = true;
            BossId = "corruptor_1";
            base.Start();
            BuildMesh();
        }

        private void BuildMesh()
        {
            var realBoss = Swordigo.World.ExactApkSceneLoader.InstantiatePodModel("boss1_woodform", transform);
            if (realBoss != null)
            {
                realBoss.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
                var bCol = gameObject.AddComponent<BoxCollider>();
                bCol.center = new Vector3(0f, 1.3f, 0f);
                bCol.size = new Vector3(1.75f, 2.6f, 1.25f);
                bCol.isTrigger = true;
                renderers = GetComponentsInChildren<Renderer>();
                shellRenderer = renderers.Length > 0 ? renderers[0] : null;
                return;
            }

            var golemMat = ProceduralTextures.MakeLitMaterial(Color.white, ProceduralTextures.LoadApkTexture("boss1_woodform_2x") ?? ProceduralTextures.GetStoneFloorTexture(), 0.2f);
            var eyeMat = ProceduralTextures.MakeEmissiveMaterial(new Color(1f, 0.12f, 0.12f), new Color(1f, 0.1f, 0.1f), 3.0f);

            var shell = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(shell.GetComponent<Collider>());
            shell.transform.SetParent(transform, false);
            shell.transform.localPosition = new Vector3(0f, 1.35f, 0f);
            shell.transform.localScale = new Vector3(1.65f, 2.5f, 1.25f);
            shellRenderer = shell.GetComponent<Renderer>();
            shellRenderer.material = golemMat;

            var visor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(visor.GetComponent<Collider>());
            visor.transform.SetParent(transform, false);
            visor.transform.localPosition = new Vector3(-0.84f, 1.9f, 0f);
            visor.transform.localScale = new Vector3(0.12f, 0.28f, 0.92f);
            visor.GetComponent<Renderer>().material = eyeMat;

            var col = gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.3f, 0f);
            col.size = new Vector3(1.75f, 2.6f, 1.25f);
            col.isTrigger = true;
            renderers = GetComponentsInChildren<Renderer>();
        }

        protected override void UpdateAI()
        {
            if (PlayerController.Instance == null) return;
            float dx = PlayerController.Instance.transform.position.x - transform.position.x;
            float dir = Mathf.Sign(dx);
            transform.rotation = Quaternion.Euler(0f, -dir >= 0f ? 0f : 180f, 0f);

            if (!phase2 && CurrentHP <= MaxHP / 2)
            {
                phase2 = true;
                shellRenderer.material = ProceduralTextures.MakeEmissiveMaterial(new Color(0.28f, 0.06f, 0.10f), new Color(0.95f, 0.12f, 0.16f), 1.4f);
                GameState.Instance?.Toast("Phase 2! The Dual-Bladed Corruptor breaks free!");
            }

            // Pace toward player
            float speed = phase2 ? 4.2f : 2.1f;
            if (Mathf.Abs(dx) > 2.2f)
            {
                transform.position += new Vector3(dir * speed * Time.deltaTime, 0f, 0f);
            }

            actionTimer += Time.deltaTime;
            if (actionTimer >= (phase2 ? 1.4f : 2.1f))
            {
                actionTimer = 0f;
                Projectile.Spawn(
                    transform.position + new Vector3(dir * 1.15f, 1.4f, 0f),
                    new Vector3(dir * (phase2 ? 12f : 9f), 0f, 0f),
                    2,
                    false,
                    new Color(1f, 0.16f, 0.14f),
                    0.44f,
                    true
                );
            }
        }
    }

    /// <summary>
    /// Major Boss 2: The Overseer (Floating Mage casting fireballs!)
    /// Drops Mageblade Shard #2.
    /// </summary>
    public class OverseerBoss : EnemyBase
    {
        protected override void Start()
        {
            EnemyName = "The Overseer";
            Level = 14;
            MaxHP = 150;
            ContactDamage = 2;
            XPReward = 180;
            ShardReward = 90;
            IsBoss = true;
            BossId = "overseer_2";
            base.Start();
            BuildMesh();
        }

        private void BuildMesh()
        {
            var realOverseer = Swordigo.World.ExactApkSceneLoader.InstantiatePodModel("varimage_red", transform);
            if (realOverseer != null)
            {
                realOverseer.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
                var oCol = gameObject.AddComponent<BoxCollider>();
                oCol.center = new Vector3(0f, 1.25f, 0f);
                oCol.size = new Vector3(1.5f, 2.4f, 1.1f);
                oCol.isTrigger = true;
                renderers = GetComponentsInChildren<Renderer>();
                return;
            }

            var robeMat = ProceduralTextures.MakeEmissiveMaterial(new Color(0.32f, 0.12f, 0.56f), new Color(0.55f, 0.2f, 0.9f), 0.7f);
            var goldMat = ProceduralTextures.MakeLitMaterial(new Color(0.95f, 0.80f, 0.20f), null, 0.4f);

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(transform, false);
            body.transform.localPosition = new Vector3(0f, 1.15f, 0f);
            body.transform.localScale = new Vector3(1.4f, 2.2f, 1.1f);
            body.GetComponent<Renderer>().material = robeMat;

            var crown = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(crown.GetComponent<Collider>());
            crown.transform.SetParent(transform, false);
            crown.transform.localPosition = new Vector3(0f, 2.45f, 0f);
            crown.transform.localScale = new Vector3(1.1f, 0.45f, 0.95f);
            crown.GetComponent<Renderer>().material = goldMat;

            var col = gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.25f, 0f);
            col.size = new Vector3(1.5f, 2.4f, 1.1f);
            col.isTrigger = true;
            renderers = GetComponentsInChildren<Renderer>();
        }

        protected override void UpdateAI()
        {
            float hoverY = homePos.y + Mathf.Sin(Time.time * 2.2f) * 1.4f;
            float hoverX = homePos.x + Mathf.Cos(Time.time * 0.9f) * 3.8f;
            transform.position = new Vector3(hoverX, hoverY, 0f);

            if (PlayerController.Instance == null) return;
            float dx = PlayerController.Instance.transform.position.x - transform.position.x;

            actionTimer += Time.deltaTime;
            if (actionTimer >= 1.55f)
            {
                actionTimer = 0f;
                Vector3 dir = (PlayerController.Instance.transform.position + Vector3.up * 0.9f - (transform.position + Vector3.up * 1.1f)).normalized;
                Projectile.Spawn(transform.position + dir * 1.1f + Vector3.up * 1.0f, dir * 10.5f, 2, false, new Color(1f, 0.25f, 0.1f), 0.42f, true);
            }
        }
    }
}
