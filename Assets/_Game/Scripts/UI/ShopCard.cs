using HunterVsDino.Core;
using HunterVsDino.Progression;
using UnityEngine;

namespace HunterVsDino.UI
{
    /// <summary>One upgrade in the DNA shop: name, effect, tier pips (●●○○○) and the buy button.</summary>
    public class ShopCard : MonoBehaviour
    {
        [SerializeField] private UnityEngine.UI.Image accent;
        [SerializeField] private TMPro.TMP_Text title;
        [SerializeField] private TMPro.TMP_Text description;
        [SerializeField] private TMPro.TMP_Text tiers;
        [SerializeField] private UnityEngine.UI.Button buyButton;
        [SerializeField] private TMPro.TMP_Text buyLabel;

        public UnityEngine.UI.Button BuyButton => buyButton;

        public void Show(MetaUpgradeData u)
        {
            gameObject.SetActive(true);
            accent.color = u.accentColor;
            title.text = u.displayName;
            description.text = u.Description + $"\n<size=80%><color=#{ColorUtility.ToHtmlStringRGB(Palette.Text)}AA>Total: {u.ValueText(u.TotalValue)}</color></size>";

            // Pips with a glyph the font surely has (•): bought = gold, missing = dim.
            string on = ColorUtility.ToHtmlStringRGB(Palette.Gold), off = ColorUtility.ToHtmlStringRGB(Palette.Text) + "40";
            var pips = new System.Text.StringBuilder();
            for (int i = 0; i < u.maxTier; i++) pips.Append($"<color=#{(i < u.Tier ? on : off)}>•</color> ");
            tiers.text = pips.ToString().TrimEnd();

            if (u.IsMaxed)
            {
                buyLabel.text = "MÁXIMO";
                buyButton.interactable = false;
            }
            else
            {
                buyLabel.text = $"{u.NextCost} DNA";
                buyButton.interactable = true; // still selectable for navigation; TryBuy checks the price
                buyLabel.color = u.CanAfford ? Palette.Shadow : Palette.Damage;
            }
        }

        public void Pop()
        {
            var tr = transform;
            StartCoroutine(Ease.Tween(0.25f, t => tr.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(t * Mathf.PI)), x => x));
        }
    }
}
