using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using RogueDice.Core;
using RogueDice.Data;

namespace RogueDice.Dice
{
    /// <summary>
    /// Handles dice rolling, inventory management, fusion, and rarity upgrades.
    /// </summary>
    public class DiceSystem : MonoBehaviour
    {
        GameManager GM => GameManager.Instance;
        GameState S => GM.State;

        // ── Currently selected dice for an attack ──
        public List<SelectedDie> SelectedDice { get; private set; } = new();

        public struct SelectedDie
        {
            public int groupIndex;   // index into State.dice
            public int instanceIndex; // which copy within that group
            public DiceType type;
            public Rarity rarity;
        }

        // ──────────────────────────────────────────────────────────
        // Rolling
        // ──────────────────────────────────────────────────────────

        /// <summary>Roll a single die, applying rarity reroll.</summary>
        public static int Roll(DiceType type, Rarity rarity = Rarity.Common)
        {
            int sides = (int)type;
            int roll = Random.Range(1, sides + 1);

            float threshold = GameConfig.RarityRerollThresholds[rarity];
            if (threshold > 0f)
            {
                int lowCutoff = Mathf.CeilToInt(sides * threshold);
                if (roll <= lowCutoff)
                    roll = Random.Range(1, sides + 1);
            }

            return roll;
        }

        // ──────────────────────────────────────────────────────────
        // Stamina
        // ──────────────────────────────────────────────────────────

        public int GetEffectiveStaminaCost(DiceType type)
        {
            int baseCost = GameConfig.StaminaCosts[type];
            if (S.skills[SkillType.DiceEfficiency] >= 5)
                baseCost = Mathf.Max(1, baseCost - 1);
            return baseCost;
        }

        public int GetTotalSelectedCost()
        {
            return SelectedDice.Sum(d => GetEffectiveStaminaCost(d.type));
        }

        // ──────────────────────────────────────────────────────────
        // Selection
        // ──────────────────────────────────────────────────────────

        public bool CanSelectDie(int groupIndex, int instanceIndex)
        {
            var entry = S.dice[groupIndex];
            int cost = GetEffectiveStaminaCost(entry.type);
            int projectedCost = GetTotalSelectedCost() + cost;
            return projectedCost <= S.stamina;
        }

        public bool ToggleSelection(int groupIndex, int instanceIndex)
        {
            int idx = SelectedDice.FindIndex(d =>
                d.groupIndex == groupIndex && d.instanceIndex == instanceIndex);

            if (idx >= 0)
            {
                SelectedDice.RemoveAt(idx);
                return false; // deselected
            }

            if (!CanSelectDie(groupIndex, instanceIndex))
                return false;

            var entry = S.dice[groupIndex];
            SelectedDice.Add(new SelectedDie
            {
                groupIndex = groupIndex,
                instanceIndex = instanceIndex,
                type = entry.type,
                rarity = entry.rarity
            });
            return true; // selected
        }

        public void ClearSelection() => SelectedDice.Clear();

        public bool HasSelection => SelectedDice.Count > 0;

        // ──────────────────────────────────────────────────────────
        // Inventory helpers
        // ──────────────────────────────────────────────────────────

        /// <summary>Add dice to inventory, merging with existing group if possible.</summary>
        public void AddToInventory(DiceType type, Rarity rarity, int count = 1)
        {
            var existing = S.dice.Find(d => d.type == type && d.rarity == rarity);
            if (existing != null)
                existing.count += count;
            else
                S.dice.Add(new DiceEntry(type, rarity, count));
        }

        /// <summary>Remove one die from a group. Returns false if not enough.</summary>
        public bool RemoveFromInventory(DiceType type, Rarity rarity, int count = 1)
        {
            var entry = S.dice.Find(d => d.type == type && d.rarity == rarity);
            if (entry == null || entry.count < count) return false;

            entry.count -= count;
            if (entry.count <= 0)
                S.dice.Remove(entry);
            return true;
        }

        /// <summary>Get a flat list of all individual dice (for display in selection grid).</summary>
        public List<(int groupIndex, int instanceIndex, DiceType type, Rarity rarity)> GetFlatDiceList()
        {
            var list = new List<(int, int, DiceType, Rarity)>();
            for (int g = 0; g < S.dice.Count; g++)
            {
                var group = S.dice[g];
                for (int i = 0; i < group.count; i++)
                    list.Add((g, i, group.type, group.rarity));
            }
            // Sort by dice sides ascending
            list.Sort((a, b) => ((int)a.type).CompareTo((int)b.type));
            return list;
        }

        // ──────────────────────────────────────────────────────────
        // Fusion
        // ──────────────────────────────────────────────────────────

        public bool CanFuse(FusionRecipe recipe)
        {
            var entry = S.dice.Find(d => d.type == recipe.inputType);
            return entry != null
                && entry.count >= recipe.inputCount
                && S.gold >= recipe.goldCost;
        }

        public bool Fuse(FusionRecipe recipe)
        {
            if (!CanFuse(recipe)) return false;

            if (!RemoveFromInventory(recipe.inputType, Rarity.Common, recipe.inputCount))
            {
                // Try any rarity of the input type
                var entry = S.dice.Find(d => d.type == recipe.inputType && d.count >= recipe.inputCount);
                if (entry == null) return false;
                entry.count -= recipe.inputCount;
                if (entry.count <= 0) S.dice.Remove(entry);
            }

            S.gold -= recipe.goldCost;
            AddToInventory(recipe.outputType, recipe.outputRarity);

            GM.Log($"Fused {recipe.inputCount}x {recipe.inputType} -> {recipe.outputType} ({recipe.outputRarity})!",
                CombatLogType.Loot);
            GM.NotifyStateChanged();
            SaveSystem.AutoSave(S);
            return true;
        }

        // ──────────────────────────────────────────────────────────
        // Rarity upgrade
        // ──────────────────────────────────────────────────────────

        public bool CanUpgradeRarity(int diceGroupIndex)
        {
            if (diceGroupIndex < 0 || diceGroupIndex >= S.dice.Count) return false;
            var entry = S.dice[diceGroupIndex];
            if (!GameConfig.RarityUpgrades.TryGetValue(entry.rarity, out var upgrade)) return false;
            return entry.count > 0 && S.gold >= upgrade.cost;
        }

        public bool UpgradeRarity(int diceGroupIndex)
        {
            if (!CanUpgradeRarity(diceGroupIndex)) return false;

            var entry = S.dice[diceGroupIndex];
            var (nextRarity, cost) = GameConfig.RarityUpgrades[entry.rarity];
            var diceType = entry.type;
            var oldRarity = entry.rarity;

            entry.count--;
            if (entry.count <= 0)
                S.dice.RemoveAt(diceGroupIndex);

            S.gold -= cost;
            AddToInventory(diceType, nextRarity);

            GM.Log($"Upgraded {diceType} from {oldRarity} to {nextRarity}!", CombatLogType.Loot);
            GM.NotifyStateChanged();
            SaveSystem.AutoSave(S);
            return true;
        }
    }
}
