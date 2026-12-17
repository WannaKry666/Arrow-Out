using System;

namespace ArrowOut.Core
{
    /// <summary>
    /// The player's gold. Earned by winning levels, spent in the shop.
    /// Knows nothing about saving: the Data layer listens to <see cref="Changed"/> and stores the amount.
    /// </summary>
    public sealed class Wallet
    {
        int gold;

        public Wallet(int gold) => this.gold = Math.Max(0, gold);

        /// <summary>Raised after the amount changes.</summary>
        public event Action Changed;

        public int Gold => gold;

        public bool CanAfford(int price) => price >= 0 && gold >= price;

        /// <summary>Takes the price. Returns false and changes nothing if there is not enough gold.</summary>
        public bool TrySpend(int price)
        {
            if (price < 0) throw new ArgumentOutOfRangeException(nameof(price), "Giá không được âm.");
            if (!CanAfford(price)) return false;
            Set(gold - price);
            return true;
        }

        public void Add(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount), "Không được cộng số âm.");
            Set(gold + amount);
        }

        /// <summary>Sets the amount directly, for example when an Editor tool refills it while testing.</summary>
        public void Set(int value)
        {
            if (value < 0) throw new ArgumentOutOfRangeException(nameof(value), "Số vàng không được âm.");
            if (value == gold) return;
            gold = value;
            Changed?.Invoke();
        }
    }
}
