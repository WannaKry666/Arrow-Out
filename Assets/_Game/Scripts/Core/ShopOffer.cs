using System;

namespace ArrowOut.Core
{
    /// <summary>One item in the shop: a number of one booster for a price in gold. The list is set in GameConfig.</summary>
    [Serializable]
    public struct ShopOffer
    {
        public Booster booster;
        public int amount;
        public int price;

        public ShopOffer(Booster booster, int amount, int price)
        {
            this.booster = booster;
            this.amount = amount;
            this.price = price;
        }

        /// <summary>Pays for the offer and adds the boosters. Returns false and changes nothing if there is not enough gold.</summary>
        public bool TryBuy(Wallet wallet, BoosterStock stock)
        {
            if (wallet == null) throw new ArgumentNullException(nameof(wallet));
            if (stock == null) throw new ArgumentNullException(nameof(stock));
            if (amount < 1) throw new InvalidOperationException("Gói hàng phải có ít nhất 1 booster.");
            if (!wallet.TrySpend(price)) return false;
            stock.Add(booster, amount);
            return true;
        }
    }
}
