using ArrowOut.Core;
using UnityEngine;

namespace ArrowOut.Data
{
    /// <summary>Loads the player's booster stock from PlayerPrefs and saves it every time it changes.</summary>
    public static class Boosters
    {
        // Tests change the prefix so they do not touch the player's real boosters.
        internal static string KeyPrefix = "boosters.";

        static BoosterStock stock;

        /// <summary>The saved stock. A new player starts with the given counts.</summary>
        public static BoosterStock Load(int startHints, int startFreezes)
        {
            if (stock != null) return stock;
            stock = new BoosterStock(Read(Booster.Hint, startHints), Read(Booster.Freeze, startFreezes));
            stock.Changed += Save;
            return stock;
        }

        /// <summary>Sets both counts and saves them, for example to refill while testing in the Editor. A level in progress sees the new counts at once.</summary>
        public static void Reset(int hints, int freezes)
        {
            BoosterStock s = Load(hints, freezes);
            s.Set(Booster.Hint, hints);
            s.Set(Booster.Freeze, freezes);
            Save();
        }

        /// <summary>Forgets the loaded stock so the next <see cref="Load"/> reads PlayerPrefs again.</summary>
        internal static void Unload()
        {
            if (stock != null) stock.Changed -= Save;
            stock = null;
        }

        static void Save()
        {
            PlayerPrefs.SetInt(Key(Booster.Hint), stock.Hints);
            PlayerPrefs.SetInt(Key(Booster.Freeze), stock.Freezes);
            PlayerPrefs.Save();
        }

        static int Read(Booster booster, int fallback) => PlayerPrefs.GetInt(Key(booster), fallback);

        static string Key(Booster booster) => KeyPrefix + (booster == Booster.Hint ? "hint" : "freeze");
    }
}
