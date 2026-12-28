using System;
using UnityEngine;
using Swordigo.Core;
using Swordigo.Enemies;
using Swordigo.Player;

namespace Swordigo.World
{
    public class BreakableProp : MonoBehaviour
    {
        public bool DropHeartChance = true;
        private bool broken = false;

        public void Break()
        {
            if (broken) return;
            broken = true;
            AudioSynthesizer.Play(SfxType.PotBreak);
            int count = UnityEngine.Random.Range(1, 4);
            for (int i = 0; i < count; i++)
            {
                PickupItem.Spawn(transform.position, PickupType.SoulShard, 1);
            }
            if (DropHeartChance && UnityEngine.Random.value < 0.25f)
            {
                PickupItem.Spawn(transform.position, PickupType.Heart, 2);
            }
            Destroy(gameObject);
        }
    }

    public class HealingFountain : MonoBehaviour
    {
        private float healCooldown = 0f;
        private float dropletTimer = 0f;

        private void Update()
        {
            if (healCooldown > 0f) healCooldown -= Time.deltaTime;
            dropletTimer += Time.deltaTime;
            if (dropletTimer >= 0.16f)
            {
                dropletTimer = 0f;
                var drop = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(drop.GetComponent<Collider>());
                drop.transform.position = transform.position + new Vector3(UnityEngine.Random.Range(-0.22f, 0.22f), 1.35f, 0f);
                drop.transform.localScale = Vector3.one * 0.16f;
                drop.GetComponent<Renderer>().material = ProceduralTextures.MakeEmissiveMaterial(new Color(0.25f, 0.72f, 1f), new Color(0.3f, 0.85f, 1f), 2.2f);
                Destroy(drop, 0.45f);
            }
        }

        private void OnTriggerStay(Collider other)
        {
            if (healCooldown > 0f) return;
            if (other.GetComponent<PlayerController>() == null) return;
            if (GameState.Instance != null && (GameState.Instance.CurrentHP < GameState.Instance.MaxHP || GameState.Instance.CurrentEnergy < GameState.Instance.MaxEnergy))
            {
                GameState.Instance.FullRestore();
                GameState.Instance.Toast("Restored full Health & Energy!");
                healCooldown = 2.0f;
            }
        }
    }

    public class TreasureChest : MonoBehaviour
    {
        public string ChestId;
        public int ShardReward = 25;
        public int SwordRewardTier = 0;
        public TrinketType TrinketReward = TrinketType.None;
        public bool IsOpened = false;
        private Transform lid;

        public void InitLid(Transform lidTransform)
        {
            lid = lidTransform;
            if (GameState.Instance != null && GameState.Instance.OpenedChests.Contains(ChestId))
            {
                IsOpened = true;
                if (lid != null) lid.localRotation = Quaternion.Euler(-110f, 0f, 0f);
            }
        }

        public void Open()
        {
            if (IsOpened) return;
            IsOpened = true;
            if (GameState.Instance != null) GameState.Instance.OpenedChests.Add(ChestId);
            AudioSynthesizer.Play(SfxType.ChestOpen);
            if (lid != null) lid.localRotation = Quaternion.Euler(-110f, 0f, 0f);

            for (int i = 0; i < 6; i++)
            {
                PickupItem.Spawn(transform.position + Vector3.up * 0.6f, PickupType.SoulShard, Mathf.Max(1, ShardReward / 6));
            }
            if (SwordRewardTier > 0 && GameState.Instance != null)
            {
                GameState.Instance.EquipSwordIfBetter(SwordRewardTier);
            }
            if (TrinketReward != TrinketType.None && GameState.Instance != null)
            {
                GameState.Instance.AcquireTrinket(TrinketReward);
            }
            GameState.Instance?.Toast($"Opened Treasure Chest! (+{ShardReward} Soul Shards)");
        }
    }

    public class FastTravelPortal : MonoBehaviour
    {
        public ZoneId ZoneId;
        public string NodeId;
        private Transform ring;

        public void SetRing(Transform r) => ring = r;

        private void Update()
        {
            if (ring != null) ring.Rotate(0f, 0f, 90f * Time.deltaTime);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponent<PlayerController>() == null) return;
            if (GameState.Instance == null) return;
            GameState.Instance.CheckpointZone = ZoneId;
            if (!string.IsNullOrEmpty(NodeId))
            {
                GameState.Instance.CheckpointNodeId = NodeId;
                if (!GameState.Instance.ActivatedPortalNodeIds.Contains(NodeId))
                {
                    GameState.Instance.ActivatedPortalNodeIds.Add(NodeId);
                    AudioSynthesizer.Play(SfxType.Portal);
                    GameState.Instance.Toast("Portal activated! Checkpoint saved. Press [M] to Fast Travel.");
                }
            }
            GameState.Instance.CheckpointPos = transform.position + new Vector3(0f, 0.5f, 0f);
        }

        public void UsePortal()
        {
            AudioSynthesizer.Play(SfxType.Portal);
            GameState.Instance?.Toast("Checkpoint saved! Press [M] to open Hexagon World Map.");
        }
    }

    public class Signpost : MonoBehaviour
    {
        public string Message;
        public void Read() => GameState.Instance?.Toast(Message);
    }

    public class CrackedBarrier : MonoBehaviour
    {
        public void Shatter()
        {
            AudioSynthesizer.Play(SfxType.BombExplode);
            GameState.Instance?.Toast("Cracked barrier shattered by Magic Bomb!");
            Destroy(gameObject);
        }
    }

    public class GrappleBlob : MonoBehaviour
    {
        private Vector3 basePos;
        private void Start() => basePos = transform.position;
        private void Update()
        {
            transform.position = basePos + new Vector3(0f, Mathf.Sin(Time.time * 3f) * 0.14f, 0f);
        }
    }

    public class RiftPlatform : MonoBehaviour
    {
        private Renderer rend;
        private Collider col;

        private void Start()
        {
            rend = GetComponent<Renderer>();
            col = GetComponent<Collider>();
            UpdateRiftState(GameState.Instance != null && GameState.Instance.DimensionRiftActive);
            if (GameState.Instance != null) GameState.Instance.OnDimensionRiftToggled += UpdateRiftState;
        }

        private void OnDestroy()
        {
            if (GameState.Instance != null) GameState.Instance.OnDimensionRiftToggled -= UpdateRiftState;
        }

        private void UpdateRiftState(bool active)
        {
            if (rend != null) rend.enabled = active;
            if (col != null) col.enabled = active;
        }
    }

    public class WallSwitch : MonoBehaviour
    {
        public string SwitchId;
        public GameObject LinkedGate;
        private bool activated = false;

        private void Start()
        {
            if (GameState.Instance != null && GameState.Instance.UnlockedSwitches.Contains(SwitchId))
            {
                activated = true;
                ApplyState();
            }
        }

        public void Activate()
        {
            if (activated) return;
            activated = true;
            if (GameState.Instance != null) GameState.Instance.UnlockedSwitches.Add(SwitchId);
            AudioSynthesizer.Play(SfxType.SwitchClick);
            ApplyState();
            GameState.Instance?.Toast("Switch triggered! Gate opened!");
        }

        private void ApplyState()
        {
            GetComponent<Renderer>().material.color = new Color(0.25f, 0.95f, 0.35f);
            if (LinkedGate != null) LinkedGate.SetActive(false);
        }
    }

    public class ZoneDoor : MonoBehaviour
    {
        public ZoneId TargetZone;
        public string TargetNodeId;
        public int TargetSubRoom = 0;
        public Vector3 SpawnPosition;
        public string Label;

        public void EnterDoor()
        {
            if (WorldBuilder.Instance == null) return;
            AudioSynthesizer.Play(SfxType.Portal);
            if (!string.IsNullOrEmpty(TargetNodeId))
            {
                WorldBuilder.Instance.LoadNode(TargetNodeId, SpawnPosition, TargetSubRoom);
            }
            else
            {
                WorldBuilder.Instance.LoadZone(TargetZone, SpawnPosition);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponent<PlayerController>() != null)
            {
                GameState.Instance?.Toast($"Press [E] → {Label}");
            }
        }
    }

    public class NPCInteractable : MonoBehaviour
    {
        public string NPCName;
        public string Dialogue;
        public bool IsShopkeeper = false;
        public bool GrantsShadowTrinket = false;
        public Action OnInteractOverride;

        public static event Action OnShopRequested;

        public void Interact()
        {
            if (OnInteractOverride != null)
            {
                OnInteractOverride.Invoke();
                return;
            }
            if (IsShopkeeper)
            {
                OnShopRequested?.Invoke();
                return;
            }
            if (GrantsShadowTrinket && GameState.Instance != null && !GameState.Instance.OwnedTrinkets.Contains(TrinketType.Shadow))
            {
                GameState.Instance.AcquireTrinket(TrinketType.Shadow);
            }
            GameState.Instance?.Toast($"{NPCName}: {Dialogue}");
        }
    }
}
