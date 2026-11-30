using System.Collections.Generic;
using HunterVsDino.Audio;
using HunterVsDino.Core;
using HunterVsDino.Progression;
using UnityEngine;

namespace HunterVsDino.UI
{
    /// <summary>
    /// DNA shop (main menu): one card per permanent upgrade with its tier pips, effect and the price of
    /// the next tier. Buying spends DNA and saves at once. Esc / gamepad East goes back.
    /// </summary>
    public class ShopPanel : MonoBehaviour
    {
        [SerializeField] private MetaShop shop;
        [SerializeField] private MainMenu mainMenu;
        [SerializeField] private TMPro.TMP_Text dnaLabel;
        [SerializeField] private ShopCard[] cards;
        [SerializeField] private UnityEngine.UI.Button back;

        private void Awake()
        {
            back.onClick.AddListener(Close);
            for (int i = 0; i < cards.Length; i++)
            {
                int index = i;
                cards[i].BuyButton.onClick.AddListener(() => Buy(index));
            }
        }

        private void OnEnable()
        {
            Refresh();
            if (cards.Length > 0) cards[0].BuyButton.Select();
        }

        private void Update()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            var pad = UnityEngine.InputSystem.Gamepad.current;
            if ((kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame)) Close();
        }

        private void Buy(int index)
        {
            if (index >= shop.upgrades.Count) return;
            var u = shop.upgrades[index];
            if (u.TryBuy())
            {
                AudioManager.Play(SfxId.PickupDNA);
                cards[index].Pop();
            }
            else AudioManager.Play(SfxId.UiClick, 0.5f);
            Refresh();
        }

        private void Refresh()
        {
            dnaLabel.text = $"DNA  {SaveSystem.Data.dnaTotal}";
            for (int i = 0; i < cards.Length; i++)
            {
                if (i < shop.upgrades.Count) cards[i].Show(shop.upgrades[i]);
                else cards[i].gameObject.SetActive(false);
            }
        }

        private void Close()
        {
            AudioManager.Play(SfxId.UiClick);
            gameObject.SetActive(false);
            mainMenu.ShowMain();
        }
    }
}
