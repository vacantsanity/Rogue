using UnityEngine;
using RogueDice.Core;

namespace RogueDice.Dungeon
{
    /// <summary>
    /// Trigger zone that initiates combat, shop, or floor transitions
    /// when the player walks into it.
    /// </summary>
    public class EncounterTrigger : MonoBehaviour
    {
        [HideInInspector]
        public string encounterType;

        private bool triggered;

        void OnTriggerEnter2D(Collider2D other)
        {
            if (triggered) return;
            if (other.GetComponent<Player.PlayerController>() == null) return;

            var gm = GameManager.Instance;
            if (gm == null || gm.CurrentPhase != GameManager.Phase.Exploring) return;

            triggered = true;

            switch (encounterType)
            {
                case "EnemyEncounter":
                case "BossEncounter":
                    gm.EnterCombat();
                    break;

                case "ShopTrigger":
                    gm.SetPhase(GameManager.Phase.Shop);
                    break;

                case "ExitStairs":
                    // Trigger floor transition
                    gm.State.floor++;
                    gm.Log($"Descending to floor {gm.State.floor}...", CombatLogType.Info);
                    gm.DungeonManager.GenerateFloor(gm.State.floor);
                    break;
            }
        }

        /// <summary>Allow re-triggering if the player leaves and comes back.</summary>
        void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponent<Player.PlayerController>() != null)
                triggered = false;
        }
    }
}
