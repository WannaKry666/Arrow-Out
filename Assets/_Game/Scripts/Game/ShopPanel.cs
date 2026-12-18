using System;
using System.Collections.Generic;
using ArrowOut.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ArrowOut.Game
{
    /// <summary>
    /// Shop where the player spends gold on boosters, opened from the menu or from an empty booster button during play.
    /// The items come from <see cref="GameConfig.shopOffers"/>; one row is made for each.
    /// </summary>
    sealed class ShopPanel : MonoBehaviour
    {
        [Tooltip("Thẻ bảng shop, phóng lên khi mở")]
        [SerializeField] RectTransform card;
        [Tooltip("Nút đóng shop")]
        [SerializeField] Button closeButton;
        [Tooltip("Cột chứa các dòng hàng")]
        [SerializeField] RectTransform rowList;
        [Tooltip("Mẫu một dòng hàng, nhân bản theo danh sách trong GameConfig")]
        [SerializeField] ShopRow rowPrefab;
        [Tooltip("Biểu tượng Gợi ý")]
        [SerializeField] Sprite hintIcon;
        [Tooltip("Biểu tượng Ngưng đọng")]
        [SerializeField] Sprite freezeIcon;
        [Tooltip("Màu nền biểu tượng Gợi ý")]
        [SerializeField] Color hintColor;
        [Tooltip("Màu nền biểu tượng Ngưng đọng")]
        [SerializeField] Color freezeColor;
        [Tooltip("Màu nút mua khi đủ vàng")]
        [SerializeField] ToyColor buyColor;
        [Tooltip("Màu nút mua khi không đủ vàng")]
        [SerializeField] ToyColor cannotBuyColor;

        readonly List<ShopRow> rows = new List<ShopRow>();
        Action closed;

        public Button CloseButton => closeButton;
        public IReadOnlyList<ShopRow> Rows => rows;
        public bool Visible => gameObject.activeSelf;

        void Awake() => closeButton.onClick.AddListener(Hide);

        /// <param name="onClosed">Called once when the shop closes, for example to start the clock again.</param>
        public void Show(Action onClosed = null)
        {
            closed = onClosed;
            gameObject.SetActive(true);
            BuildRows();
            Refresh();
            StartCoroutine(Tween.Pop(card, 0.8f, 0.3f));
        }

        public void Hide()
        {
            if (!Visible) return;
            gameObject.SetActive(false);
            Action then = closed;
            closed = null;
            then?.Invoke();
        }

        /// <summary>Pays for the offer in this row. Returns false and changes nothing if there is not enough gold.</summary>
        public bool Buy(ShopRow row)
        {
            if (!row.Offer.TryBuy(GameController.PlayerGold, GameController.PlayerBoosters)) return false;
            Sfx.Play(Sfx.Buy);
            StartCoroutine(Tween.Pop(row.transform, 1.08f, 0.25f));
            Refresh();
            return true;
        }

        void BuildRows()
        {
            // Rebuilt on every open so changes to the list in GameConfig show up without restarting.
            Samples.Clear(rowList);
            rows.Clear();
            foreach (ShopOffer offer in GameConfig.Current.shopOffers)
            {
                if (offer.amount < 1) continue;
                ShopRow row = Instantiate(rowPrefab, rowList);
                bool hint = offer.booster == Booster.Hint;
                row.Init(offer, hint ? hintIcon : freezeIcon, hint ? hintColor : freezeColor,
                    GameText.Get(hint ? GameText.BoosterHint : GameText.BoosterFreeze));
                row.BuyButton.onClick.AddListener(() => Buy(row));
                rows.Add(row);
            }
        }

        void Refresh()
        {
            var wallet = GameController.PlayerGold;
            var stock = GameController.PlayerBoosters;
            foreach (ShopRow row in rows)
                row.Refresh(stock.Count(row.Offer.booster), wallet.CanAfford(row.Offer.price), buyColor, cannotBuyColor);
        }
    }
}
