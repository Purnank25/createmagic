using System.Collections;
using UnityEngine;
using Swordigo.Core;
using Swordigo.Player;

namespace Swordigo.Enemies
{
    public class EnemyBase : MonoBehaviour
    {
        public string EnemyName = "Enemy";
        public int Level = 1;
        public int MaxHP = 20;
        public int CurrentHP = 20;
        public int ContactDamage = 1;
        public int XPReward = 14;
        public int ShardReward = 5;
        public bool IsBoss = false;
        public string BossId = "";

        protected float freezeTimer = 0f;
        protected float knockbackVelX = 0f;
        protected float actionTimer = 0f;
        protected Vector3 homePos;
        protected Renderer[] renderers;
        private bool isDead = false;

        protected virtual void Start()
        {
            CurrentHP = MaxHP;
            homePos = transform.position;
            renderers = GetComponentsInChildren<Renderer>();
        }

        protected virtual void Update()
        {
            if (isDead) return;
            if (PlayerController.Instance != null && PlayerController.Instance.IsPausedByUI) return;

            if (freezeTimer > 0f)
            {
                freezeTimer -= Time.deltaTime;
                SetTint(new Color(0.45f, 0.85f, 1f));
                return;
            }

            if (Mathf.Abs(knockbackVelX) > 0.1f)
            {
                transform.position += new Vector3(knockbackVelX * Time.deltaTime, 0f, 0f);
                knockbackVelX = Mathf.Lerp(knockbackVelX, 0f, Time.deltaTime * 10f);
            }

            UpdateAI();
        }

        protected virtual void UpdateAI() { }

        public virtual void TakeDamage(int amount, float hitDirX, bool freeze, bool isMelee)
        {
            if (isDead) return;
            CurrentHP = Mathf.Max(0, CurrentHP - amount);
            knockbackVelX = hitDirX * (IsBoss ? 2.0f : 6.0f);

            if (freeze) ApplyFreeze(2.2f);
            else StartCoroutine(FlashRed());

            AudioSynthesizer.Play(SfxType.Hit);
            DamageNumber.Spawn(transform.position, amount, new Color(1f, 0.86f, 0.15f));

            GameState.Instance?.SetTargetEnemy(EnemyName, Level, CurrentHP / (float)Mathf.Max(1, MaxHP));

            if (CurrentHP <= 0) Die();
        }

        public void ApplyFreeze(float duration)
        {
            freezeTimer = Mathf.Max(freezeTimer, duration);
        }

        public void PullToward(Vector3 target)
        {
            if (IsBoss) return;
            transform.position = Vector3.MoveTowards(transform.position, new Vector3(target.x, transform.position.y, 0f), 3.6f);
        }

        private IEnumerator FlashRed()
        {
            SetTint(new Color(1f, 0.35f, 0.35f));
            yield return new WaitForSeconds(0.10f);
            if (!isDead && freezeTimer <= 0f) SetTint(Color.white);
        }

        protected void SetTint(Color c)
        {
            if (renderers == null) return;
            foreach (var r in renderers)
            {
                if (r != null && r.material != null && r.material.HasProperty("_EmissionColor"))
                {
                    if (c == Color.white)
                    {
                        r.material.SetColor("_EmissionColor", Color.black);
                    }
                    else
                    {
                        r.material.EnableKeyword("_EMISSION");
                        r.material.SetColor("_EmissionColor", c * 0.45f);
                    }
                }
            }
        }

        protected virtual void Die()
        {
            if (isDead) return;
            isDead = true;
            AudioSynthesizer.Play(SfxType.EnemyDie);
            GameState.Instance?.AddXP(XPReward);

            int shards = Mathf.Max(1, ShardReward);
            int dropCount = IsBoss ? 10 : Mathf.Min(4, shards);
            int perShard = Mathf.Max(1, shards / dropCount);
            for (int i = 0; i < dropCount; i++)
            {
                PickupItem.Spawn(transform.position, PickupType.SoulShard, perShard);
            }

            if (Random.value < 0.35f || IsBoss)
            {
                PickupItem.Spawn(transform.position, PickupType.Heart, 2);
            }

            if (IsBoss && !string.IsNullOrEmpty(BossId) && GameState.Instance != null)
            {
                GameState.Instance.DefeatedBosses.Add(BossId);
                PickupItem.Spawn(transform.position, PickupType.MagebladeShard, 1);
                GameState.Instance.Toast($"Defeated {EnemyName}!");

                if (BossId == "master_of_chaos")
                {
                    GrimoireSystem.Instance?.TriggerEpilogue();
                }
                else if (BossId == "corruptor_1")
                {
                    GameState.Instance.MagebladeShards = Mathf.Max(GameState.Instance.MagebladeShards, 1);
                }
                else if (BossId == "overseer_2")
                {
                    GameState.Instance.MagebladeShards = Mathf.Max(GameState.Instance.MagebladeShards, 2);
                }
                else if (BossId == "flame_boss_3")
                {
                    GameState.Instance.MagebladeShards = Mathf.Max(GameState.Instance.MagebladeShards, 3);
                    GrimoireSystem.Instance?.SetQuest(QuestId.Q07_SnowyPeaks);
                }
                else if (BossId == "dwarven_king_4")
                {
                    GameState.Instance.MagebladeShards = Mathf.Max(GameState.Instance.MagebladeShards, 4);
                    GrimoireSystem.Instance?.SetQuest(QuestId.Q09_ChambersOfPower);
                }
            }

            Destroy(gameObject);
        }

        protected virtual void OnTriggerStay(Collider other)
        {
            if (isDead) return;
            var player = other.GetComponent<PlayerController>();
            if (player != null && ContactDamage > 0)
            {
                player.ReceiveEnemyHit(ContactDamage, transform.position.x, this);
            }
        }
    }
}
