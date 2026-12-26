using System.Collections;
using UnityEngine;
using Swordigo.Core;
using Swordigo.Enemies;
using Swordigo.World;

namespace Swordigo.Player
{
    public class SpellCaster : MonoBehaviour
    {
        private PlayerController player;
        private LineRenderer graspLine;

        private void Awake()
        {
            player = GetComponent<PlayerController>();
            var lineGo = new GameObject("GraspLine");
            lineGo.transform.SetParent(transform, false);
            graspLine = lineGo.AddComponent<LineRenderer>();
            graspLine.startWidth = 0.14f;
            graspLine.endWidth = 0.08f;
            graspLine.positionCount = 2;
            graspLine.material = ProceduralTextures.MakeEmissiveMaterial(new Color(0.85f, 0.35f, 1f), new Color(0.95f, 0.3f, 1f), 3.0f);
            graspLine.enabled = false;
        }

        public void CastEquippedSpell()
        {
            if (GameState.Instance == null) return;
            var type = GameState.Instance.EquippedSpell;
            var data = SwordigoDatabase.GetSpell(type);

            switch (type)
            {
                case SpellType.MagicBolt:
                    if (!GameState.Instance.ConsumeEnergy(data.EnergyCost)) return;
                    CastMagicBolt();
                    break;
                case SpellType.MagicBomb:
                    if (!GameState.Instance.ConsumeEnergy(data.EnergyCost)) return;
                    CastMagicBomb();
                    break;
                case SpellType.DragonsGrasp:
                    if (!GameState.Instance.ConsumeEnergy(data.EnergyCost)) return;
                    CastDragonsGrasp();
                    break;
                case SpellType.DimensionRift:
                    if (!GameState.Instance.DimensionRiftActive)
                    {
                        if (!GameState.Instance.ConsumeEnergy(data.EnergyCost)) return;
                        GameState.Instance.SetDimensionRift(true);
                    }
                    else
                    {
                        GameState.Instance.SetDimensionRift(false);
                    }
                    break;
            }
        }

        private void CastMagicBolt()
        {
            AudioSynthesizer.Play(SfxType.MagicBolt);
            float dir = player.FacingSign;
            Vector3 spawn = transform.position + new Vector3(dir * 0.9f, 0.95f, 0f);
            int baseDmg = Mathf.RoundToInt(14 * GameState.Instance.GetSpellDamageMultiplier());
            Color col = GameState.Instance.MagicTrinket == TrinketType.Fire ? new Color(1f, 0.45f, 0.12f) :
                        GameState.Instance.MagicTrinket == TrinketType.Ice ? new Color(0.35f, 0.95f, 1f) :
                        new Color(0.25f, 0.88f, 1f);
            Projectile.Spawn(spawn, new Vector3(dir * 16f, 0f, 0f), baseDmg, true, col, 0.34f);
        }

        private void CastMagicBomb()
        {
            AudioSynthesizer.Play(SfxType.BombThrow);
            var bombGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bombGo.name = "MagicBomb";
            bombGo.transform.position = transform.position + new Vector3(player.FacingSign * 0.8f, 1.1f, 0f);
            bombGo.transform.localScale = Vector3.one * 0.56f;
            bombGo.GetComponent<Renderer>().material = ProceduralTextures.MakeEmissiveMaterial(new Color(0.2f, 0.55f, 1f), new Color(0.35f, 0.7f, 1f), 2.2f);
            var bomb = bombGo.AddComponent<MagicBombEntity>();
            bomb.Damage = Mathf.RoundToInt(32 * GameState.Instance.GetSpellDamageMultiplier());
            bomb.Launch(new Vector3(player.FacingSign * 9.5f, 6.0f, 0f));
        }

        private void CastDragonsGrasp()
        {
            AudioSynthesizer.Play(SfxType.Grapple);
            Vector3 origin = transform.position + Vector3.up * 1.0f;
            float bestDist = 11.5f;
            Transform bestTarget = null;
            bool isBlob = false;

            // Check Grapple Blobs first
            foreach (var blob in Object.FindObjectsByType<GrappleBlob>(FindObjectsSortMode.None))
            {
                float d = Vector3.Distance(origin, blob.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestTarget = blob.transform;
                    isBlob = true;
                }
            }

            // Otherwise target nearest Enemy to pull!
            if (bestTarget == null)
            {
                foreach (var enemy in Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
                {
                    float d = Vector3.Distance(origin, enemy.transform.position);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        bestTarget = enemy.transform;
                        isBlob = false;
                    }
                }
            }

            if (bestTarget != null)
            {
                StartCoroutine(ShowGraspBeam(origin, bestTarget.position));
                if (isBlob)
                {
                    player.StartGrapple(bestTarget.position - Vector3.up * 0.8f);
                }
                else
                {
                    var enemy = bestTarget.GetComponent<EnemyBase>();
                    if (enemy != null)
                    {
                        int dmg = Mathf.RoundToInt(10 * GameState.Instance.GetSpellDamageMultiplier());
                        bool freeze = GameState.Instance.MagicTrinket == TrinketType.Ice;
                        enemy.TakeDamage(dmg, -Mathf.Sign(enemy.transform.position.x - transform.position.x), freeze, false);
                        enemy.PullToward(transform.position + new Vector3(player.FacingSign * 1.8f, 0.2f, 0f));
                    }
                }
            }
            else
            {
                StartCoroutine(ShowGraspBeam(origin, origin + new Vector3(player.FacingSign * 6.5f, 0.5f, 0f)));
            }
        }

        private IEnumerator ShowGraspBeam(Vector3 start, Vector3 end)
        {
            graspLine.enabled = true;
            float t = 0.22f;
            while (t > 0f)
            {
                t -= Time.deltaTime;
                graspLine.SetPosition(0, transform.position + Vector3.up * 1.0f);
                graspLine.SetPosition(1, end);
                yield return null;
            }
            graspLine.enabled = false;
        }
    }

    public class MagicBombEntity : MonoBehaviour
    {
        public int Damage = 32;
        private Vector3 vel;
        private float fuse = 1.65f;
        private bool exploded = false;

        public void Launch(Vector3 initialVel)
        {
            vel = initialVel;
        }

        private void Update()
        {
            if (exploded) return;
            fuse -= Time.deltaTime;

            // Simple bouncy physics
            vel.y -= 24f * Time.deltaTime;
            Vector3 next = transform.position + vel * Time.deltaTime;
            if (Physics.Linecast(transform.position, next, out var hit, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponent<PlayerController>() == null)
                {
                    vel.y = Mathf.Abs(vel.y) * 0.45f;
                    vel.x *= 0.65f;
                    next = hit.point + hit.normal * 0.3f;
                }
            }
            transform.position = next;

            // Pulse faster as fuse runs out
            float pulse = 0.55f + Mathf.Sin(Time.time * (fuse < 0.6f ? 32f : 12f)) * 0.08f;
            transform.localScale = Vector3.one * pulse;

            if (fuse <= 0f) Explode();
        }

        private void Explode()
        {
            exploded = true;
            AudioSynthesizer.Play(SfxType.BombExplode);
            CameraController.Instance?.Shake(0.32f, 0.28f);

            // Explosion ring VFX
            var blast = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(blast.GetComponent<Collider>());
            blast.transform.position = transform.position;
            blast.transform.localScale = Vector3.one * 3.8f;
            blast.GetComponent<Renderer>().material = ProceduralTextures.MakeEmissiveMaterial(new Color(0.35f, 0.72f, 1f), new Color(0.4f, 0.8f, 1f), 3.5f);
            Destroy(blast, 0.22f);

            Collider[] hits = Physics.OverlapSphere(transform.position, 3.6f);
            foreach (var col in hits)
            {
                var barrier = col.GetComponent<CrackedBarrier>();
                if (barrier != null) barrier.Shatter();

                var pot = col.GetComponent<BreakableProp>();
                if (pot != null) pot.Break();

                var enemy = col.GetComponentInParent<EnemyBase>();
                if (enemy != null)
                {
                    float dir = Mathf.Sign(enemy.transform.position.x - transform.position.x);
                    enemy.TakeDamage(Damage, dir, false, false);
                }
            }

            Destroy(gameObject);
        }
    }
}
