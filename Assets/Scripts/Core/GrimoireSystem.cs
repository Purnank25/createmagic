using System;
using System.Collections.Generic;
using UnityEngine;

namespace Swordigo.Core
{
    public enum SigilType
    {
        Projection, // Starter bolt geometry (closed ring)
        Rupture,    // Delayed-burst bomb (closed ring)
        Tether,     // Dragon's Grasp chain/pull (closed ring)
        Rift,       // Forbidden unclosed / broken circle!
        MasterSeal  // Reforging altar seal at Chambers of Power (closed ring)
    }

    public enum QuestId
    {
        Q01_FindMaster,
        Q02_LegendaryWeapon,
        Q03_RecoverVase,
        Q04_SpeakToKing,
        Q05_SecondShard,
        Q06_FieryDepths,
        Q07_SnowyPeaks,
        Q08_GoldenBoulder,
        Q09_ChambersOfPower,
        Q10_WorldsEnd
    }

    [Serializable]
    public class QuestDefinition
    {
        public QuestId Id;
        public string Code;
        public string Title;
        public string TargetNodeId;
        public string Summary;
    }

    [Serializable]
    public class SigilDefinition
    {
        public SigilType Type;
        public string Name;
        public bool RequiresClosedRing;
        public SpellType LinkedSpell;
        public string Description;
        public string Hint;
    }

    /// <summary>
    /// Witch Hat Atelier–style Grimoire, Runic Pen, Sigil Unlocks, and Q01–Q10 Story State.
    /// Magic is drawn geometry on enchanted parchment inside a Grimoire:
    /// a symbol shapes the force, and closing the ring gives it life (except Rift!).
    /// </summary>
    public class GrimoireSystem : MonoBehaviour
    {
        public static GrimoireSystem Instance { get; private set; }

        public bool HasGrimoire = false;
        public bool HasBrassSword = false;
        public bool VillageIsDaytime = false;
        public bool GameCompleted = false;
        public bool ElderVisitedWithShard1 = false;

        public QuestId ActiveQuest = QuestId.Q01_FindMaster;
        public HashSet<QuestId> CompletedQuests = new HashSet<QuestId>();
        public HashSet<SigilType> UnlockedSigils = new HashSet<SigilType>();
        public SigilType SelectedSigil = SigilType.Projection;
        public SigilType LastInscribedSigil = SigilType.Projection;

        public event Action OnGrimoireChanged;
        public event Action OnQuestChanged;
        public event Action<string, string, Color, Action> OnDialogueRequested;
        public event Action<SigilType, bool> OnCanvasRequested; // (sigilToFocus, isReforgeRitual)
        public event Action OnEpilogueRequested;

        public static readonly SigilDefinition[] Sigils = new SigilDefinition[]
        {
            new SigilDefinition
            {
                Type = SigilType.Projection,
                Name = "Projection Sigil",
                RequiresClosedRing = true,
                LinkedSpell = SpellType.MagicBolt,
                Description = "Basic offensive force geometry. Enclose the mark in a closed ring to fire a bolt.",
                Hint = "Draw a forward arrow/line, then enclose it in a CLOSED circle."
            },
            new SigilDefinition
            {
                Type = SigilType.Rupture,
                Name = "Rupture Sigil",
                RequiresClosedRing = true,
                LinkedSpell = SpellType.MagicBomb,
                Description = "Stores force inside a vessel before bursting outward to shatter cracked stone barriers.",
                Hint = "Draw a jagged star/cross burst, then enclose it in a CLOSED circle."
            },
            new SigilDefinition
            {
                Type = SigilType.Tether,
                Name = "Tether Sigil",
                RequiresClosedRing = true,
                LinkedSpell = SpellType.DragonsGrasp,
                Description = "Binds ink to glowing purple anchors or pulls flying beasts into melee range.",
                Hint = "Draw a chain/hook line, then enclose it in a CLOSED circle."
            },
            new SigilDefinition
            {
                Type = SigilType.Rift,
                Name = "Broken / Rift Circle",
                RequiresClosedRing = false,
                LinkedSpell = SpellType.DimensionRift,
                Description = "Forbidden Corruptor geometry. Intentionally leave the outer ring UNCLOSED to tear open the Rift.",
                Hint = "Draw a C-shaped arc — leave a visible GAP so the ring stays OPEN!"
            },
            new SigilDefinition
            {
                Type = SigilType.MasterSeal,
                Name = "Master Seal",
                RequiresClosedRing = true,
                LinkedSpell = SpellType.MagicBolt,
                Description = "Unites Force, Rupture, Tether, and Rift to reforge the 4 shards into The Mageblade.",
                Hint = "Inscribe the final complete CLOSED binding circle around the 4 shards!"
            }
        };

        public static readonly QuestDefinition[] Quests = new QuestDefinition[]
        {
            new QuestDefinition { Id = QuestId.Q01_FindMaster, Code = "Q01", Title = "Find Master in the Woods", TargetNodeId = "cairnwood_forest_w", Summary = "Find the dying Master and inherit his Grimoire & Runic Pen." },
            new QuestDefinition { Id = QuestId.Q02_LegendaryWeapon, Code = "Q02", Title = "Find the Legendary Weapon", TargetNodeId = "chamber_mageblade", Summary = "Study the Rupture Sigil in Forgotten Keep Cellar and claim Shard 1." },
            new QuestDefinition { Id = QuestId.Q03_RecoverVase, Code = "Q03", Title = "Recover the Vase", TargetNodeId = "plains_2", Summary = "Retrieve the Ferryman's stolen vase from Abandoned Guard Tower." },
            new QuestDefinition { Id = QuestId.Q04_SpeakToKing, Code = "Q04", Title = "Speak to the King for Help", TargetNodeId = "florennum_dungeon_1", Summary = "Sneak your Grimoire into Florennum and speak to the imprisoned King." },
            new QuestDefinition { Id = QuestId.Q05_SecondShard, Code = "Q05", Title = "Recover the Second Shard", TargetNodeId = "overseers_lair", Summary = "Defeat The Overseer and reclaim Mageblade Shard 2." },
            new QuestDefinition { Id = QuestId.Q06_FieryDepths, Code = "Q06", Title = "The Fiery Depths", TargetNodeId = "chambers_flame_boss", Summary = "Study the Tether Sigil in Fiery Depths and claim Shard 3." },
            new QuestDefinition { Id = QuestId.Q07_SnowyPeaks, Code = "Q07", Title = "The Snowy Peaks", TargetNodeId = "hall_dwarven_kings", Summary = "Survive Hall of Trials for the Broken Circle and claim Shard 4." },
            new QuestDefinition { Id = QuestId.Q08_GoldenBoulder, Code = "Q08", Title = "The Golden Boulder", TargetNodeId = "snowy_slopes_1", Summary = "Haul the Golden Boulder from Infested Gold Mine to the Axe Wielder." },
            new QuestDefinition { Id = QuestId.Q09_ChambersOfPower, Code = "Q09", Title = "The Chambers of Power", TargetNodeId = "chambers_of_power", Summary = "Draw the Master Seal on the altar with all 4 shards to reforge The Mageblade." },
            new QuestDefinition { Id = QuestId.Q10_WorldsEnd, Code = "Q10", Title = "Destroy the Source of Corruption", TargetNodeId = "lair_of_death", Summary = "Breach World's End Keep and erase the Master of Chaos." }
        };

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            // Start in Q01 with Grimoire NOT yet received (still accessible for testing once gifted by Master)
            HasGrimoire = false;
            UnlockedSigils.Clear();
            ActiveQuest = QuestId.Q01_FindMaster;
            SyncActiveQuestNode();
        }

        public static SigilDefinition GetSigil(SigilType t)
        {
            foreach (var s in Sigils) if (s.Type == t) return s;
            return Sigils[0];
        }

        public static QuestDefinition GetQuest(QuestId q)
        {
            foreach (var def in Quests) if (def.Id == q) return def;
            return Quests[0];
        }

        public void BestowGrimoire()
        {
            if (HasGrimoire) return;
            HasGrimoire = true;
            UnlockSigil(SigilType.Projection);
            AudioSynthesizer.Play(SfxType.LevelUp);
            OnGrimoireChanged?.Invoke();
        }

        public void UnlockSigil(SigilType sigil)
        {
            bool added = UnlockedSigils.Add(sigil);
            SelectedSigil = sigil;
            LastInscribedSigil = sigil;
            if (GameState.Instance != null)
            {
                var def = GetSigil(sigil);
                GameState.Instance.UnlockedSpells.Add(def.LinkedSpell);
                GameState.Instance.EquippedSpell = def.LinkedSpell;
                if (added) GameState.Instance.Toast($"Grimoire Updated: {def.Name} reference page unlocked!");
            }
            OnGrimoireChanged?.Invoke();
        }

        public void SetQuest(QuestId quest)
        {
            if (ActiveQuest != quest)
            {
                CompletedQuests.Add(ActiveQuest);
                ActiveQuest = quest;
                SyncActiveQuestNode();
                OnQuestChanged?.Invoke();
                var def = GetQuest(quest);
                GameState.Instance?.Toast($"New Quest [{def.Code}]: {def.Title}");
            }
        }

        public void CompleteSubQuest(QuestId subQuest)
        {
            CompletedQuests.Add(subQuest);
            AudioSynthesizer.Play(SfxType.LevelUp);
            OnQuestChanged?.Invoke();
        }

        public void SyncActiveQuestNode()
        {
            if (GameState.Instance != null)
            {
                GameState.Instance.ActiveQuestNodeId = GetQuest(ActiveQuest).TargetNodeId;
            }
        }

        public Color GetCurrentInkColor()
        {
            if (GameState.Instance == null) return new Color(0.20f, 0.85f, 1f);
            switch (GameState.Instance.MagicTrinket)
            {
                case TrinketType.Fire: return new Color(1f, 0.42f, 0.12f);
                case TrinketType.Ice: return new Color(0.32f, 0.92f, 1f);
                case TrinketType.Shadow: return new Color(0.75f, 0.25f, 1f);
                default: return new Color(0.16f, 0.65f, 0.98f);
            }
        }

        public void ShowDialogue(string speaker, string body, Color accent, Action onClose = null)
        {
            OnDialogueRequested?.Invoke(speaker, body, accent, onClose);
        }

        public void OpenCanvas(SigilType focusSigil, bool isReforgeRitual = false)
        {
            if (!HasGrimoire)
            {
                GameState.Instance?.Toast("You haven't received the Master's Grimoire yet! Head to Cairnwood Forest (-1, 1).");
                return;
            }
            if (UnlockedSigils.Contains(focusSigil) || isReforgeRitual)
            {
                SelectedSigil = focusSigil;
            }
            OnCanvasRequested?.Invoke(SelectedSigil, isReforgeRitual);
        }

        public void TriggerEpilogue()
        {
            GameCompleted = true;
            AudioSynthesizer.Play(SfxType.LevelUp);
            OnEpilogueRequested?.Invoke();
        }
    }
}
