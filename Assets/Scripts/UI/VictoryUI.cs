using UnityEngine;
using UnityEngine.UI;
using TMPro;
using RogueDice.Core;

namespace RogueDice.UI
{
    /// <summary>
    /// Victory screen shown when the player defeats the Ancient Wyrm.
    /// </summary>
    public class VictoryUI : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI subtitleText;
        [SerializeField] private Button newGameButton;

        void Start()
        {
            var gm = GameManager.Instance;
            if (gm != null)
            {
                gm.OnPhaseChanged += OnPhaseChanged;
                gm.OnVictory += OnVictory;
            }
            if (newGameButton != null)
                newGameButton.onClick.AddListener(() => GameManager.Instance?.StartNewGame());

            gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            var gm = GameManager.Instance;
            if (gm != null)
            {
                gm.OnPhaseChanged -= OnPhaseChanged;
                gm.OnVictory -= OnVictory;
            }
        }

        void OnPhaseChanged(GameManager.Phase old, GameManager.Phase next)
        {
            gameObject.SetActive(next == GameManager.Phase.Victory);
        }

        void OnVictory()
        {
            if (titleText != null) titleText.text = "VICTORY!";
            if (subtitleText != null) subtitleText.text =
                "You have conquered the Ancient Wyrm!\nThe dungeon trembles and collapses...\nYou are the ultimate champion!";
        }
    }
}
