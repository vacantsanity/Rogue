using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using RogueDice.Core;
using RogueDice.Data;
using RogueDice.Dice;

namespace RogueDice.UI
{
    /// <summary>
    /// UI for the shop screen: buy random dice, potions.
    /// Generates a fresh shop inventory each time it opens.
    /// </summary>
    public class ShopUI : MonoBehaviour
    {
        [Header("Layout")]
        [SerializeField] private Transform shopItemParent;
        [SerializeField] private GameObject shopItemPrefab;
        [SerializeField] private Button closeButton;
        [SerializeField] private TextMeshProUGUI goldDisplay;

        private DiceSystem diceSys;

        void Start()
        {
            var gm = GameManager.Instance;
            if (gm != null)
            {
                gm.OnPhaseChanged += OnPhaseChanged;
                diceSys = gm.CombatManager.DiceSystem;
            }
            if (closeButton != null)
                closeButton.onClick.AddListener(CloseShop);
        }

        void OnDestroy()
        {
            var gm = GameManager.Instance;
            if (gm != null)
                gm.OnPhaseChanged -= OnPhaseChanged;
        }

        void OnPhaseChanged(GameManager.Phase old, GameManager.Phase next)
        {
            bool show = next == GameManager.Phase.Shop;
            gameObject.SetActive(show);
            if (show) GenerateShop();
        }

        void GenerateShop()
        {
            ClearItems();
            var s = GameManager.Instance.State;
            if (goldDisplay != null) goldDisplay.text = $"Gold: {s.gold}";

            // 3 random dice
            DiceType[] allTypes = { DiceType.D4, DiceType.D6, DiceType.D8, DiceType.D10, DiceType.D12, DiceType.D20 };
            for (int i = 0; i < 3; i++)
            {
                var dt = allTypes[Random.Range(0, allTypes.Length)];
                var rarity = GameConfig.GetRarityForFloor(s.floor);
                int price = GameConfig.GetDicePrice(dt, rarity);

                CreateShopItem($"{rarity} {dt}", price, () =>
                {
                    if (s.gold >= price)
                    {
                        s.gold -= price;
                        diceSys.AddToInventory(dt, rarity);
                        GameManager.Instance.Log($"Bought {rarity} {dt} for {price} gold!", CombatLogType.Info);
                        GameManager.Instance.NotifyStateChanged();
                        SaveSystem.AutoSave(s);
                        GenerateShop(); // Refresh
                    }
                });
            }

            // 2 potions
            for (int i = 0; i < 2; i++)
            {
                if (Random.value < 0.5f)
                {
                    int price = GameConfig.HealthPotionPrice;
                    CreateShopItem("Health Potion", price, () =>
                    {
                        if (s.gold >= price)
                        {
                            s.gold -= price;
                            s.healthPotions++;
                            GameManager.Instance.Log($"Bought Health Potion for {price} gold!", CombatLogType.Info);
                            GameManager.Instance.NotifyStateChanged();
                            SaveSystem.AutoSave(s);
                            GenerateShop();
                        }
                    });
                }
                else
                {
                    int price = GameConfig.StaminaPotionPrice;
                    CreateShopItem("Stamina Potion", price, () =>
                    {
                        if (s.gold >= price)
                        {
                            s.gold -= price;
                            s.staminaPotions++;
                            GameManager.Instance.Log($"Bought Stamina Potion for {price} gold!", CombatLogType.Info);
                            GameManager.Instance.NotifyStateChanged();
                            SaveSystem.AutoSave(s);
                            GenerateShop();
                        }
                    });
                }
            }
        }

        void CreateShopItem(string itemName, int price, UnityEngine.Events.UnityAction onBuy)
        {
            var gm = GameManager.Instance;
            bool canAfford = gm.State.gold >= price;

            GameObject go;
            if (shopItemPrefab != null)
                go = Instantiate(shopItemPrefab, shopItemParent);
            else
            {
                go = new GameObject($"ShopItem_{itemName}");
                go.transform.SetParent(shopItemParent, false);
                var rt = go.AddComponent<RectTransform>();
                rt.sizeDelta = new Vector2(300, 60);
                go.AddComponent<Image>().color = canAfford
                    ? new Color(0.15f, 0.3f, 0.15f, 0.8f)
                    : new Color(0.3f, 0.15f, 0.15f, 0.8f);

                var nameObj = new GameObject("Name");
                nameObj.transform.SetParent(go.transform, false);
                var nameText = nameObj.AddComponent<TextMeshProUGUI>();
                nameText.text = itemName;
                nameText.fontSize = 16;
                nameText.alignment = TextAlignmentOptions.Left;

                var priceObj = new GameObject("Price");
                priceObj.transform.SetParent(go.transform, false);
                var priceText = priceObj.AddComponent<TextMeshProUGUI>();
                priceText.text = $"{price}g";
                priceText.fontSize = 16;
                priceText.alignment = TextAlignmentOptions.Right;
                priceText.color = canAfford ? new Color(1f, 0.84f, 0f) : Color.gray;
            }

            var btn = go.GetComponent<Button>() ?? go.AddComponent<Button>();
            btn.interactable = canAfford;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(onBuy);
        }

        void ClearItems()
        {
            if (shopItemParent == null) return;
            for (int i = shopItemParent.childCount - 1; i >= 0; i--)
                Destroy(shopItemParent.GetChild(i).gameObject);
        }

        void CloseShop()
        {
            GameManager.Instance?.SetPhase(GameManager.Phase.Exploring);
        }
    }
}
