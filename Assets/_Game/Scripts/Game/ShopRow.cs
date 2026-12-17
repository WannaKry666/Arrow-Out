using ArrowOut.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ArrowOut.Game
{
    /// <summary>One line of the shop: booster icon, name and count, how many the player has, and a buy button with the price.</summary>
    sealed class ShopRow : MonoBehaviour
    {
        [Tooltip("Vòng tròn sau biểu tượng booster, tô theo màu booster")]
        [SerializeField] Image iconBack;
        [Tooltip("Biểu tượng booster")]
        [SerializeField] Image icon;
        [Tooltip("Tên booster và số cái trong gói, ví dụ \"Gợi ý x5\"")]
        [SerializeField] Text title;
        [Tooltip("Số booster loại này người chơi đang có")]
        [SerializeField] Text owned;
        [Tooltip("Nút mua")]
        [SerializeField] Button buyButton;
        [Tooltip("Giá trên nút mua")]
        [SerializeField] Text price;

        public Button BuyButton => buyButton;
        public ShopOffer Offer { get; private set; }

        public void Init(ShopOffer offer, Sprite boosterIcon, Color boosterColor, string boosterName)
        {
            Offer = offer;
            icon.sprite = boosterIcon;
            iconBack.color = boosterColor;
            title.text = GameText.Get(GameText.ShopItem, boosterName, offer.amount);
            price.text = offer.price.ToString();
        }

        /// <param name="have">How many of this booster the player has now.</param>
        /// <param name="affordable">Whether the player has enough gold.</param>
        public void Refresh(int have, bool affordable, ToyColor buyColor, ToyColor cannotBuyColor)
        {
            owned.text = GameText.Get(GameText.ShopOwned, have);
            buyButton.interactable = affordable;
            (affordable ? buyColor : cannotBuyColor).Paint(buyButton);
        }
    }
}
