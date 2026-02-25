using UnityEngine;
using UnityEngine.UI;
using TMPro;
using RogueDice.Core;

namespace RogueDice.UI
{
    /// <summary>
    /// Main menu with New Game, Load Game, and save slot management.
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        [Header("Buttons")]
        [SerializeField] private Button newGameButton;
        [SerializeField] private Button[] loadSlotButtons;
        [SerializeField] private TextMeshProUGUI[] loadSlotLabels;
        [SerializeField] private Button[] deleteSlotButtons;

        [Header("Title")]
        [SerializeField] private TextMeshProUGUI titleText;

        void Start()
        {
            if (titleText != null)
                titleText.text = "ROGUE DICE DUNGEON";

            if (newGameButton != null)
                newGameButton.onClick.AddListener(OnNewGame);

            RefreshSlots();

            var gm = GameManager.Instance;
            if (gm != null)
                gm.OnPhaseChanged += OnPhaseChanged;
        }

        void OnDestroy()
        {
            var gm = GameManager.Instance;
            if (gm != null)
                gm.OnPhaseChanged -= OnPhaseChanged;
        }

        void OnPhaseChanged(GameManager.Phase old, GameManager.Phase next)
        {
            gameObject.SetActive(next == GameManager.Phase.MainMenu);
        }

        void RefreshSlots()
        {
            for (int i = 0; i < Data.GameConfig.MaxSaveSlots; i++)
            {
                int slot = i;
                bool hasSave = SaveSystem.HasSave(slot);
                string timestamp = SaveSystem.GetSaveTimestamp(slot);

                if (loadSlotButtons != null && i < loadSlotButtons.Length && loadSlotButtons[i] != null)
                {
                    loadSlotButtons[i].interactable = hasSave;
                    loadSlotButtons[i].onClick.RemoveAllListeners();
                    loadSlotButtons[i].onClick.AddListener(() => OnLoadSlot(slot));
                }

                if (loadSlotLabels != null && i < loadSlotLabels.Length && loadSlotLabels[i] != null)
                {
                    loadSlotLabels[i].text = hasSave
                        ? $"Slot {slot + 1}: {timestamp ?? "Saved"}"
                        : $"Slot {slot + 1}: Empty";
                }

                if (deleteSlotButtons != null && i < deleteSlotButtons.Length && deleteSlotButtons[i] != null)
                {
                    deleteSlotButtons[i].gameObject.SetActive(hasSave);
                    deleteSlotButtons[i].onClick.RemoveAllListeners();
                    deleteSlotButtons[i].onClick.AddListener(() =>
                    {
                        SaveSystem.DeleteSave(slot);
                        RefreshSlots();
                    });
                }
            }
        }

        void OnNewGame()
        {
            GameManager.Instance?.StartNewGame();
        }

        void OnLoadSlot(int slot)
        {
            var state = SaveSystem.Load(slot);
            if (state != null)
                GameManager.Instance?.LoadGameState(state);
        }
    }
}
