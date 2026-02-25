using System;
using System.Collections.Generic;
using RogueDice.Data;

namespace RogueDice.Core
{
    /// <summary>
    /// Serializable snapshot of the entire game. Used for save/load and runtime state.
    /// </summary>
    [Serializable]
    public class GameState
    {
        // ── Player ──
        public int health;
        public int maxHealth;
        public int stamina;
        public int maxStamina;
        public int experience;
        public int expNeeded;
        public int floor;
        public int gold;
        public int healthPotions;
        public int staminaPotions;
        public int skillPoints;
        public Dictionary<SkillType, int> skills;
        public Weapon weapon;
        public Armor armor;

        // ── Dice inventory ──
        public List<DiceEntry> dice;

        // ── Combat ──
        public bool inCombat;
        public EnemyRuntimeData currentEnemy;
        public BossRuntimeState bossState;

        public string gameVersion;

        /// <summary>Create a fresh new-game state.</summary>
        public static GameState NewGame()
        {
            var state = new GameState
            {
                health = GameConfig.StartHealth,
                maxHealth = GameConfig.StartMaxHealth,
                stamina = GameConfig.StartStamina,
                maxStamina = GameConfig.StartMaxStamina,
                experience = 0,
                expNeeded = GameConfig.StartExpNeeded,
                floor = 1,
                gold = GameConfig.StartGold,
                healthPotions = GameConfig.StartHealthPotions,
                staminaPotions = GameConfig.StartStaminaPotions,
                skillPoints = GameConfig.StartSkillPoints,
                skills = new Dictionary<SkillType, int>(),
                weapon = new Weapon("Bare Hands", 0),
                armor = null,
                dice = new List<DiceEntry>
                {
                    new(DiceType.D6, Rarity.Common, 3),
                    new(DiceType.D4, Rarity.Common, 2),
                    new(DiceType.D8, Rarity.Rare, 1)
                },
                inCombat = false,
                currentEnemy = null,
                bossState = new BossRuntimeState(),
                gameVersion = GameConfig.GameVersion
            };

            foreach (SkillType st in Enum.GetValues(typeof(SkillType)))
                state.skills[st] = 0;

            return state;
        }

        /// <summary>Deep clone for save data.</summary>
        public GameState Clone()
        {
            var clone = new GameState
            {
                health = health,
                maxHealth = maxHealth,
                stamina = stamina,
                maxStamina = maxStamina,
                experience = experience,
                expNeeded = expNeeded,
                floor = floor,
                gold = gold,
                healthPotions = healthPotions,
                staminaPotions = staminaPotions,
                skillPoints = skillPoints,
                skills = new Dictionary<SkillType, int>(skills),
                weapon = weapon != null ? new Weapon(weapon.name, weapon.bonus) : null,
                armor = armor != null ? new Armor(armor.name, armor.protection) : null,
                dice = new List<DiceEntry>(),
                inCombat = inCombat,
                currentEnemy = currentEnemy?.Clone(),
                bossState = bossState?.Clone() ?? new BossRuntimeState(),
                gameVersion = gameVersion
            };

            foreach (var d in dice)
                clone.dice.Add(d.Clone());

            return clone;
        }
    }

    /// <summary>
    /// Runtime data for the enemy currently in combat.
    /// </summary>
    [Serializable]
    public class EnemyRuntimeData
    {
        public string name;
        public string spritePath;
        public int health;
        public int maxHealth;
        public DiceType[] dicePool;
        public int expReward;
        public int goldReward;
        public bool isBoss;
        public bool isFinalBoss;
        public BossAbility ability;

        public static EnemyRuntimeData FromTemplate(EnemyTemplate t)
        {
            return new EnemyRuntimeData
            {
                name = t.name,
                spritePath = t.spritePath,
                health = t.health,
                maxHealth = t.health,
                dicePool = (DiceType[])t.dicePool.Clone(),
                expReward = t.expReward,
                goldReward = t.goldReward,
                isBoss = t.isBoss,
                isFinalBoss = t.isFinalBoss,
                ability = t.ability
            };
        }

        public EnemyRuntimeData Clone()
        {
            return new EnemyRuntimeData
            {
                name = name,
                spritePath = spritePath,
                health = health,
                maxHealth = maxHealth,
                dicePool = (DiceType[])dicePool.Clone(),
                expReward = expReward,
                goldReward = goldReward,
                isBoss = isBoss,
                isFinalBoss = isFinalBoss,
                ability = ability
            };
        }
    }

    [Serializable]
    public class BossRuntimeState
    {
        public bool enraged;
        public int turnCounter;

        public BossRuntimeState Clone() => new() { enraged = enraged, turnCounter = turnCounter };
    }
}
