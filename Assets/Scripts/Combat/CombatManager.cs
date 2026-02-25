using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using RogueDice.Core;
using RogueDice.Data;
using RogueDice.Dice;

namespace RogueDice.Combat
{
    /// <summary>
    /// Manages the turn-based combat loop: player attack, combo resolution,
    /// enemy counterattack, and victory/defeat conditions.
    /// </summary>
    public class CombatManager : MonoBehaviour
    {
        GameManager GM => GameManager.Instance;
        GameState S => GM.State;

        public DiceSystem DiceSystem { get; private set; }

        // ── Events for the combat UI / animations ──
        public event Action<List<RollResult>, ComboResult> OnPlayerAttackResolved;
        public event Action<int> OnDamageDealtToEnemy;
        public event Action<List<RollResult>, int> OnEnemyAttackResolved;
        public event Action<int> OnDamageDealtToPlayer;
        public event Action<ComboResult> OnComboTriggered;
        public event Action<string> OnBossAbilityTriggered;

        void Awake()
        {
            DiceSystem = GetComponent<DiceSystem>() ?? gameObject.AddComponent<DiceSystem>();
        }

        // ──────────────────────────────────────────────────────────
        // Player attack
        // ──────────────────────────────────────────────────────────

        /// <summary>
        /// Execute the player's attack with currently selected dice.
        /// Call this from CombatUI when the Attack button is pressed.
        /// Returns true if the attack was valid and executed.
        /// </summary>
        public bool ExecutePlayerAttack()
        {
            if (!DiceSystem.HasSelection || !S.inCombat) return false;

            int staminaCost = DiceSystem.GetTotalSelectedCost();
            if (staminaCost > S.stamina) return false;

            S.stamina -= staminaCost;

            // Detect pre-roll combo
            var preCombo = ComboDetector.DetectPreRollCombo(DiceSystem.SelectedDice);

            // Roll all selected dice
            var rollResults = new List<RollResult>();
            int totalDamage = 0;

            foreach (var die in DiceSystem.SelectedDice)
            {
                int roll = DiceSystem.Roll(die.type, die.rarity);
                rollResults.Add(new RollResult
                {
                    diceType = die.type,
                    rarity = die.rarity,
                    roll = roll
                });
                totalDamage += roll;
            }

            // Detect roll-based combo
            var rollCombo = ComboDetector.DetectRollCombo(rollResults);

            // Use whichever combo is active (pre-roll takes priority if both exist)
            var activeCombo = preCombo.IsValid ? preCombo : rollCombo;

            // Add weapon bonus + combat prowess
            totalDamage += S.weapon.bonus + (S.skills[SkillType.CombatProwess] * 2);

            // Apply combo effects
            if (activeCombo.IsValid)
            {
                if (activeCombo.damageMultiplier > 1f)
                    totalDamage = Mathf.FloorToInt(totalDamage * activeCombo.damageMultiplier);

                totalDamage += activeCombo.bonusDamage;

                if (activeCombo.staminaBonus > 0)
                    S.stamina = Mathf.Min(S.maxStamina, S.stamina + activeCombo.staminaBonus);

                OnComboTriggered?.Invoke(activeCombo);
            }

            // Apply damage to enemy
            S.currentEnemy.health -= totalDamage;

            // Build log message
            string rollText = string.Join(", ", rollResults.ConvertAll(r => $"{r.diceType}: {r.roll}"));
            string logMsg = $"Rolled: {rollText} = {totalDamage} damage!";
            if (activeCombo.IsValid)
                logMsg += $" {activeCombo.name} COMBO!";
            GM.Log(logMsg, CombatLogType.Damage);

            // Fire events for UI/animation
            OnPlayerAttackResolved?.Invoke(rollResults, activeCombo);
            OnDamageDealtToEnemy?.Invoke(totalDamage);

            // Clear selection
            DiceSystem.ClearSelection();

            // Check victory or enemy counterattack
            if (S.currentEnemy.health <= 0)
                GM.EnemyDefeated();
            else
                EnemyTurn();

            GM.NotifyStateChanged();
            return true;
        }

        // ──────────────────────────────────────────────────────────
        // Enemy turn
        // ──────────────────────────────────────────────────────────

        public void EnemyTurn()
        {
            var enemy = S.currentEnemy;
            S.bossState.turnCounter++;

            var actualPool = new List<DiceType>(enemy.dicePool);

            // Boss special abilities
            if (enemy.isBoss)
            {
                switch (enemy.ability)
                {
                    case BossAbility.Enrage:
                        if (!S.bossState.enraged && enemy.health <= enemy.maxHealth * 0.5f)
                        {
                            S.bossState.enraged = true;
                            actualPool.Add(DiceType.D6);
                            GM.Log($"{enemy.name} becomes ENRAGED!", CombatLogType.Danger);
                            OnBossAbilityTriggered?.Invoke("Enrage");
                        }
                        break;

                    case BossAbility.Dragonrage:
                        if (S.bossState.turnCounter % 3 == 0)
                        {
                            actualPool.Add(DiceType.D12);
                            GM.Log($"{enemy.name} unleashes DRAGON RAGE!", CombatLogType.Danger);
                            OnBossAbilityTriggered?.Invoke("Dragon Rage");
                        }
                        break;
                }
            }

            // Roll enemy dice
            var enemyRolls = new List<RollResult>();
            int totalDamage = 0;
            foreach (var diceType in actualPool)
            {
                int roll = DiceSystem.Roll(diceType);
                enemyRolls.Add(new RollResult { diceType = diceType, roll = roll });
                totalDamage += roll;
            }

            // Apply player armor
            int totalArmor = S.skills[SkillType.NaturalArmor];
            if (S.armor != null)
                totalArmor += S.armor.protection;
            int finalDamage = Mathf.Max(1, totalDamage - totalArmor);

            S.health -= finalDamage;

            // Lifedrain boss ability
            if (enemy.isBoss && enemy.ability == BossAbility.Lifedrain)
            {
                int healAmount = Mathf.FloorToInt(finalDamage * 0.5f);
                enemy.health = Mathf.Min(enemy.maxHealth, enemy.health + healAmount);
                GM.Log($"{enemy.name} drains life and heals {healAmount} HP!", CombatLogType.Heal);
            }

            // Log
            string rollText = string.Join(", ", enemyRolls.ConvertAll(r => $"{r.diceType}: {r.roll}"));
            GM.Log($"{enemy.name} rolls: {rollText} = {finalDamage} damage!", CombatLogType.Damage);

            // Fire events
            OnEnemyAttackResolved?.Invoke(enemyRolls, finalDamage);
            OnDamageDealtToPlayer?.Invoke(finalDamage);

            // Check death
            if (S.health <= 0)
                GM.PlayerDied();
        }
    }
}
