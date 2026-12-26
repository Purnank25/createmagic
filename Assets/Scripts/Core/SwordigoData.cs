using System;
using System.Collections.Generic;
using UnityEngine;

namespace Swordigo.Core
{
    public enum SpellType
    {
        MagicBolt,
        MagicBomb,
        DragonsGrasp,
        DimensionRift
    }

    public enum TrinketType
    {
        None,
        Fire,
        Ice,
        Shadow
    }

    public enum TrinketSlot
    {
        Sword,
        Armor,
        Magic
    }

    public enum ZoneId
    {
        Cairnwood = 0,
        ForgottenKeepCellar = 1,
        ChamberOfMageblade = 2,
        FlorennumOverseerLair = 3
    }

    [Serializable]
    public class SwordData
    {
        public string Id;
        public string Name;
        public int Tier;
        public int BaseDamage;
        public int Cost;
        public Color BladeColor;
        public Color GlowColor;
        public bool IsMageblade;
        public string Description;
    }

    [Serializable]
    public class ArmorData
    {
        public string Id;
        public string Name;
        public int Tier;
        public float DamageMultiplier; // 1.0, 0.5, 0.25
        public int Cost;
        public Color TunicColor;
        public Color TrimColor;
        public string Description;
    }

    [Serializable]
    public class SpellData
    {
        public SpellType Type;
        public string Name;
        public float EnergyCost;
        public Color Color;
        public string Description;
    }

    [Serializable]
    public class TrinketData
    {
        public TrinketType Type;
        public string Name;
        public int Cost;
        public Color Color;
        public string SwordEffect;
        public string ArmorEffect;
        public string MagicEffect;
    }

    [Serializable]
    public class QuestData
    {
        public int Index;
        public string Name;
        public string Giver;
        public string Goal;
        public ZoneId TargetZone;
    }

    [Serializable]
    public class ZoneInfo
    {
        public ZoneId Id;
        public string DisplayName;
        public string Biome;
        public Vector2 MapPosition; // Normalized 0..1 on world map
        public Color ThemeColor;
    }

    public static class SwordigoDatabase
    {
        public static readonly SwordData[] Swords = new SwordData[]
        {
            new SwordData { Id = "brass", Name = "Brass Sword", Tier = 1, BaseDamage = 7, Cost = 0, BladeColor = new Color(0.82f, 0.78f, 0.65f), GlowColor = new Color(1f, 0.95f, 0.8f), Description = "Reliable starter blade." },
            new SwordData { Id = "iron", Name = "Iron Sword", Tier = 2, BaseDamage = 12, Cost = 50, BladeColor = new Color(0.82f, 0.87f, 0.92f), GlowColor = Color.white, Description = "Forged iron blade sold in shops." },
            new SwordData { Id = "needle", Name = "The Needle", Tier = 3, BaseDamage = 18, Cost = 0, BladeColor = new Color(0.65f, 0.95f, 1f), GlowColor = new Color(0.3f, 0.85f, 1f), Description = "Hidden treasure from Evernight Forest." },
            new SwordData { Id = "broad", Name = "Broad Sword", Tier = 4, BaseDamage = 26, Cost = 200, BladeColor = new Color(0.75f, 0.8f, 0.88f), GlowColor = new Color(0.9f, 0.95f, 1f), Description = "Heavy mid-game steel blade." },
            new SwordData { Id = "thorn", Name = "The Thorn", Tier = 5, BaseDamage = 42, Cost = 0, BladeColor = new Color(0.35f, 0.92f, 0.55f), GlowColor = new Color(0.2f, 1f, 0.45f), Description = "Vicious secret blade from Greyhedge." },
            new SwordData { Id = "magic", Name = "Magic Sword", Tier = 6, BaseDamage = 58, Cost = 0, BladeColor = new Color(0.45f, 0.88f, 1f), GlowColor = new Color(0.2f, 0.75f, 1f), Description = "Radiant blade from Purplemoor Crypt." },
            new SwordData { Id = "mageblade", Name = "The Mageblade", Tier = 7, BaseDamage = 85, Cost = 0, BladeColor = new Color(0.4f, 0.95f, 1f), GlowColor = new Color(1f, 0.85f, 0.25f), IsMageblade = true, Description = "Ancient blade reforged to slay Corruptors." },
        };

        public static readonly ArmorData[] Armors = new ArmorData[]
        {
            new ArmorData { Id = "normal", Name = "Normal Clothing", Tier = 1, DamageMultiplier = 1.0f, Cost = 0, TunicColor = new Color(0.18f, 0.68f, 0.16f), TrimColor = new Color(0.68f, 0.24f, 0.16f), Description = "Standard tunic. No damage reduction." },
            new ArmorData { Id = "plate", Name = "Plate Armor", Tier = 2, DamageMultiplier = 0.5f, Cost = 300, TunicColor = new Color(0.62f, 0.64f, 0.68f), TrimColor = new Color(0.42f, 0.34f, 0.26f), Description = "Halves incoming damage (50%)." },
            new ArmorData { Id = "magic", Name = "Magic Armor", Tier = 3, DamageMultiplier = 0.25f, Cost = 700, TunicColor = new Color(0.22f, 0.45f, 0.88f), TrimColor = new Color(0.95f, 0.78f, 0.22f), Description = "Reduces incoming damage by 75%." },
        };

        public static readonly SpellData[] Spells = new SpellData[]
        {
            new SpellData { Type = SpellType.MagicBolt, Name = "Magic Bolt", EnergyCost = 20f, Color = new Color(0.2f, 0.88f, 1f), Description = "Fires a magic bolt to damage foes or trigger switches." },
            new SpellData { Type = SpellType.MagicBomb, Name = "Magic Bomb", EnergyCost = 38f, Color = new Color(0.28f, 0.55f, 1f), Description = "Conjures a timed bomb that shatters cracked barriers." },
            new SpellData { Type = SpellType.DragonsGrasp, Name = "Dragon's Grasp", EnergyCost = 18f, Color = new Color(0.82f, 0.35f, 1f), Description = "Tethers purple grapple blobs or pulls enemies closer." },
            new SpellData { Type = SpellType.DimensionRift, Name = "Dimension Rift", EnergyCost = 6f, Color = new Color(1f, 0.22f, 0.22f), Description = "Shifts into the Realm of the Corruptors to reveal hidden paths." },
        };

        public static readonly TrinketData[] Trinkets = new TrinketData[]
        {
            new TrinketData
            {
                Type = TrinketType.Fire,
                Name = "Trinket of Fire",
                Cost = 150,
                Color = new Color(1f, 0.42f, 0.12f),
                SwordEffect = "+40% Fire Damage",
                ArmorEffect = "Thorns: damages melee attackers",
                MagicEffect = "+35% Spell Damage"
            },
            new TrinketData
            {
                Type = TrinketType.Ice,
                Name = "Trinket of Ice",
                Cost = 0,
                Color = new Color(0.35f, 0.85f, 1f),
                SwordEffect = "Freezes enemies on hit",
                ArmorEffect = "Freezes melee attackers",
                MagicEffect = "Freezes targets hit by spells"
            },
            new TrinketData
            {
                Type = TrinketType.Shadow,
                Name = "Trinket of Shadow",
                Cost = 0,
                Color = new Color(0.68f, 0.25f, 0.95f),
                SwordEffect = "Restores Energy on hit",
                ArmorEffect = "Slow Health Regeneration",
                MagicEffect = "Faster Energy Regeneration"
            }
        };

        public static readonly QuestData[] MainQuests = new QuestData[]
        {
            new QuestData { Index = 1, Name = "Find Master in the Woods", Giver = "Villager", Goal = "Speak with the Master's Spirit in Cairnwood Forest.", TargetZone = ZoneId.Cairnwood },
            new QuestData { Index = 2, Name = "Find the Legendary Weapon", Giver = "The Elder", Goal = "Enter Forgotten Keep Cellar and reach Chamber of The Mageblade.", TargetZone = ZoneId.ChamberOfMageblade },
            new QuestData { Index = 3, Name = "Recover the Vase", Giver = "Ferryman", Goal = "Reclaim Shard 2 from The Overseer in Florennum.", TargetZone = ZoneId.FlorennumOverseerLair },
            new QuestData { Index = 4, Name = "Speak to the King for Help", Giver = "The Elder", Goal = "Free the King and secure Florennum.", TargetZone = ZoneId.FlorennumOverseerLair },
            new QuestData { Index = 5, Name = "Recover the Second Shard", Giver = "King", Goal = "Defeat The Overseer in his lair.", TargetZone = ZoneId.FlorennumOverseerLair },
            new QuestData { Index = 6, Name = "The Fiery Depths", Giver = "King", Goal = "Use Dragon's Grasp to claim Shard 3.", TargetZone = ZoneId.ChamberOfMageblade },
            new QuestData { Index = 7, Name = "The Snowy Peaks", Giver = "Master", Goal = "Use Dimension Rift to claim Shard 4.", TargetZone = ZoneId.ForgottenKeepCellar },
            new QuestData { Index = 8, Name = "The Golden Boulder", Giver = "Axe Wielder", Goal = "Retrieve the Golden Boulder from the mine.", TargetZone = ZoneId.ForgottenKeepCellar },
            new QuestData { Index = 9, Name = "The Chambers of Power", Giver = "Master", Goal = "Reforge The Mageblade with all 4 shards.", TargetZone = ZoneId.ChamberOfMageblade },
            new QuestData { Index = 10, Name = "Destroy the Source of Corruption", Giver = "Master", Goal = "Defeat the Master of Chaos at World's End Keep.", TargetZone = ZoneId.FlorennumOverseerLair }
        };

        public static readonly ZoneInfo[] Zones = new ZoneInfo[]
        {
            new ZoneInfo { Id = ZoneId.Cairnwood, DisplayName = "Cairnwood Forest", Biome = "Grasslands", MapPosition = new Vector2(0.18f, 0.55f), ThemeColor = new Color(0.26f, 0.78f, 0.25f) },
            new ZoneInfo { Id = ZoneId.ForgottenKeepCellar, DisplayName = "Forgotten Keep Cellar", Biome = "Stone Dungeon", MapPosition = new Vector2(0.45f, 0.36f), ThemeColor = new Color(0.55f, 0.45f, 0.38f) },
            new ZoneInfo { Id = ZoneId.ChamberOfMageblade, DisplayName = "Chamber of The Mageblade", Biome = "Boss Sanctum", MapPosition = new Vector2(0.72f, 0.36f), ThemeColor = new Color(0.92f, 0.32f, 0.28f) },
            new ZoneInfo { Id = ZoneId.FlorennumOverseerLair, DisplayName = "Overseer's Lair", Biome = "Castle Tower", MapPosition = new Vector2(0.68f, 0.70f), ThemeColor = new Color(0.62f, 0.36f, 0.85f) }
        };

        public static SwordData GetSword(int tier)
        {
            int idx = Mathf.Clamp(tier - 1, 0, Swords.Length - 1);
            return Swords[idx];
        }

        public static ArmorData GetArmor(int tier)
        {
            int idx = Mathf.Clamp(tier - 1, 0, Armors.Length - 1);
            return Armors[idx];
        }

        public static SpellData GetSpell(SpellType type)
        {
            foreach (var s in Spells) if (s.Type == type) return s;
            return Spells[0];
        }

        public static TrinketData GetTrinket(TrinketType type)
        {
            foreach (var t in Trinkets) if (t.Type == type) return t;
            return null;
        }

        public static ZoneInfo GetZone(ZoneId id)
        {
            foreach (var z in Zones) if (z.Id == id) return z;
            return Zones[0];
        }
    }
}
