using UnityEngine;
using UnityEngine.UI;
using TMPro;
using RogueDice.Core;
using RogueDice.Data;

namespace RogueDice.UI
{
    /// <summary>
    /// Main HUD overlay showing player stats (health, stamina, XP, gold, floor).
    /// Always visible during exploration and combat.
    /// </summary>
    public class HUD : MonoBehaviour
    {
        [Header("Health")]
        [SerializeField] private Slider healthBar;
        [SerializeField] private TextMeshProUGUI healthText;

        [Header("Stamina")]
        [SerializeField] private Slider staminaBar;
        [SerializeField] private TextMeshProUGUI staminaText;

        [Header("Experience")]
        [SerializeField] private Slider expBar;
        [SerializeField] private TextMeshProUGUI expText;

        [Header("Stats")]
        [SerializeField] private TextMeshProUGUI goldText;
        [SerializeField] private TextMeshProUGUI floorText;
        [SerializeField] private TextMeshProUGUI weaponText;
        [SerializeField] private TextMeshProUGUI armorText;

        [Header("Potions")]
        [SerializeField] private TextMeshProUGUI healthPotionCount;
        [SerializeField] private TextMeshProUGUI staminaPotionCount;
        [SerializeField] private Button healthPotionButton;
        [SerializeField] private Button staminaPotionButton;

        void Start()
        {
            if (healthPotionButton != null)
                healthPotionButton.onClick.AddListener(() => GameManager.Instance?.UseHealthPotion());
            if (staminaPotionButton != null)
                staminaPotionButton.onClick.AddListener(() => GameManager.Instance?.UseStaminaPotion());

            var gm = GameManager.Instance;
            if (gm != null)
                gm.OnStateChanged += Refresh;
        }

        void OnDestroy()
        {
            var gm = GameManager.Instance;
            if (gm != null)
                gm.OnStateChanged -= Refresh;
        }

        public void Refresh()
        {
            var gm = GameManager.Instance;
            if (gm?.State == null) return;
            var s = gm.State;

            // Health
            if (healthBar != null) healthBar.value = (float)s.health / s.maxHealth;
            if (healthText != null) healthText.text = $"{s.health}/{s.maxHealth}";

            // Stamina
            if (staminaBar != null) staminaBar.value = (float)s.stamina / s.maxStamina;
            if (staminaText != null) staminaText.text = $"{s.stamina}/{s.maxStamina}";

            // Experience
            if (expBar != null) expBar.value = (float)s.experience / s.expNeeded;
            if (expText != null) expText.text = $"{s.experience}/{s.expNeeded}";

            // Stats
            if (goldText != null) goldText.text = $"{s.gold}";
            if (floorText != null) floorText.text = $"Floor {s.floor}";

            // Equipment
            if (weaponText != null)
            {
                int totalBonus = s.weapon.bonus + (s.skills[SkillType.CombatProwess] * 2);
                weaponText.text = $"{s.weapon.name} (+{totalBonus})";
            }
            if (armorText != null)
            {
                int totalArmor = s.skills[SkillType.NaturalArmor] + (s.armor?.protection ?? 0);
                armorText.text = s.armor != null
                    ? $"{s.armor.name} ({totalArmor})"
                    : totalArmor > 0 ? $"Natural ({totalArmor})" : "None";
            }

            // Potions
            if (healthPotionCount != null) healthPotionCount.text = $"{s.healthPotions}";
            if (staminaPotionCount != null) staminaPotionCount.text = $"{s.staminaPotions}";
        }
    }
}
