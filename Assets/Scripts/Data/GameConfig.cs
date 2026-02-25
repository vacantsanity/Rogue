using System;
using System.Collections.Generic;
using UnityEngine;

namespace RogueDice.Data
{
    // ── Dice ────────────────────────────────────────────────
    public enum DiceType { D4 = 4, D6 = 6, D8 = 8, D10 = 10, D12 = 12, D20 = 20 }

    public enum Rarity { Common, Rare, Epic, Legendary, Ancient, Divine }

    [Serializable]
    public class DiceEntry
    {
        public DiceType type;
        public Rarity rarity;
        public int count;

        public DiceEntry(DiceType t, Rarity r, int c) { type = t; rarity = r; count = c; }
        public DiceEntry Clone() => new DiceEntry(type, rarity, count);
    }

    // ── Enemies ─────────────────────────────────────────────
    public enum BossAbility { None, Enrage, Lifedrain, Darkshield, Dragonrage }

    [Serializable]
    public class EnemyTemplate
    {
        public string name;
        public string spritePath;
        public int health;
        public DiceType[] dicePool;
        public int expReward;
        public int goldReward;
        public bool isBoss;
        public bool isFinalBoss;
        public BossAbility ability;
    }

    // ── Equipment ───────────────────────────────────────────
    [Serializable]
    public class Weapon
    {
        public string name;
        public int bonus;
        public Weapon(string n, int b) { name = n; bonus = b; }
    }

    [Serializable]
    public class Armor
    {
        public string name;
        public int protection;
        public Armor(string n, int p) { name = n; protection = p; }
    }

    // ── Skills ──────────────────────────────────────────────
    public enum SkillType
    {
        Vitality, Endurance, Regeneration, Recovery,
        NaturalArmor, CombatProwess, DiceEfficiency, Fortune
    }

    [Serializable]
    public class SkillDefinition
    {
        public SkillType type;
        public string displayName;
        public string description;
        public int maxLevel;

        public SkillDefinition(SkillType t, string n, string d, int max)
        {
            type = t; displayName = n; description = d; maxLevel = max;
        }
    }

    // ── Combos ──────────────────────────────────────────────
    [Serializable]
    public class SameTypeCombo
    {
        public int requiredCount;
        public string name;
        public float damageMultiplier;
    }

    [Serializable]
    public class SameRollCombo
    {
        public int requiredCount;
        public string name;
        public int bonusDamage;
    }

    // ── Fusion ──────────────────────────────────────────────
    [Serializable]
    public class FusionRecipe
    {
        public DiceType inputType;
        public int inputCount;
        public DiceType outputType;
        public Rarity outputRarity;
        public int goldCost;
    }

    // ── Static Config ───────────────────────────────────────
    public static class GameConfig
    {
        public const string GameVersion = "2.0";
        public const int MaxSaveSlots = 3;

        // ── Starting values ──
        public const int StartHealth = 100;
        public const int StartMaxHealth = 100;
        public const int StartStamina = 15;
        public const int StartMaxStamina = 15;
        public const int StartGold = 50;
        public const int StartExpNeeded = 50;
        public const int StartHealthPotions = 2;
        public const int StartStaminaPotions = 1;
        public const int StartSkillPoints = 2;
        public const int MaxFloor = 12;

        // ── Potion values ──
        public const int HealthPotionMinHeal = 30;
        public const int HealthPotionMaxHeal = 50;
        public const int StaminaPotionMinRestore = 8;
        public const int StaminaPotionMaxRestore = 12;
        public const int HealthPotionPrice = 25;
        public const int StaminaPotionPrice = 20;
        public const int RestStaminaRecovery = 5;

        // ── Rest recovery ──
        public const int RestBaseRecoveryMin = 2;
        public const int RestBaseRecoveryMax = 6;

        // ── Stamina costs per dice type ──
        public static readonly Dictionary<DiceType, int> StaminaCosts = new()
        {
            { DiceType.D4,  1 },
            { DiceType.D6,  1 },
            { DiceType.D8,  2 },
            { DiceType.D10, 2 },
            { DiceType.D12, 3 },
            { DiceType.D20, 4 }
        };

        // ── Rarity reroll thresholds (reroll bottom X%) ──
        public static readonly Dictionary<Rarity, float> RarityRerollThresholds = new()
        {
            { Rarity.Common,    0f },
            { Rarity.Rare,      0.10f },
            { Rarity.Epic,      0.15f },
            { Rarity.Legendary, 0.20f },
            { Rarity.Ancient,   0.25f },
            { Rarity.Divine,    0.30f }
        };

        // ── Rarity colors (for UI tinting) ──
        public static readonly Dictionary<Rarity, Color> RarityColors = new()
        {
            { Rarity.Common,    new Color(0.612f, 0.639f, 0.686f) },  // #9ca3af
            { Rarity.Rare,      new Color(0.231f, 0.510f, 0.965f) },  // #3b82f6
            { Rarity.Epic,      new Color(0.545f, 0.361f, 0.965f) },  // #8b5cf6
            { Rarity.Legendary, new Color(0.961f, 0.620f, 0.043f) },  // #f59e0b
            { Rarity.Ancient,   new Color(0.937f, 0.267f, 0.267f) },  // #ef4444
            { Rarity.Divine,    new Color(1f, 0.843f, 0f) }           // #ffd700
        };

        // ── Rarity upgrade costs ──
        public static readonly Dictionary<Rarity, (Rarity next, int cost)> RarityUpgrades = new()
        {
            { Rarity.Common,    (Rarity.Rare,      50) },
            { Rarity.Rare,      (Rarity.Epic,      150) },
            { Rarity.Epic,      (Rarity.Legendary, 400) },
            { Rarity.Legendary, (Rarity.Ancient,   1000) },
            { Rarity.Ancient,   (Rarity.Divine,    2500) }
        };

        // ── Dice base prices & rarity multipliers ──
        public static readonly Dictionary<DiceType, int> DiceBasePrices = new()
        {
            { DiceType.D4,  10 },
            { DiceType.D6,  15 },
            { DiceType.D8,  25 },
            { DiceType.D10, 35 },
            { DiceType.D12, 50 },
            { DiceType.D20, 75 }
        };

        public static readonly Dictionary<Rarity, int> RarityPriceMultiplier = new()
        {
            { Rarity.Common,    1 },
            { Rarity.Rare,      2 },
            { Rarity.Epic,      3 },
            { Rarity.Legendary, 5 },
            { Rarity.Ancient,   8 },
            { Rarity.Divine,    12 }
        };

        public static int GetDicePrice(DiceType type, Rarity rarity)
            => DiceBasePrices[type] * RarityPriceMultiplier[rarity];

        // ── Same-type combos ──
        public static readonly SameTypeCombo[] SameTypeCombos =
        {
            new() { requiredCount = 2, name = "Pair",   damageMultiplier = 1.2f },
            new() { requiredCount = 3, name = "Triple", damageMultiplier = 1.5f },
            new() { requiredCount = 4, name = "Quad",   damageMultiplier = 2.0f }
        };

        // ── Sequential combo ──
        public const string SequentialComboName = "Ascending Chain";
        public const float SequentialComboDamageMultiplier = 1.3f;

        // ── Same-roll combos ──
        public static readonly SameRollCombo[] SameRollCombos =
        {
            new() { requiredCount = 2, name = "Double Roll", bonusDamage = 5 },
            new() { requiredCount = 3, name = "Triple Roll", bonusDamage = 12 },
            new() { requiredCount = 4, name = "Quad Roll",   bonusDamage = 25 }
        };

        // ── All-high (Perfect Execution) ──
        public const string PerfectExecutionName = "Perfect Execution";
        public const int PerfectExecutionBonusDamage = 8;
        public const int PerfectExecutionStaminaBonus = 3;

        // ── Fusion recipes ──
        public static readonly FusionRecipe[] FusionRecipes =
        {
            new() { inputType = DiceType.D4,  inputCount = 2, outputType = DiceType.D6,  outputRarity = Rarity.Common, goldCost = 10 },
            new() { inputType = DiceType.D6,  inputCount = 2, outputType = DiceType.D8,  outputRarity = Rarity.Common, goldCost = 25 },
            new() { inputType = DiceType.D8,  inputCount = 2, outputType = DiceType.D10, outputRarity = Rarity.Rare,   goldCost = 50 },
            new() { inputType = DiceType.D10, inputCount = 2, outputType = DiceType.D12, outputRarity = Rarity.Epic,   goldCost = 100 },
            new() { inputType = DiceType.D12, inputCount = 2, outputType = DiceType.D20, outputRarity = Rarity.Legendary, goldCost = 200 }
        };

        // ── Skills configuration ──
        public static readonly SkillDefinition[] Skills =
        {
            new(SkillType.Vitality,       "Vitality",       "Max Health +10",       10),
            new(SkillType.Endurance,      "Endurance",      "Max Stamina +3",       10),
            new(SkillType.Regeneration,   "Regeneration",   "Health regen +2/rest",  5),
            new(SkillType.Recovery,       "Recovery",       "Stamina regen +2/rest", 5),
            new(SkillType.NaturalArmor,   "Natural Armor",  "Natural armor +1",      8),
            new(SkillType.CombatProwess,  "Combat Prowess", "Extra damage +2",      10),
            new(SkillType.DiceEfficiency, "Dice Mastery",   "Reduce dice costs",     5),
            new(SkillType.Fortune,        "Fortune",        "Better loot +10%",      5)
        };

        // ── Boss definitions (floor → template) ──
        public static readonly Dictionary<int, EnemyTemplate> Bosses = new()
        {
            {
                3, new EnemyTemplate
                {
                    name = "Hobgoblin Warlord", spritePath = "Enemies/hobgoblin_warlord",
                    health = 150, dicePool = new[] { DiceType.D8, DiceType.D8, DiceType.D8 },
                    expReward = 120, goldReward = 100,
                    isBoss = true, ability = BossAbility.Enrage
                }
            },
            {
                6, new EnemyTemplate
                {
                    name = "Vampire Lord", spritePath = "Enemies/vampire_lord",
                    health = 300, dicePool = new[] { DiceType.D10, DiceType.D10, DiceType.D10 },
                    expReward = 250, goldReward = 200,
                    isBoss = true, ability = BossAbility.Lifedrain
                }
            },
            {
                9, new EnemyTemplate
                {
                    name = "Lich King", spritePath = "Enemies/lich_king",
                    health = 450, dicePool = new[] { DiceType.D12, DiceType.D12, DiceType.D10 },
                    expReward = 400, goldReward = 350,
                    isBoss = true, ability = BossAbility.Darkshield
                }
            },
            {
                12, new EnemyTemplate
                {
                    name = "Ancient Wyrm", spritePath = "Enemies/ancient_wyrm",
                    health = 800, dicePool = new[] { DiceType.D20, DiceType.D20, DiceType.D12 },
                    expReward = 1000, goldReward = 1000,
                    isBoss = true, isFinalBoss = true, ability = BossAbility.Dragonrage
                }
            }
        };

        // ── Regular enemies by floor tier ──
        public static readonly Dictionary<int, EnemyTemplate[]> RegularEnemies = new()
        {
            {
                1, new[]
                {
                    new EnemyTemplate { name = "Rat", spritePath = "Enemies/rat", health = 20, dicePool = new[] { DiceType.D4, DiceType.D4 }, expReward = 15, goldReward = 5 },
                    new EnemyTemplate { name = "Rat", spritePath = "Enemies/rat", health = 25, dicePool = new[] { DiceType.D4, DiceType.D6 }, expReward = 18, goldReward = 6 },
                    new EnemyTemplate { name = "Molly the Bandit", spritePath = "Enemies/molly", health = 35, dicePool = new[] { DiceType.D6, DiceType.D4 }, expReward = 25, goldReward = 12 }
                }
            },
            {
                2, new[]
                {
                    new EnemyTemplate { name = "Bandit", spritePath = "Enemies/bandit", health = 35, dicePool = new[] { DiceType.D6, DiceType.D6 }, expReward = 25, goldReward = 12 },
                    new EnemyTemplate { name = "Goblin", spritePath = "Enemies/goblin", health = 30, dicePool = new[] { DiceType.D4, DiceType.D6, DiceType.D6 }, expReward = 22, goldReward = 10 },
                    new EnemyTemplate { name = "Molly the Bandit", spritePath = "Enemies/molly", health = 40, dicePool = new[] { DiceType.D6, DiceType.D6 }, expReward = 28, goldReward = 15 }
                }
            },
            {
                3, new[]
                {
                    new EnemyTemplate { name = "Wolf", spritePath = "Enemies/wolf", health = 45, dicePool = new[] { DiceType.D6, DiceType.D8 }, expReward = 35, goldReward = 15 },
                    new EnemyTemplate { name = "Hobgoblin", spritePath = "Enemies/hobgoblin", health = 50, dicePool = new[] { DiceType.D6, DiceType.D6, DiceType.D8 }, expReward = 40, goldReward = 18 },
                    new EnemyTemplate { name = "Molly the Bandit", spritePath = "Enemies/molly", health = 50, dicePool = new[] { DiceType.D8, DiceType.D6 }, expReward = 35, goldReward = 20 }
                }
            },
            {
                4, new[]
                {
                    new EnemyTemplate { name = "Skeleton", spritePath = "Enemies/skeleton", health = 60, dicePool = new[] { DiceType.D8, DiceType.D8 }, expReward = 50, goldReward = 25 },
                    new EnemyTemplate { name = "Raider", spritePath = "Enemies/raider", health = 65, dicePool = new[] { DiceType.D6, DiceType.D8, DiceType.D8 }, expReward = 55, goldReward = 28 }
                }
            }
        };

        // ── Weapon / Armor generation ──
        public static readonly string[] WeaponNames = { "Sword", "Axe", "Mace", "Dagger", "Spear" };
        public static readonly string[] ArmorNames = { "Leather Armor", "Chain Mail", "Plate Armor", "Robes" };
        public static readonly string[] BossWeaponNames = { "Slayer", "Destroyer", "Annihilator" };

        public static readonly Dictionary<Rarity, int> WeaponBonusBase = new()
        {
            { Rarity.Common, 2 }, { Rarity.Rare, 4 }, { Rarity.Epic, 6 }, { Rarity.Legendary, 8 }
        };

        public static readonly Dictionary<Rarity, int> ArmorProtectionBase = new()
        {
            { Rarity.Common, 2 }, { Rarity.Rare, 4 }, { Rarity.Epic, 6 }, { Rarity.Legendary, 8 }
        };

        // ── Helpers ──
        public static int GetMaxEnemyFloorTier()
        {
            int max = 1;
            foreach (var key in RegularEnemies.Keys)
                if (key > max) max = key;
            return max;
        }

        public static Rarity GetRarityForFloor(int floor)
        {
            float roll = UnityEngine.Random.value;
            if (floor == 1)
                return roll < 0.9f ? Rarity.Common : Rarity.Rare;
            if (floor == 2)
                return roll < 0.7f ? Rarity.Common : Rarity.Rare;
            if (floor <= 4)
            {
                if (roll < 0.5f) return Rarity.Common;
                if (roll < 0.85f) return Rarity.Rare;
                return Rarity.Epic;
            }
            if (roll < 0.3f) return Rarity.Common;
            if (roll < 0.6f) return Rarity.Rare;
            if (roll < 0.85f) return Rarity.Epic;
            return Rarity.Legendary;
        }
    }
}
