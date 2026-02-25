using UnityEngine;
using UnityEngine.UI;
using TMPro;
using RogueDice.Core;

namespace RogueDice.UI
{
    /// <summary>
    /// Shown when the player dies. Shows final stats and a restart button.
    /// </summary>
    public class GameOverUI : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI floorReachedText;
        [SerializeField] private TextMeshProUGUI goldEarnedText;
        [SerializeField] private Button restartButton;

        void Start()
        {
            var gm = GameManager.Instance;
            if (gm != null)
            {
                gm.OnPhaseChanged += OnPhaseChanged;
                gm.OnPlayerDied += OnPlayerDied;
            }
            if (restartButton != null)
                restartButton.onClick.AddListener(OnRestart);

            gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            var gm = GameManager.Instance;
            if (gm != null)
            {
                gm.OnPhaseChanged -= OnPhaseChanged;
                gm.OnPlayerDied -= OnPlayerDied;
            }
        }

        void OnPhaseChanged(GameManager.Phase old, GameManager.Phase next)
        {
            gameObject.SetActive(next == GameManager.Phase.GameOver);
        }

        void OnPlayerDied()
        {
            var s = GameManager.Instance?.State;
            if (s == null) return;

            if (titleText != null) titleText.text = "YOU HAVE FALLEN";
            if (floorReachedText != null) floorReachedText.text = $"Floor Reached: {s.floor}";
            if (goldEarnedText != null) goldEarnedText.text = $"Gold Earned: {s.gold}";
        }

        void OnRestart()
        {
            GameManager.Instance?.StartNewGame();
        }
    }
}
