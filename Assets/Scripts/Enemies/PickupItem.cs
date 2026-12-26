using UnityEngine;
using Swordigo.Core;
using Swordigo.Player;

namespace Swordigo.Enemies
{
    public enum PickupType
    {
        SoulShard,
        Heart,
        MagebladeShard
    }

    public class PickupItem : MonoBehaviour
    {
        public PickupType Type = PickupType.SoulShard;
        public int Value = 1;
        private Vector3 vel;
        private float age = 0f;

        public static PickupItem Spawn(Vector3 pos, PickupType type, int value = 1)
        {
            GameObject go;
            if (type == PickupType.SoulShard)
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.transform.localScale = new Vector3(0.28f, 0.42f, 0.16f);
                go.transform.rotation = Quaternion.Euler(0f, 35f, 45f);
                go.GetComponent<Renderer>().material = ProceduralTextures.MakeEmissiveMaterial(new Color(0.2f, 0.7f, 1f), new Color(0.35f, 0.85f, 1f), 2.2f);
            }
            else if (type == PickupType.Heart)
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.transform.localScale = new Vector3(0.38f, 0.34f, 0.25f);
                go.GetComponent<Renderer>().material = ProceduralTextures.MakeEmissiveMaterial(new Color(0.95f, 0.12f, 0.14f), new Color(1f, 0.18f, 0.2f), 1.8f);
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.transform.localScale = new Vector3(0.42f, 0.88f, 0.20f);
                go.GetComponent<Renderer>().material = ProceduralTextures.MakeEmissiveMaterial(new Color(0.45f, 0.95f, 1f), new Color(1f, 0.85f, 0.2f), 3.2f);
            }

            go.name = "Pickup_" + type;
            go.transform.position = new Vector3(pos.x, pos.y + 0.5f, 0f);
            var col = go.GetComponent<Collider>();
            col.isTrigger = true;

            var item = go.AddComponent<PickupItem>();
            item.Type = type;
            item.Value = value;
            item.vel = new Vector3(Random.Range(-2.5f, 2.5f), Random.Range(4.0f, 6.2f), 0f);
            return item;
        }

        private void Update()
        {
            age += Time.deltaTime;
            transform.Rotate(0f, 180f * Time.deltaTime, 0f);

            // Magnetize toward player after short bounce
            if (age > 0.35f && PlayerController.Instance != null)
            {
                Vector3 p = PlayerController.Instance.transform.position + Vector3.up * 0.9f;
                float d = Vector3.Distance(transform.position, p);
                if (d < 4.5f)
                {
                    transform.position = Vector3.MoveTowards(transform.position, p, 12f * Time.deltaTime);
                    return;
                }
            }

            // Simple bounce gravity
            vel.y -= 18f * Time.deltaTime;
            Vector3 next = transform.position + vel * Time.deltaTime;
            if (Physics.Linecast(transform.position, next - Vector3.up * 0.25f, out var hit, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponent<PlayerController>() == null && hit.collider.GetComponentInParent<EnemyBase>() == null)
                {
                    vel.y = Mathf.Abs(vel.y) * 0.3f;
                    vel.x *= 0.6f;
                    next.y = hit.point.y + 0.32f;
                }
            }
            transform.position = next;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponent<PlayerController>() == null) return;
            if (GameState.Instance == null) return;

            if (Type == PickupType.SoulShard)
            {
                GameState.Instance.AddShards(Value);
                AudioSynthesizer.Play(SfxType.ShardPickup);
            }
            else if (Type == PickupType.Heart)
            {
                GameState.Instance.Heal(Value);
                AudioSynthesizer.Play(SfxType.Heal);
            }
            else if (Type == PickupType.MagebladeShard)
            {
                GameState.Instance.MagebladeShards++;
                AudioSynthesizer.Play(SfxType.LevelUp);
                GameState.Instance.Toast($"Collected Mageblade Shard #{GameState.Instance.MagebladeShards}!");
                if (GameState.Instance.MagebladeShards >= 2)
                {
                    GameState.Instance.EquipSwordIfBetter(7); // Reforge The Mageblade!
                }
            }
            Destroy(gameObject);
        }
    }
}
