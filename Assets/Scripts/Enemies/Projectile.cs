using UnityEngine;
using Swordigo.Core;
using Swordigo.Player;
using Swordigo.World;

namespace Swordigo.Enemies
{
    public class Projectile : MonoBehaviour
    {
        public Vector3 Velocity;
        public int Damage = 2;
        public bool IsPlayerOwned = false;
        public float LifeTime = 3.2f;
        public bool WasDeflected = false;
        public bool IsFireball = false;

        public static Projectile Spawn(Vector3 pos, Vector3 velocity, int damage, bool playerOwned, Color color, float radius = 0.36f, bool isFireball = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = playerOwned ? "PlayerBolt" : (isFireball ? "MageFireball" : "BeetleRock");
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            go.transform.localScale = Vector3.one * (radius * 2f);

            var col = go.GetComponent<SphereCollider>();
            col.isTrigger = true;

            var mat = ProceduralTextures.MakeEmissiveMaterial(isFireball ? Color.white : color, color, isFireball ? 3.5f : 2.2f);
            go.GetComponent<Renderer>().material = mat;

            if (isFireball)
            {
                // Fiery red outer halo matching Swordigo screenshot 2!
                var halo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(halo.GetComponent<Collider>());
                halo.transform.SetParent(go.transform, false);
                halo.transform.localScale = Vector3.one * 1.48f;
                halo.GetComponent<Renderer>().material = ProceduralTextures.MakeEmissiveMaterial(new Color(1f, 0.14f, 0.08f), new Color(1f, 0.08f, 0.05f), 2.8f);
            }

            var p = go.AddComponent<Projectile>();
            p.Velocity = velocity;
            p.Damage = damage;
            p.IsPlayerOwned = playerOwned;
            p.IsFireball = isFireball;
            return p;
        }

        public void Deflect(Vector3 newDir)
        {
            IsPlayerOwned = true;
            WasDeflected = true;
            Velocity = newDir.normalized * Mathf.Max(14f, Velocity.magnitude * 1.45f);
            Damage = Mathf.Max(18, GameState.Instance != null ? GameState.Instance.GetSwordDamage() * 2 : 18);
            LifeTime = 3.0f;
            GetComponent<Renderer>().material.SetColor("_EmissionColor", new Color(1f, 0.9f, 0.25f) * 3.5f);
        }

        private void Update()
        {
            LifeTime -= Time.deltaTime;
            transform.position += Velocity * Time.deltaTime;
            transform.Rotate(0f, 0f, 360f * Time.deltaTime);
            if (LifeTime <= 0f) Destroy(gameObject);
        }

        private void OnTriggerEnter(Collider other)
        {
            // Ignore self / pickups
            if (other.GetComponent<PickupItem>() != null) return;
            if (other.GetComponent<Projectile>() != null)
            {
                var otherProj = other.GetComponent<Projectile>();
                if (IsPlayerOwned != otherProj.IsPlayerOwned)
                {
                    Destroy(other.gameObject);
                    Destroy(gameObject);
                }
                return;
            }

            if (IsPlayerOwned)
            {
                var enemy = other.GetComponentInParent<EnemyBase>();
                if (enemy != null)
                {
                    bool freeze = !WasDeflected && GameState.Instance != null && GameState.Instance.MagicTrinket == TrinketType.Ice;
                    enemy.TakeDamage(Damage, Mathf.Sign(Velocity.x), freeze, false);
                    AudioSynthesizer.Play(SfxType.Hit);
                    Destroy(gameObject);
                    return;
                }

                var sw = other.GetComponent<WallSwitch>();
                if (sw != null)
                {
                    sw.Activate();
                    Destroy(gameObject);
                    return;
                }

                var pot = other.GetComponent<BreakableProp>();
                if (pot != null)
                {
                    pot.Break();
                    Destroy(gameObject);
                    return;
                }
            }
            else
            {
                var player = other.GetComponent<PlayerController>();
                if (player != null)
                {
                    player.ReceiveEnemyHit(Damage, transform.position.x);
                    Destroy(gameObject);
                    return;
                }
            }

            // Solid world hit
            if (!other.isTrigger && other.GetComponent<PlayerController>() == null && other.GetComponentInParent<EnemyBase>() == null)
            {
                Destroy(gameObject);
            }
        }
    }
}
