using UnityEngine;
using UnityEngine.UI;
using TMPro;
using RogueDice.Core;
using RogueDice.Data;
using RogueDice.Dice;

namespace RogueDice.UI
{
    /// <summary>
    /// UI for dice fusion and rarity upgrades.
    /// </summary>
    public class FusionUI : MonoBehaviour
    {
        [Header("Fusion")]
        [SerializeField] private Transform fusionListParent;
        [SerializeField] private GameObject fusionItemPrefab;

        [Header("Rarity Upgrades")]
        [SerializeField] private Transform upgradeListParent;
        [SerializeField] private GameObject upgradeItemPrefab;

        [Header("Controls")]
        [SerializeField] private Button closeButton;

        private DiceSystem diceSys;

        void Start()
        {
            var gm = GameManager.Instance;
            if (gm != null)
            {
                gm.OnStateChanged += Refresh;
                diceSys = gm.CombatManager.DiceSystem;
            }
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

        void Refresh()
        {
            RenderFusionRecipes();
            RenderUpgradeOptions();
        }

        void RenderFusionRecipes()
        {
            if (fusionListParent == null) return;
            ClearChildren(fusionListParent);

            var s = GameManager.Instance?.State;
            if (s == null) return;

            foreach (var recipe in GameConfig.FusionRecipes)
            {
                var entry = s.dice.Find(d => d.type == recipe.inputType);
                int haveCount = entry?.count ?? 0;
                bool canFuse = haveCount >= recipe.inputCount && s.gold >= recipe.goldCost;

                var go = CreateFusionRow(fusionListParent,
                    $"{recipe.inputCount}x {recipe.inputType}",
                    $"{recipe.outputType} ({recipe.outputRarity})",
                    $"{recipe.goldCost}g",
                    $"Have: {haveCount}",
                    canFuse);

                var btn = go.GetComponent<Button>() ?? go.AddComponent<Button>();
                btn.interactable = canFuse;
                var capturedRecipe = recipe;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() =>
                {
                    diceSys?.Fuse(capturedRecipe);
                    Refresh();
                });
            }
        }

        void RenderUpgradeOptions()
        {
            if (upgradeListParent == null) return;
            ClearChildren(upgradeListParent);

            var s = GameManager.Instance?.State;
            if (s == null) return;

            for (int i = 0; i < s.dice.Count; i++)
            {
                var diceGroup = s.dice[i];
                if (!GameConfig.RarityUpgrades.TryGetValue(diceGroup.rarity, out var upgrade))
                    continue;

                bool canAfford = s.gold >= upgrade.cost && diceGroup.count > 0;

                var go = CreateFusionRow(upgradeListParent,
                    $"{diceGroup.type} ({diceGroup.rarity})",
                    $"{diceGroup.type} ({upgrade.next})",
                    $"{upgrade.cost}g each",
                    $"Count: {diceGroup.count}",
                    canAfford);

                var btn = go.GetComponent<Button>() ?? go.AddComponent<Button>();
                btn.interactable = canAfford;
                int capturedIndex = i;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() =>
                {
                    diceSys?.UpgradeRarity(capturedIndex);
                    Refresh();
                });
            }
        }

        GameObject CreateFusionRow(Transform parent, string from, string to, string cost, string info, bool available)
        {
            var go = new GameObject("FusionRow");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(350, 55);
            go.AddComponent<Image>().color = available
                ? new Color(0.15f, 0.3f, 0.15f, 0.8f)
                : new Color(0.2f, 0.2f, 0.2f, 0.6f);
            go.AddComponent<HorizontalLayoutGroup>();

            AddLabel(go.transform, from, 14);
            AddLabel(go.transform, "->", 16, TextAlignmentOptions.Center);
            AddLabel(go.transform, to, 14);
            AddLabel(go.transform, $"{cost}\n<size=10>{info}</size>", 12, TextAlignmentOptions.Right);

            return go;
        }

        void AddLabel(Transform parent, string text, float fontSize,
            TextAlignmentOptions align = TextAlignmentOptions.Left)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = align;
            tmp.enableAutoSizing = false;
        }

        void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
                Destroy(parent.GetChild(i).gameObject);
        }
    }
}
