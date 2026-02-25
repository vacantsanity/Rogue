using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using RogueDice.Data;
using RogueDice.Dice;

namespace RogueDice.Combat
{
    /// <summary>
    /// Result of a combo detection.
    /// </summary>
    public class ComboResult
    {
        public string name;
        public string description;
        public ComboType type;
        public float damageMultiplier = 1f;
        public int bonusDamage;
        public int staminaBonus;

        public bool IsValid => type != ComboType.None;
    }

    public enum ComboType { None, SameType, Sequential, SameRoll, AllHigh }

    /// <summary>
    /// Detects combos from dice selection (pre-roll) and dice results (post-roll).
    /// Mirrors the original JS combo detection logic exactly.
    /// </summary>
    public static class ComboDetector
    {
        // ──────────────────────────────────────────────────────────
        // Pre-roll combo: based on selected dice types
        // ──────────────────────────────────────────────────────────
        public static ComboResult DetectPreRollCombo(List<DiceSystem.SelectedDie> selectedDice)
        {
            if (selectedDice == null || selectedDice.Count < 2)
                return new ComboResult { type = ComboType.None };

            // Group by dice type
            var groups = new Dictionary<DiceType, int>();
            foreach (var d in selectedDice)
            {
                if (!groups.ContainsKey(d.type))
                    groups[d.type] = 0;
                groups[d.type]++;
            }

            // Check same-type combos (highest count first)
            foreach (var kvp in groups.OrderByDescending(g => g.Value))
            {
                if (kvp.Value >= 2)
                {
                    foreach (var combo in GameConfig.SameTypeCombos.OrderByDescending(c => c.requiredCount))
                    {
                        if (kvp.Value >= combo.requiredCount)
                        {
                            return new ComboResult
                            {
                                name = combo.name,
                                description = $"{combo.damageMultiplier}x damage",
                                type = ComboType.SameType,
                                damageMultiplier = combo.damageMultiplier
                            };
                        }
                    }
                }
            }

            // Check sequential combo (d4, d6, d8 ... ascending by 2)
            if (selectedDice.Count >= 3)
            {
                var uniqueTypes = selectedDice
                    .Select(d => d.type)
                    .Distinct()
                    .OrderBy(t => (int)t)
                    .ToList();

                if (uniqueTypes.Count >= 3)
                {
                    bool sequential = true;
                    for (int i = 1; i < uniqueTypes.Count; i++)
                    {
                        if ((int)uniqueTypes[i] != (int)uniqueTypes[i - 1] + 2)
                        {
                            sequential = false;
                            break;
                        }
                    }

                    if (sequential)
                    {
                        return new ComboResult
                        {
                            name = GameConfig.SequentialComboName,
                            description = $"{GameConfig.SequentialComboDamageMultiplier}x damage",
                            type = ComboType.Sequential,
                            damageMultiplier = GameConfig.SequentialComboDamageMultiplier
                        };
                    }
                }
            }

            return new ComboResult { type = ComboType.None };
        }

        // ──────────────────────────────────────────────────────────
        // Post-roll combo: based on actual rolled values
        // ──────────────────────────────────────────────────────────
        public static ComboResult DetectRollCombo(List<RollResult> rollResults)
        {
            if (rollResults == null || rollResults.Count < 2)
                return new ComboResult { type = ComboType.None };

            // Group by rolled value
            var rollGroups = new Dictionary<int, int>();
            foreach (var r in rollResults)
            {
                if (!rollGroups.ContainsKey(r.roll))
                    rollGroups[r.roll] = 0;
                rollGroups[r.roll]++;
            }

            // Check same-roll combos
            foreach (var kvp in rollGroups.OrderByDescending(g => g.Value))
            {
                if (kvp.Value >= 2)
                {
                    foreach (var combo in GameConfig.SameRollCombos.OrderByDescending(c => c.requiredCount))
                    {
                        if (kvp.Value >= combo.requiredCount)
                        {
                            return new ComboResult
                            {
                                name = combo.name,
                                description = $"All rolled {kvp.Key}!",
                                type = ComboType.SameRoll,
                                bonusDamage = combo.bonusDamage
                            };
                        }
                    }
                }
            }

            // Check all-high rolls (>= 75% of max)
            bool allHigh = rollResults.All(r =>
            {
                int maxVal = (int)r.diceType;
                return r.roll >= Mathf.CeilToInt(maxVal * 0.75f);
            });

            if (allHigh)
            {
                return new ComboResult
                {
                    name = GameConfig.PerfectExecutionName,
                    description = "All high rolls!",
                    type = ComboType.AllHigh,
                    bonusDamage = GameConfig.PerfectExecutionBonusDamage,
                    staminaBonus = GameConfig.PerfectExecutionStaminaBonus
                };
            }

            return new ComboResult { type = ComboType.None };
        }
    }

    public struct RollResult
    {
        public DiceType diceType;
        public Rarity rarity;
        public int roll;
    }
}
