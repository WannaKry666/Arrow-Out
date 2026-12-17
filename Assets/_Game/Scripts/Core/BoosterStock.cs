using System;

namespace ArrowOut.Core
{
    public enum Booster { Hint, Freeze }

    /// <summary>
    /// The player's boosters, shared by every level. Levels do not set how many can be used.
    /// Knows nothing about saving: the Data layer listens to <see cref="Changed"/> and stores the counts.
    /// </summary>
    public sealed class BoosterStock
    {
        int hints, freezes;

        public BoosterStock(int hints, int freezes)
        {
            this.hints = Math.Max(0, hints);
            this.freezes = Math.Max(0, freezes);
        }

        /// <summary>Raised after any count changes.</summary>
        public event Action Changed;

        public int Hints => hints;
        public int Freezes => freezes;

        public int Count(Booster booster) => booster == Booster.Hint ? hints : freezes;

        /// <summary>Takes one. Returns false and changes nothing if none are left.</summary>
        public bool TrySpend(Booster booster)
        {
            if (Count(booster) == 0) return false;
            Set(booster, Count(booster) - 1);
            return true;
        }

        /// <summary>Gives the player more, for example from the shop.</summary>
        public void Add(Booster booster, int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount), "Không được cộng số âm.");
            if (amount > 0) Set(booster, Count(booster) + amount);
        }

        /// <summary>Sets a count directly, for example when an Editor tool refills the stock while testing.</summary>
        public void Set(Booster booster, int value)
        {
            if (value < 0) throw new ArgumentOutOfRangeException(nameof(value), "Số booster không được âm.");
            if (value == Count(booster)) return;
            if (booster == Booster.Hint) hints = value;
            else freezes = value;
            Changed?.Invoke();
        }
    }
}
