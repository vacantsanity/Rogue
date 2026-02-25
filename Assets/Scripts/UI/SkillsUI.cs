using UnityEngine;
using UnityEngine.UI;
using TMPro;
using RogueDice.Core;
using RogueDice.Data;

namespace RogueDice.UI
{
    /// <summary>
    /// Skills panel where the player can spend skill points.
    /// </summary>
    public class SkillsUI : MonoBehaviour
    {
        [SerializeField] private Transform skillListParent;
        [SerializeField] private GameObject skillItemPrefab;
        [SerializeField] private TextMeshProUGUI skillPointsText;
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
            var gm = GameManager.Instance;
            if (gm?.State == null) return;
            var s = gm.State;

            if (skillPointsText != null)
                skillPointsText.text = $"Skill Points: {s.skillPoints}";

            // Clear existing
            if (skillListParent != null)
            {
                for (int i = skillListParent.childCount - 1; i >= 0; i--)
                    Destroy(skillListParent.GetChild(i).gameObject);
            }

            // Build skill rows
            foreach (var skillDef in GameConfig.Skills)
            {
                int currentLevel = s.skills[skillDef.type];
                bool canUpgrade = s.skillPoints > 0 && currentLevel < skillDef.maxLevel;

                GameObject go;
                if (skillItemPrefab != null)
                    go = Instantiate(skillItemPrefab, skillListParent);
                else
                {
                    go = new GameObject($"Skill_{skillDef.type}");
                    go.transform.SetParent(skillListParent, false);
                    var rt = go.AddComponent<RectTransform>();
                    rt.sizeDelta = new Vector2(350, 50);
                    go.AddComponent<HorizontalLayoutGroup>();

                    var nameGo = new GameObject("Name");
                    nameGo.transform.SetParent(go.transform, false);
                    var nameText = nameGo.AddComponent<TextMeshProUGUI>();
                    nameText.text = $"{skillDef.displayName}\n<size=11>{skillDef.description}</size>";
                    nameText.fontSize = 14;

                    var levelGo = new GameObject("Level");
                    levelGo.transform.SetParent(go.transform, false);
                    var levelText = levelGo.AddComponent<TextMeshProUGUI>();
                    levelText.text = $"{currentLevel}/{skillDef.maxLevel}";
                    levelText.fontSize = 14;
                    levelText.alignment = TextAlignmentOptions.Center;

                    var btnGo = new GameObject("UpgradeBtn");
                    btnGo.transform.SetParent(go.transform, false);
                    btnGo.AddComponent<RectTransform>().sizeDelta = new Vector2(40, 40);
                    btnGo.AddComponent<Image>().color = canUpgrade
                        ? new Color(0.2f, 0.6f, 0.2f) : Color.gray;
                    var btnText = new GameObject("Text").AddComponent<TextMeshProUGUI>();
                    btnText.transform.SetParent(btnGo.transform, false);
                    btnText.text = canUpgrade ? "+" : "MAX";
                    btnText.fontSize = 18;
                    btnText.alignment = TextAlignmentOptions.Center;

                    var btn = btnGo.AddComponent<Button>();
                    btn.interactable = canUpgrade;
                    var capturedType = skillDef.type;
                    btn.onClick.AddListener(() =>
                    {
                        GameManager.Instance?.UpgradeSkill(capturedType);
                    });
                }
            }
        }
    }
}
