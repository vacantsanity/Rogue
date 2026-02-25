using UnityEngine;
using UnityEngine.UI;
using TMPro;
using RogueDice.Core;
using RogueDice.Data;

namespace RogueDice.UI
{
    /// <summary>
    /// Dice inventory display showing all owned dice grouped by type and rarity.
    /// </summary>
    public class InventoryUI : MonoBehaviour
    {
        [SerializeField] private Transform inventoryListParent;
        [SerializeField] private GameObject inventoryItemPrefab;
        [SerializeField] private Button closeButton;

        void Start()
        {
            var gm = GameManager.Instance;
            if (gm != null)
                gm.OnStateChanged += Refresh;
            if (closeButton != null)
                closeButton.onClick.AddListener(() => gameObject.SetActive(false));

            Refresh();
        }

        void OnDestroy()
        {
            var gm = GameManager.Instance;
            if (gm != null)
                gm.OnStateChanged -= Refresh;
        }

        public void Refresh()
        {
            if (inventoryListParent == null) return;

            // Clear
            for (int i = inventoryListParent.childCount - 1; i >= 0; i--)
                Destroy(inventoryListParent.GetChild(i).gameObject);

            var s = GameManager.Instance?.State;
            if (s == null) return;

            foreach (var diceGroup in s.dice)
            {
                float reroll = GameConfig.RarityRerollThresholds[diceGroup.rarity];
                string rerollText = reroll > 0 ? $" (reroll {Mathf.FloorToInt(reroll * 100)}%)" : "";

                GameObject go;
                if (inventoryItemPrefab != null)
                    go = Instantiate(inventoryItemPrefab, inventoryListParent);
                else
                {
                    go = new GameObject($"Inv_{diceGroup.type}_{diceGroup.rarity}");
                    go.transform.SetParent(inventoryListParent, false);
                    var rt = go.AddComponent<RectTransform>();
                    rt.sizeDelta = new Vector2(300, 40);
                    go.AddComponent<Image>().color = new Color(0.2f, 0.2f, 0.2f, 0.6f);
                    go.AddComponent<HorizontalLayoutGroup>();

                    var nameGo = new GameObject("Name");
                    nameGo.transform.SetParent(go.transform, false);
                    var nameText = nameGo.AddComponent<TextMeshProUGUI>();
                    nameText.text = $"{diceGroup.type} ({diceGroup.rarity}){rerollText}";
                    nameText.fontSize = 14;
                    nameText.color = GameConfig.RarityColors[diceGroup.rarity];

                    var countGo = new GameObject("Count");
                    countGo.transform.SetParent(go.transform, false);
                    var countText = countGo.AddComponent<TextMeshProUGUI>();
                    countText.text = $"x{diceGroup.count}";
                    countText.fontSize = 14;
                    countText.alignment = TextAlignmentOptions.Right;
                }
            }
        }
    }
}
