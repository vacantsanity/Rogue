using System;
using UnityEngine;
using RogueDice.Data;
using RogueDice.Combat;
using RogueDice.Dungeon;

namespace RogueDice.Core
{
    /// <summary>
    /// Top-level singleton that owns the game state and orchestrates scene flow.
    /// Persists across scenes via DontDestroyOnLoad.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        // ── Current game phase ──
        public enum Phase { MainMenu, Exploring, Combat, Shop, Rest, GameOver, Victory }

        [Header("Runtime")]
        [SerializeField] private Phase currentPhase = Phase.MainMenu;
        public Phase CurrentPhase => currentPhase;

        // ── State ──
        public GameState State { get; private set; }

        // ── Events ──
        public event Action<Phase, Phase> OnPhaseChanged;    // (old, new)
        public event Action OnStateChanged;                  // any stat mutation
        public event Action<string, CombatLogType> OnCombatLog;
        public event Action<EnemyRuntimeData> OnEnemySpawned;
        public event Action OnEnemyDefeated;
        public event Action OnPlayerDied;
        public event Action OnVictory;
        public event Action<int> OnFloorChanged;

        // ── References (assigned in scene or found at runtime) ──
        public CombatManager CombatManager { get; private set; }
        public DungeonManager DungeonManager { get; private set; }

        // ──────────────────────────────────────────────────────────
        // Lifecycle
        // ──────────────────────────────────────────────────────────
        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            CombatManager = GetComponentInChildren<CombatManager>()
                ?? gameObject.AddComponent<CombatManager>();
            DungeonManager = GetComponentInChildren<DungeonManager>()
                ?? gameObject.AddComponent<DungeonManager>();
        }

        // ──────────────────────────────────────────────────────────
        // New / Load Game
        // ──────────────────────────────────────────────────────────
        public void StartNewGame()
        {
            State = GameState.NewGame();
            SetPhase(Phase.Exploring);
            DungeonManager.GenerateFloor(State.floor);
            NotifyStateChanged();
            Log("A new adventure begins!", CombatLogType.Info);
        }

        public void LoadGameState(GameState loaded)
        {
            State = loaded;
            if (State.inCombat && State.currentEnemy != null)
                SetPhase(Phase.Combat);
            else
                SetPhase(Phase.Exploring);
            NotifyStateChanged();
        }

        // ──────────────────────────────────────────────────────────
        // Phase transitions
        // ──────────────────────────────────────────────────────────
        public void SetPhase(Phase next)
        {
            if (next == currentPhase) return;
            var prev = currentPhase;
            currentPhase = next;
            OnPhaseChanged?.Invoke(prev, next);
        }

        // ──────────────────────────────────────────────────────────
        // Combat entry / exit
        // ──────────────────────────────────────────────────────────
        public void EnterCombat()
        {
            SpawnEnemy();
            SetPhase(Phase.Combat);
        }

        public void SpawnEnemy()
        {
            int floor = State.floor;

            if (floor % 3 == 0 && GameConfig.Bosses.TryGetValue(floor, out var bossTpl))
            {
                State.currentEnemy = EnemyRuntimeData.FromTemplate(bossTpl);
                State.bossState = new BossRuntimeState();
                State.inCombat = true;

                if (bossTpl.isFinalBoss)
                    Log($"FINAL BOSS: {bossTpl.name} awakens!", CombatLogType.Danger);
                else
                    Log($"BOSS: {bossTpl.name} appears!", CombatLogType.Danger);
            }
            else
            {
                int maxTier = GameConfig.GetMaxEnemyFloorTier();
                int tier = Mathf.Min(floor, maxTier);
                var pool = GameConfig.RegularEnemies[tier];
                var template = pool[UnityEngine.Random.Range(0, pool.Length)];
                State.currentEnemy = EnemyRuntimeData.FromTemplate(template);
                State.inCombat = true;
            }

            OnEnemySpawned?.Invoke(State.currentEnemy);
            NotifyStateChanged();
        }

        public void EnemyDefeated()
        {
            var enemy = State.currentEnemy;
            State.experience += enemy.expReward;
            State.gold += enemy.goldReward;
            State.inCombat = false;

            Log($"{enemy.name} defeated! +{enemy.expReward} XP, +{enemy.goldReward} gold", CombatLogType.Loot);
            OnEnemyDefeated?.Invoke();

            if (enemy.isFinalBoss)
            {
                SetPhase(Phase.Victory);
                OnVictory?.Invoke();
                return;
            }

            if (enemy.isBoss)
            {
                int bonusGold = State.floor * 25;
                State.gold += bonusGold;
                Log($"Boss bonus: +{bonusGold} gold!", CombatLogType.Loot);
                DropBossWeapon();
            }
            else
            {
                DropRegularLoot();
            }

            SaveSystem.AutoSave(State);

            if (State.experience >= State.expNeeded)
                LevelUp();
            else
                EnterRestPhase();
        }

        public void PlayerDied()
        {
            State.inCombat = false;
            Log("You have been defeated! Game Over!", CombatLogType.Danger);
            SetPhase(Phase.GameOver);
            OnPlayerDied?.Invoke();
        }

        // ──────────────────────────────────────────────────────────
        // Leveling
        // ──────────────────────────────────────────────────────────
        void LevelUp()
        {
            State.floor++;
            State.experience = 0;
            int skillPointsGained = (State.floor % 3 == 0) ? 2 : 1;
            State.skillPoints += skillPointsGained;
            float multiplier = State.floor <= 5 ? 1.2f : 1.4f;
            State.expNeeded = Mathf.FloorToInt(State.expNeeded * multiplier);
            State.stamina = State.maxStamina;

            Log($"Floor {State.floor} reached! +{skillPointsGained} skill points!", CombatLogType.Heal);
            OnFloorChanged?.Invoke(State.floor);
            SaveSystem.AutoSave(State);
            NotifyStateChanged();

            DungeonManager.GenerateFloor(State.floor);
            SetPhase(Phase.Exploring);
        }

        void EnterRestPhase()
        {
            int baseRecovery = UnityEngine.Random.Range(
                GameConfig.RestBaseRecoveryMin, GameConfig.RestBaseRecoveryMax + 1);
            int skillBonus = State.skills[SkillType.Recovery] * 2;
            int staminaRecovery = baseRecovery + skillBonus;
            int oldStamina = State.stamina;
            State.stamina = Mathf.Min(State.maxStamina, State.stamina + staminaRecovery);
            int actualRecovery = State.stamina - oldStamina;

            int healthRegen = State.skills[SkillType.Regeneration] * 2;
            if (healthRegen > 0)
                State.health = Mathf.Min(State.maxHealth, State.health + healthRegen);

            string msg = $"Rested and recovered {actualRecovery} stamina";
            if (healthRegen > 0)
                msg += $" and {healthRegen} health";
            Log(msg, CombatLogType.Heal);

            SetPhase(Phase.Rest);
            NotifyStateChanged();
        }

        /// <summary>Called by UI when rest animation is done.</summary>
        public void OnRestComplete()
        {
            SetPhase(Phase.Exploring);
        }

        // ──────────────────────────────────────────────────────────
        // Skills
        // ──────────────────────────────────────────────────────────
        public bool UpgradeSkill(SkillType skill)
        {
            var def = Array.Find(GameConfig.Skills, s => s.type == skill);
            if (def == null) return false;
            if (State.skillPoints <= 0) return false;
            if (State.skills[skill] >= def.maxLevel) return false;

            State.skillPoints--;
            State.skills[skill]++;
            ApplySkillEffects();
            NotifyStateChanged();
            Log($"{def.displayName} increased to level {State.skills[skill]}!", CombatLogType.Heal);
            SaveSystem.AutoSave(State);
            return true;
        }

        void ApplySkillEffects()
        {
            int newMaxHealth = GameConfig.StartMaxHealth + (State.skills[SkillType.Vitality] * 10);
            if (newMaxHealth > State.maxHealth)
            {
                int increase = newMaxHealth - State.maxHealth;
                State.maxHealth = newMaxHealth;
                State.health += increase;
            }

            int newMaxStamina = GameConfig.StartMaxStamina + (State.skills[SkillType.Endurance] * 3);
            if (newMaxStamina > State.maxStamina)
            {
                int increase = newMaxStamina - State.maxStamina;
                State.maxStamina = newMaxStamina;
                State.stamina += increase;
            }
        }

        // ──────────────────────────────────────────────────────────
        // Potions
        // ──────────────────────────────────────────────────────────
        public bool UseHealthPotion()
        {
            if (State.healthPotions <= 0 || State.health >= State.maxHealth) return false;
            State.healthPotions--;
            int heal = UnityEngine.Random.Range(GameConfig.HealthPotionMinHeal, GameConfig.HealthPotionMaxHeal + 1);
            State.health = Mathf.Min(State.maxHealth, State.health + heal);
            Log($"Health potion healed {heal} HP!", CombatLogType.Heal);
            NotifyStateChanged();
            SaveSystem.AutoSave(State);
            return true;
        }

        public bool UseStaminaPotion()
        {
            if (State.staminaPotions <= 0 || State.stamina >= State.maxStamina) return false;
            State.staminaPotions--;
            int restore = UnityEngine.Random.Range(GameConfig.StaminaPotionMinRestore, GameConfig.StaminaPotionMaxRestore + 1);
            State.stamina = Mathf.Min(State.maxStamina, State.stamina + restore);
            Log($"Stamina potion restored {restore} stamina!", CombatLogType.Heal);
            NotifyStateChanged();
            SaveSystem.AutoSave(State);
            return true;
        }

        public void Rest()
        {
            if (!State.inCombat) return;
            State.stamina = Mathf.Min(State.maxStamina, State.stamina + GameConfig.RestStaminaRecovery);
            Log($"You rest and recover {GameConfig.RestStaminaRecovery} stamina.", CombatLogType.Heal);
            // Enemy still attacks
            CombatManager.EnemyTurn();
            NotifyStateChanged();
        }

        // ──────────────────────────────────────────────────────────
        // Loot
        // ──────────────────────────────────────────────────────────
        void DropBossWeapon()
        {
            string wName = GameConfig.BossWeaponNames[UnityEngine.Random.Range(0, GameConfig.BossWeaponNames.Length)];
            int bonus = 8 + UnityEngine.Random.Range(0, 5);
            State.weapon = new Weapon($"Epic {wName}", bonus);
            Log($"BOSS LOOT: {State.weapon.name}! (+{bonus} damage)", CombatLogType.Loot);
        }

        void DropRegularLoot()
        {
            int floor = State.floor;
            float fortuneBonus = State.skills[SkillType.Fortune] * 0.1f;
            float roll = UnityEngine.Random.value * (1f + fortuneBonus);

            if (roll < (0.25f + fortuneBonus) && floor > 3)
            {
                var rarity = GameConfig.GetRarityForFloor(floor);
                if (GameConfig.WeaponBonusBase.TryGetValue(rarity, out int baseBonus))
                {
                    int bonus = baseBonus + UnityEngine.Random.Range(0, 3);
                    if (bonus > State.weapon.bonus)
                    {
                        string wName = GameConfig.WeaponNames[UnityEngine.Random.Range(0, GameConfig.WeaponNames.Length)];
                        State.weapon = new Weapon($"{rarity} {wName}", bonus);
                        Log($"Found {State.weapon.name}! (+{bonus} damage)", CombatLogType.Loot);
                    }
                }
            }
            else if (roll < (0.5f + fortuneBonus) && floor > 3)
            {
                var rarity = GameConfig.GetRarityForFloor(floor);
                if (GameConfig.ArmorProtectionBase.TryGetValue(rarity, out int baseProt))
                {
                    int prot = baseProt + UnityEngine.Random.Range(0, 3);
                    int currentProt = State.armor?.protection ?? 0;
                    if (prot > currentProt)
                    {
                        string aName = GameConfig.ArmorNames[UnityEngine.Random.Range(0, GameConfig.ArmorNames.Length)];
                        State.armor = new Armor($"{rarity} {aName}", prot);
                        Log($"Found {State.armor.name}! ({prot} protection)", CombatLogType.Loot);
                    }
                }
            }
            else if (roll < (1f + fortuneBonus))
            {
                if (UnityEngine.Random.value < 0.6f)
                {
                    State.healthPotions++;
                    Log("Found Health Potion!", CombatLogType.Loot);
                }
                else
                {
                    State.staminaPotions++;
                    Log("Found Stamina Potion!", CombatLogType.Loot);
                }
            }
        }

        // ──────────────────────────────────────────────────────────
        // Helpers
        // ──────────────────────────────────────────────────────────
        public void NotifyStateChanged() => OnStateChanged?.Invoke();

        public void Log(string message, CombatLogType type = CombatLogType.Info)
        {
            OnCombatLog?.Invoke(message, type);
        }
    }

    public enum CombatLogType { Info, Damage, Heal, Loot, Danger, Save }
}
