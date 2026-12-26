using System;
using System.Collections.Generic;
using UnityEngine;

namespace Swordigo.Core
{
    public class GameState : MonoBehaviour
    {
        public static GameState Instance { get; private set; }

        // Player Core Stats
        public int Level = 1;
        public int XP = 0;
        public int XPToNext = 50;
        public int HealthUpgradeLevel = 0;
        public int AttackUpgradeLevel = 0;
        public int MagicUpgradeLevel = 0;
        public int PendingLevelUps = 0;

        // Vitals (each Heart = 2 HP points so half-hearts work identically to Swordigo!)
        public int MaxHP = 8; // 4 full hearts at start
        public int CurrentHP = 8;
        public float MaxEnergy = 100f;
        public float CurrentEnergy = 100f;
        public float EnergyRegenRate = 12f;

        // Economy & Progression
        public int SoulShards = 27;
        public int HealthPotions = 1;
        public int SwordTier = 1; // Brass Sword
        public int ArmorTier = 1; // Normal Clothing
        public int MagebladeShards = 0;
        public int ActiveQuestIndex = 0;
        public ZoneId CurrentZone = ZoneId.Cairnwood;
        public ZoneId CheckpointZone = ZoneId.Cairnwood;
        public Vector3 CheckpointPos = new Vector3(-8f, 1.5f, 0f);

        // Full 52-node Hexagon World Graph tracking
        public string CurrentNodeId = "cairnwood_village";
        public int CurrentSubRoom = 0;
        public string CheckpointNodeId = "cairnwood_village";
        public string ActiveQuestNodeId = "cairnwood_forest_w";
        public HashSet<string> DiscoveredNodeIds = new HashSet<string>();
        public HashSet<string> ActivatedPortalNodeIds = new HashSet<string>();
        public HashSet<string> StoryFlags = new HashSet<string>();

        // Spells (all 4 unlocked early/progressive; Magic Bolt start, others discovered or quick-accessible)
        public HashSet<SpellType> UnlockedSpells = new HashSet<SpellType>();
        public SpellType EquippedSpell = SpellType.MagicBolt;
        public bool DimensionRiftActive = false;
        public float DimensionRiftTimer = 0f;

        // Trinkets (3x3 Socket System)
        public HashSet<TrinketType> OwnedTrinkets = new HashSet<TrinketType>();
        public TrinketType SwordTrinket = TrinketType.None;
        public TrinketType ArmorTrinket = TrinketType.None;
        public TrinketType MagicTrinket = TrinketType.None;

        // World Tracking
        public HashSet<string> OpenedChests = new HashSet<string>();
        public HashSet<string> UnlockedSwitches = new HashSet<string>();
        public HashSet<string> DefeatedBosses = new HashSet<string>();
        public HashSet<ZoneId> DiscoveredZones = new HashSet<ZoneId>();
        public HashSet<ZoneId> ActivatedPortals = new HashSet<ZoneId>();
        public int TotalChestsInWorld = 5;

        // Shadow armor passive heal accumulator
        private float shadowHealAccum = 0f;

        // Events
        public event Action OnStatsChanged;
        public event Action OnGearChanged;
        public event Action OnSpellChanged;
        public event Action<bool> OnDimensionRiftToggled;
        public event Action OnLevelUpAvailable;
        public event Action<string> OnToastMessage;
        public event Action OnPlayerDied;

        // Enemy targeting (drives top-center "Level X Name  XX%" bar!)
        public string TargetedEnemyName;
        public int TargetedEnemyLevel;
        public float TargetedEnemyRatio;
        public float TargetBarTimer;
        public event Action OnTargetChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitDefaults();
        }

        private void InitDefaults()
        {
            UnlockedSpells.Clear();
            UnlockedSpells.Add(SpellType.MagicBolt);
            UnlockedSpells.Add(SpellType.MagicBomb);
            UnlockedSpells.Add(SpellType.DragonsGrasp);
            UnlockedSpells.Add(SpellType.DimensionRift);
            EquippedSpell = SpellType.MagicBolt;

            DiscoveredZones.Add(ZoneId.Cairnwood);
            ActivatedPortals.Add(ZoneId.Cairnwood);
            DiscoveredNodeIds.Add("cairnwood_village");
            ActivatedPortalNodeIds.Add("cairnwood_village");
            CurrentNodeId = "cairnwood_village";
            CheckpointNodeId = "cairnwood_village";
            ActiveQuestNodeId = "cairnwood_forest_w";
            MaxHP = 8;
            CurrentHP = 8;
            MaxEnergy = 100f;
            CurrentEnergy = 100f;
            SoulShards = 27;
            HealthPotions = 1;
            SwordTier = 1;
            ArmorTier = 1;
        }

        private void Update()
        {
            // Regenerate energy
            float regen = EnergyRegenRate;
            if (MagicTrinket == TrinketType.Shadow) regen *= 1.65f;

            if (DimensionRiftActive)
            {
                DimensionRiftTimer += Time.deltaTime;
                CurrentEnergy = Mathf.Max(0f, CurrentEnergy - 5.5f * Time.deltaTime);
                if (CurrentEnergy <= 0.5f)
                {
                    SetDimensionRift(false);
                    Toast("Dimension Rift collapsed — out of Energy!");
                }
            }
            else
            {
                DimensionRiftTimer = Mathf.Max(0f, DimensionRiftTimer - Time.deltaTime * 2f);
                if (CurrentEnergy < MaxEnergy)
                {
                    CurrentEnergy = Mathf.Min(MaxEnergy, CurrentEnergy + regen * Time.deltaTime);
                    OnStatsChanged?.Invoke();
                }
            }

            // Shadow Armor passive regen
            if (ArmorTrinket == TrinketType.Shadow && CurrentHP > 0 && CurrentHP < MaxHP)
            {
                shadowHealAccum += Time.deltaTime;
                if (shadowHealAccum >= 4.5f)
                {
                    shadowHealAccum = 0f;
                    Heal(1);
                }
            }

            // Decay target bar
            if (TargetBarTimer > 0f)
            {
                TargetBarTimer -= Time.deltaTime;
                if (TargetBarTimer <= 0f)
                {
                    TargetedEnemyName = null;
                    OnTargetChanged?.Invoke();
                }
            }
        }

        public void SetTargetEnemy(string name, int level, float ratio)
        {
            TargetedEnemyName = name;
            TargetedEnemyLevel = level;
            TargetedEnemyRatio = Mathf.Clamp01(ratio);
            TargetBarTimer = 4.0f;
            OnTargetChanged?.Invoke();
        }

        public int GetSwordDamage()
        {
            var sword = SwordigoDatabase.GetSword(SwordTier);
            float dmg = sword.BaseDamage + AttackUpgradeLevel * 4f;
            if (SwordTrinket == TrinketType.Fire) dmg *= 1.4f;
            return Mathf.RoundToInt(dmg);
        }

        public float GetSpellDamageMultiplier()
        {
            float mult = 1f + MagicUpgradeLevel * 0.25f;
            if (MagicTrinket == TrinketType.Fire) mult *= 1.35f;
            return mult;
        }

        public int GetEffectiveIncomingDamage(int rawDamage)
        {
            var armor = SwordigoDatabase.GetArmor(ArmorTier);
            int dmg = Mathf.RoundToInt(rawDamage * armor.DamageMultiplier);
            return Mathf.Max(1, dmg);
        }

        public void TakeDamage(int rawDamage)
        {
            if (CurrentHP <= 0) return;
            int dmg = GetEffectiveIncomingDamage(rawDamage);
            CurrentHP = Mathf.Max(0, CurrentHP - dmg);
            AudioSynthesizer.Play(SfxType.PlayerHurt);
            OnStatsChanged?.Invoke();
            if (CurrentHP <= 0)
            {
                SetDimensionRift(false);
                OnPlayerDied?.Invoke();
            }
        }

        public void Heal(int amount)
        {
            if (CurrentHP >= MaxHP) return;
            CurrentHP = Mathf.Min(MaxHP, CurrentHP + amount);
            OnStatsChanged?.Invoke();
        }

        public void FullRestore()
        {
            CurrentHP = MaxHP;
            CurrentEnergy = MaxEnergy;
            AudioSynthesizer.Play(SfxType.Heal);
            OnStatsChanged?.Invoke();
        }

        public void UseHealthPotion()
        {
            if (HealthPotions <= 0 || CurrentHP >= MaxHP) return;
            HealthPotions--;
            Heal(Mathf.Max(4, MaxHP / 2 + 2));
            AudioSynthesizer.Play(SfxType.Heal);
            Toast("Used Health Potion!");
            OnStatsChanged?.Invoke();
        }

        public bool ConsumeEnergy(float amount)
        {
            if (CurrentEnergy < amount)
            {
                Toast("Not enough Energy!");
                return false;
            }
            CurrentEnergy = Mathf.Max(0f, CurrentEnergy - amount);
            OnStatsChanged?.Invoke();
            return true;
        }

        public void AddEnergy(float amount)
        {
            CurrentEnergy = Mathf.Min(MaxEnergy, CurrentEnergy + amount);
            OnStatsChanged?.Invoke();
        }

        public void AddShards(int amount)
        {
            SoulShards += amount;
            OnStatsChanged?.Invoke();
        }

        public bool SpendShards(int amount)
        {
            if (SoulShards < amount) return false;
            SoulShards -= amount;
            OnStatsChanged?.Invoke();
            return true;
        }

        public void AddXP(int amount)
        {
            XP += amount;
            while (XP >= XPToNext)
            {
                XP -= XPToNext;
                Level++;
                PendingLevelUps++;
                XPToNext = Mathf.RoundToInt(XPToNext * 1.45f + 25);
                AudioSynthesizer.Play(SfxType.LevelUp);
                Toast($"Level Up! Reached Level {Level}!");
                OnLevelUpAvailable?.Invoke();
            }
            OnStatsChanged?.Invoke();
        }

        public void ApplyLevelUpChoice(string stat)
        {
            if (PendingLevelUps <= 0) return;
            PendingLevelUps--;
            if (stat == "health")
            {
                HealthUpgradeLevel++;
                MaxHP += 2; // +1 full heart
                CurrentHP = MaxHP;
                Toast("+1 Heart! Max Health increased.");
            }
            else if (stat == "attack")
            {
                AttackUpgradeLevel++;
                Toast("Attack Power increased!");
            }
            else if (stat == "magic")
            {
                MagicUpgradeLevel++;
                MaxEnergy += 15f;
                CurrentEnergy = MaxEnergy;
                Toast("Magic Power & Max Energy increased!");
            }
            AudioSynthesizer.Play(SfxType.ShardPickup);
            OnStatsChanged?.Invoke();
        }

        public bool EquipSwordIfBetter(int tier)
        {
            if (tier <= SwordTier)
            {
                Toast("You already wield a stronger blade!");
                return false;
            }
            SwordTier = tier;
            var sw = SwordigoDatabase.GetSword(tier);
            Toast($"Equipped {sw.Name}!");
            AudioSynthesizer.Play(SfxType.LevelUp);
            OnGearChanged?.Invoke();
            OnStatsChanged?.Invoke();
            return true;
        }

        public bool EquipArmor(int tier)
        {
            if (tier <= ArmorTier) return false;
            ArmorTier = tier;
            var ar = SwordigoDatabase.GetArmor(tier);
            Toast($"Equipped {ar.Name}!");
            AudioSynthesizer.Play(SfxType.LevelUp);
            OnGearChanged?.Invoke();
            OnStatsChanged?.Invoke();
            return true;
        }

        public void AcquireTrinket(TrinketType type)
        {
            if (type == TrinketType.None) return;
            OwnedTrinkets.Add(type);
            // Auto-socket into an open slot if available
            if (type == TrinketType.Fire && SwordTrinket == TrinketType.None) SwordTrinket = type;
            else if (type == TrinketType.Shadow && ArmorTrinket == TrinketType.None) ArmorTrinket = type;
            else if (type == TrinketType.Ice && MagicTrinket == TrinketType.None) MagicTrinket = type;
            var data = SwordigoDatabase.GetTrinket(type);
            Toast($"Acquired {data.Name}!");
            AudioSynthesizer.Play(SfxType.LevelUp);
            OnGearChanged?.Invoke();
        }

        public void SocketTrinket(TrinketSlot slot, TrinketType type)
        {
            if (type != TrinketType.None && !OwnedTrinkets.Contains(type)) return;
            // Remove from other slot if already socketed there
            if (type != TrinketType.None)
            {
                if (SwordTrinket == type) SwordTrinket = TrinketType.None;
                if (ArmorTrinket == type) ArmorTrinket = TrinketType.None;
                if (MagicTrinket == type) MagicTrinket = TrinketType.None;
            }
            switch (slot)
            {
                case TrinketSlot.Sword: SwordTrinket = type; break;
                case TrinketSlot.Armor: ArmorTrinket = type; break;
                case TrinketSlot.Magic: MagicTrinket = type; break;
            }
            AudioSynthesizer.Play(SfxType.ShardPickup);
            OnGearChanged?.Invoke();
        }

        public void CycleSpell()
        {
            var values = (SpellType[])Enum.GetValues(typeof(SpellType));
            int idx = Array.IndexOf(values, EquippedSpell);
            for (int i = 1; i <= values.Length; i++)
            {
                var next = values[(idx + i) % values.Length];
                if (UnlockedSpells.Contains(next))
                {
                    EquippedSpell = next;
                    var sp = SwordigoDatabase.GetSpell(next);
                    Toast($"Spell: {sp.Name}");
                    OnSpellChanged?.Invoke();
                    return;
                }
            }
        }

        public void SelectSpell(SpellType type)
        {
            if (!UnlockedSpells.Contains(type)) return;
            EquippedSpell = type;
            OnSpellChanged?.Invoke();
        }

        public void SetDimensionRift(bool active)
        {
            if (DimensionRiftActive == active) return;
            DimensionRiftActive = active;
            AudioSynthesizer.Play(active ? SfxType.RiftOn : SfxType.RiftOff);
            OnDimensionRiftToggled?.Invoke(active);
            OnStatsChanged?.Invoke();
        }

        public float GetCompletionPercent()
        {
            int count100 = 0;
            int found100 = 0;
            foreach (var n in Swordigo.World.WorldGraphDatabase.AllNodes)
            {
                if (n.ExcludedFrom100Percent) continue;
                count100++;
                if (DiscoveredNodeIds.Contains(n.Id)) found100++;
            }
            float mapPart = count100 > 0 ? (found100 / (float)count100) * 55f : 0f;
            float chestsPart = (OpenedChests.Count / 36f) * 25f;
            float bossPart = (DefeatedBosses.Count / 5f) * 20f;
            return Mathf.Clamp(mapPart + chestsPart + bossPart, 0f, 100f);
        }

        public int GetCollectedChestsForNode(string nodeId)
        {
            int count = 0;
            string prefix = nodeId + "_chest_";
            foreach (var c in OpenedChests)
            {
                if (c.StartsWith(prefix)) count++;
            }
            return count;
        }

        public void RegisterNodeVisit(string nodeId)
        {
            if (string.IsNullOrEmpty(nodeId)) return;
            CurrentNodeId = nodeId;
            DiscoveredNodeIds.Add(nodeId);
            if (nodeId == "cairnwood_forest_w" && ActiveQuestNodeId == "cairnwood_forest_w")
                ActiveQuestNodeId = "chamber_mageblade";
            else if (nodeId == "chamber_mageblade" && ActiveQuestNodeId == "chamber_mageblade")
                ActiveQuestNodeId = "overseers_lair";
            else if (nodeId == "overseers_lair" && ActiveQuestNodeId == "overseers_lair")
                ActiveQuestNodeId = "chambers_flame_boss";
            else if (nodeId == "chambers_flame_boss" && ActiveQuestNodeId == "chambers_flame_boss")
                ActiveQuestNodeId = "hall_dwarven_kings";
            else if (nodeId == "hall_dwarven_kings" && ActiveQuestNodeId == "hall_dwarven_kings")
                ActiveQuestNodeId = "chambers_of_power";
            else if (nodeId == "chambers_of_power" && ActiveQuestNodeId == "chambers_of_power")
                ActiveQuestNodeId = "lair_of_death";
            OnStatsChanged?.Invoke();
        }

        public void Toast(string msg)
        {
            OnToastMessage?.Invoke(msg);
        }

        public void RespawnAfterDeath()
        {
            CurrentHP = MaxHP;
            CurrentEnergy = MaxEnergy;
            SetDimensionRift(false);
            OnStatsChanged?.Invoke();
        }
    }
}
