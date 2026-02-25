using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using RogueDice.Core;
using RogueDice.Combat;
using RogueDice.Data;
using RogueDice.Dice;

namespace RogueDice.UI
{
    /// <summary>
    /// UI panel for the combat screen: enemy display, dice selection grid,
    /// attack/rest buttons, combo preview, combat log, and damage popups.
    /// </summary>
    public class CombatUI : MonoBehaviour
    {
        [Header("Enemy Display")]
        [SerializeField] private GameObject enemyPanel;
        [SerializeField] private Image enemySprite;
        [SerializeField] private TextMeshProUGUI enemyNameText;
        [SerializeField] private Slider enemyHealthBar;
        [SerializeField] private TextMeshProUGUI enemyHealthText;
        [SerializeField] private Image enemyHealthFill;

        [Header("Dice Selection")]
        [SerializeField] private Transform diceGridParent;
        [SerializeField] private GameObject dicePrefab;
        [SerializeField] private TextMeshProUGUI staminaCostText;
        [SerializeField] private TextMeshProUGUI comboPreviewText;

        [Header("Action Buttons")]
        [SerializeField] private Button attackButton;
        [SerializeField] private Button restButton;

        [Header("Combat Log")]
        [SerializeField] private Transform logParent;
        [SerializeField] private GameObject logEntryPrefab;
        [SerializeField] private ScrollRect logScrollRect;
        [SerializeField] private int maxLogEntries = 50;

        [Header("Damage Popup")]
        [SerializeField] private GameObject damagePopupPrefab;
        [SerializeField] private Transform popupParent;

        // Internal
        private CombatManager combatMgr;
        private DiceSystem diceSys;
        private List<DiceButton> activeDiceButtons = new();

        void Start()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            combatMgr = gm.CombatManager;
            diceSys = combatMgr.DiceSystem;

            gm.OnStateChanged += RefreshAll;
            gm.OnCombatLog += AddLogEntry;
            gm.OnPhaseChanged += OnPhaseChanged;
            combatMgr.OnDamageDealtToEnemy += ShowEnemyDamagePopup;
            combatMgr.OnDamageDealtToPlayer += ShowPlayerDamagePopup;
            combatMgr.OnComboTriggered += ShowComboPopup;

            if (attackButton != null)
                attackButton.onClick.AddListener(OnAttackPressed);
            if (restButton != null)
                restButton.onClick.AddListener(OnRestPressed);
        }

        void OnDestroy()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            gm.OnStateChanged -= RefreshAll;
            gm.OnCombatLog -= AddLogEntry;
            gm.OnPhaseChanged -= OnPhaseChanged;

            if (combatMgr != null)
            {
                combatMgr.OnDamageDealtToEnemy -= ShowEnemyDamagePopup;
                combatMgr.OnDamageDealtToPlayer -= ShowPlayerDamagePopup;
                combatMgr.OnComboTriggered -= ShowComboPopup;
            }
        }

        void OnPhaseChanged(GameManager.Phase old, GameManager.Phase next)
        {
            bool show = next == GameManager.Phase.Combat;
            gameObject.SetActive(show);
            if (show) RefreshAll();
        }

        // ──────────────────────────────────────────────────────────
        // Refresh
        // ──────────────────────────────────────────────────────────
        void RefreshAll()
        {
            var gm = GameManager.Instance;
            if (gm?.State == null) return;
            var s = gm.State;

            RefreshEnemy(s);
            RebuildDiceGrid();
            UpdateStaminaCost();
            UpdateComboPreview();
            UpdateButtons();
        }

        void RefreshEnemy(GameState s)
        {
            if (s.currentEnemy == null)
            {
                if (enemyPanel != null) enemyPanel.SetActive(false);
                return;
            }

            if (enemyPanel != null) enemyPanel.SetActive(true);
            var e = s.currentEnemy;

            if (enemyNameText != null)
                enemyNameText.text = e.isBoss ? $"BOSS: {e.name}" : e.name;

            if (enemyHealthBar != null)
                enemyHealthBar.value = (float)e.health / e.maxHealth;

            if (enemyHealthText != null)
                enemyHealthText.text = $"{Mathf.Max(0, e.health)}/{e.maxHealth}";

            // Tint health bar for bosses
            if (enemyHealthFill != null)
            {
                enemyHealthFill.color = e.isFinalBoss
                    ? new Color(1f, 0f, 0f)
                    : e.isBoss ? new Color(1f, 0.84f, 0f)
                    : new Color(0.9f, 0.24f, 0.24f);
            }
        }

        // ──────────────────────────────────────────────────────────
        // Dice grid
        // ──────────────────────────────────────────────────────────
        void RebuildDiceGrid()
        {
            // Clear existing buttons
            foreach (var btn in activeDiceButtons)
                if (btn != null && btn.gameObject != null)
                    Destroy(btn.gameObject);
            activeDiceButtons.Clear();

            if (diceSys == null || diceGridParent == null) return;

            var flatDice = diceSys.GetFlatDiceList();

            foreach (var (groupIdx, instIdx, diceType, rarity) in flatDice)
            {
                GameObject go;
                if (dicePrefab != null)
                    go = Instantiate(dicePrefab, diceGridParent);
                else
                {
                    go = new GameObject($"Die_{diceType}");
                    go.transform.SetParent(diceGridParent, false);
                    go.AddComponent<RectTransform>();
                    go.AddComponent<Image>();
                    var txt = new GameObject("Label").AddComponent<TextMeshProUGUI>();
                    txt.transform.SetParent(go.transform, false);
                }

                var diceBtn = go.GetComponent<DiceButton>() ?? go.AddComponent<DiceButton>();
                diceBtn.Setup(groupIdx, instIdx, diceType, rarity, this);
                activeDiceButtons.Add(diceBtn);
            }
        }

        public void OnDiceToggled(int groupIdx, int instIdx)
        {
            diceSys.ToggleSelection(groupIdx, instIdx);
            UpdateStaminaCost();
            UpdateComboPreview();
            UpdateButtons();

            // Refresh button visuals
            foreach (var btn in activeDiceButtons)
                btn.RefreshVisual(diceSys);
        }

        void UpdateStaminaCost()
        {
            if (staminaCostText == null || diceSys == null) return;
            int cost = diceSys.GetTotalSelectedCost();
            staminaCostText.text = $"Stamina Cost: {cost}";
        }

        void UpdateComboPreview()
        {
            if (comboPreviewText == null || diceSys == null) return;

            var combo = ComboDetector.DetectPreRollCombo(diceSys.SelectedDice);
            if (combo.IsValid && diceSys.SelectedDice.Count > 1)
            {
                comboPreviewText.text = $"{combo.name} Combo! ({combo.description})";
                comboPreviewText.gameObject.SetActive(true);
            }
            else
            {
                comboPreviewText.gameObject.SetActive(false);
            }
        }

        void UpdateButtons()
        {
            var gm = GameManager.Instance;
            if (gm?.State == null) return;
            var s = gm.State;

            if (attackButton != null)
            {
                bool canAttack = diceSys.HasSelection
                    && s.inCombat
                    && diceSys.GetTotalSelectedCost() <= s.stamina;
                attackButton.interactable = canAttack;
            }

            if (restButton != null)
                restButton.interactable = s.inCombat;
        }

        // ──────────────────────────────────────────────────────────
        // Actions
        // ──────────────────────────────────────────────────────────
        void OnAttackPressed()
        {
            combatMgr?.ExecutePlayerAttack();
        }

        void OnRestPressed()
        {
            GameManager.Instance?.Rest();
        }

        // ──────────────────────────────────────────────────────────
        // Combat log
        // ──────────────────────────────────────────────────────────
        void AddLogEntry(string message, CombatLogType type)
        {
            if (logParent == null) return;

            // Trim old entries
            while (logParent.childCount >= maxLogEntries)
                Destroy(logParent.GetChild(0).gameObject);

            GameObject entry;
            if (logEntryPrefab != null)
                entry = Instantiate(logEntryPrefab, logParent);
            else
            {
                entry = new GameObject("LogEntry");
                entry.transform.SetParent(logParent, false);
                entry.AddComponent<RectTransform>();
                entry.AddComponent<TextMeshProUGUI>();
            }

            var text = entry.GetComponentInChildren<TextMeshProUGUI>();
            if (text != null)
            {
                text.text = message;
                text.color = type switch
                {
                    CombatLogType.Damage => new Color(1f, 0.42f, 0.42f),
                    CombatLogType.Heal   => new Color(0.22f, 0.65f, 0.41f),
                    CombatLogType.Loot   => new Color(1f, 0.84f, 0f),
                    CombatLogType.Danger => new Color(1f, 0f, 0f),
                    CombatLogType.Save   => new Color(0.6f, 0.8f, 1f),
                    _ => Color.white
                };
                text.fontSize = 14;
            }

            // Scroll to bottom
            if (logScrollRect != null)
                Canvas.ForceUpdateCanvases();
        }

        // ──────────────────────────────────────────────────────────
        // Popups
        // ──────────────────────────────────────────────────────────
        void ShowEnemyDamagePopup(int damage)
        {
            SpawnDamagePopup($"-{damage}", Color.red, enemyPanel?.transform);
        }

        void ShowPlayerDamagePopup(int damage)
        {
            SpawnDamagePopup($"-{damage}", new Color(1f, 0.3f, 0.3f), popupParent);
        }

        void ShowComboPopup(ComboResult combo)
        {
            SpawnDamagePopup($"{combo.name} COMBO!", new Color(1f, 0.84f, 0f), enemyPanel?.transform);
        }

        void SpawnDamagePopup(string text, Color color, Transform parent)
        {
            if (parent == null) parent = popupParent ?? transform;

            GameObject go;
            if (damagePopupPrefab != null)
                go = Instantiate(damagePopupPrefab, parent);
            else
            {
                go = new GameObject("DamagePopup");
                go.transform.SetParent(parent, false);
                go.AddComponent<RectTransform>();
                var t = go.AddComponent<TextMeshProUGUI>();
                t.alignment = TextAlignmentOptions.Center;
                t.fontSize = 24;
            }

            var txt = go.GetComponentInChildren<TextMeshProUGUI>();
            if (txt != null)
            {
                txt.text = text;
                txt.color = color;
            }

            // Float up and fade
            var popup = go.AddComponent<DamagePopupAnim>();
            popup.duration = 1.5f;
        }
    }

    /// <summary>
    /// Individual dice button in the selection grid.
    /// </summary>
    public class DiceButton : MonoBehaviour
    {
        private int groupIndex;
        private int instanceIndex;
        private DiceType diceType;
        private Rarity rarity;
        private CombatUI parentUI;
        private bool isSelected;

        public void Setup(int gi, int ii, DiceType dt, Rarity r, CombatUI ui)
        {
            groupIndex = gi;
            instanceIndex = ii;
            diceType = dt;
            rarity = r;
            parentUI = ui;
            isSelected = false;

            // Label
            var text = GetComponentInChildren<TextMeshProUGUI>();
            if (text != null)
                text.text = dt.ToString().ToUpper();

            // Rarity border color
            var img = GetComponent<Image>();
            if (img != null)
            {
                img.color = new Color(0.3f, 0.33f, 0.38f);
                var outline = GetComponent<Outline>();
                if (outline == null) outline = gameObject.AddComponent<Outline>();
                outline.effectColor = GameConfig.RarityColors[r];
                outline.effectDistance = new Vector2(2, 2);
            }

            // Click handler
            var btn = GetComponent<Button>();
            if (btn == null) btn = gameObject.AddComponent<Button>();
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => parentUI.OnDiceToggled(groupIndex, instanceIndex));
        }

        public void RefreshVisual(DiceSystem sys)
        {
            isSelected = sys.SelectedDice.Exists(d =>
                d.groupIndex == groupIndex && d.instanceIndex == instanceIndex);

            var img = GetComponent<Image>();
            if (img != null)
            {
                img.color = isSelected
                    ? new Color(1f, 0.84f, 0f)
                    : new Color(0.3f, 0.33f, 0.38f);
            }

            var text = GetComponentInChildren<TextMeshProUGUI>();
            if (text != null)
                text.color = isSelected ? Color.black : Color.white;
        }
    }

    /// <summary>Simple float-up + fade animation for damage popups.</summary>
    public class DamagePopupAnim : MonoBehaviour
    {
        public float duration = 1.5f;
        private float elapsed;
        private Vector3 startPos;

        void Start()
        {
            startPos = transform.localPosition;
        }

        void Update()
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;

            transform.localPosition = startPos + Vector3.up * (t * 60f);

            var group = GetComponent<CanvasGroup>();
            if (group != null)
                group.alpha = 1f - t;

            if (elapsed >= duration)
                Destroy(gameObject);
        }
    }
}
