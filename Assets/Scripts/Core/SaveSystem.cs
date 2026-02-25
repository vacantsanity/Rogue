using System;
using UnityEngine;

namespace RogueDice.Core
{
    /// <summary>
    /// JSON-based save/load system using PlayerPrefs (works on iOS + Android).
    /// </summary>
    public static class SaveSystem
    {
        private const string SaveKeyPrefix = "RogueDiceSave_";
        private const string AutoSaveSlotKey = "RogueDiceAutoSave";

        // ──────────────────────────────────────────────────────────
        // Save
        // ──────────────────────────────────────────────────────────
        public static bool Save(GameState state, int slot)
        {
            try
            {
                var wrapper = new SaveWrapper
                {
                    state = state.Clone(),
                    timestamp = DateTime.UtcNow.ToString("o"),
                    version = Data.GameConfig.GameVersion
                };
                string json = JsonUtility.ToJson(wrapper, false);
                PlayerPrefs.SetString(SaveKeyPrefix + slot, json);
                PlayerPrefs.Save();
                Debug.Log($"[SaveSystem] Saved to slot {slot}");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] Save failed: {e.Message}");
                return false;
            }
        }

        public static void AutoSave(GameState state)
        {
            Save(state, 0);
        }

        // ──────────────────────────────────────────────────────────
        // Load
        // ──────────────────────────────────────────────────────────
        public static GameState Load(int slot)
        {
            try
            {
                string key = SaveKeyPrefix + slot;
                if (!PlayerPrefs.HasKey(key))
                {
                    Debug.Log($"[SaveSystem] No save in slot {slot}");
                    return null;
                }

                string json = PlayerPrefs.GetString(key);
                var wrapper = JsonUtility.FromJson<SaveWrapper>(json);

                if (wrapper?.state == null)
                {
                    Debug.LogWarning("[SaveSystem] Invalid save data");
                    return null;
                }

                ValidateState(wrapper.state);
                return wrapper.state;
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] Load failed: {e.Message}");
                return null;
            }
        }

        // ──────────────────────────────────────────────────────────
        // Slot info
        // ──────────────────────────────────────────────────────────
        public static bool HasSave(int slot)
        {
            return PlayerPrefs.HasKey(SaveKeyPrefix + slot);
        }

        public static string GetSaveTimestamp(int slot)
        {
            try
            {
                string key = SaveKeyPrefix + slot;
                if (!PlayerPrefs.HasKey(key)) return null;
                string json = PlayerPrefs.GetString(key);
                var wrapper = JsonUtility.FromJson<SaveWrapper>(json);
                return wrapper?.timestamp;
            }
            catch
            {
                return null;
            }
        }

        public static void DeleteSave(int slot)
        {
            PlayerPrefs.DeleteKey(SaveKeyPrefix + slot);
            PlayerPrefs.Save();
        }

        // ──────────────────────────────────────────────────────────
        // Validation
        // ──────────────────────────────────────────────────────────
        static void ValidateState(GameState state)
        {
            if (state.skills == null)
            {
                state.skills = new System.Collections.Generic.Dictionary<Data.SkillType, int>();
                foreach (Data.SkillType st in Enum.GetValues(typeof(Data.SkillType)))
                    state.skills[st] = 0;
            }

            if (state.dice == null)
                state.dice = new System.Collections.Generic.List<Data.DiceEntry>();

            if (state.weapon == null)
                state.weapon = new Data.Weapon("Bare Hands", 0);

            if (state.bossState == null)
                state.bossState = new BossRuntimeState();

            state.health = Mathf.Clamp(state.health, 0, state.maxHealth);
            state.stamina = Mathf.Clamp(state.stamina, 0, state.maxStamina);
        }

        // ──────────────────────────────────────────────────────────
        // Internal wrapper
        // ──────────────────────────────────────────────────────────
        [Serializable]
        private class SaveWrapper
        {
            public GameState state;
            public string timestamp;
            public string version;
        }
    }
}
