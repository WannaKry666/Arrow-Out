using ArrowOut.Core;
using UnityEngine;

namespace ArrowOut.Data
{
    /// <summary>Loads the player's gold from PlayerPrefs and saves it every time it changes.</summary>
    public static class Gold
    {
        // Tests change the key so they do not touch the player's real gold.
        internal static string Key = "gold";

        static Wallet wallet;

        /// <summary>The saved wallet. A new player starts with the given amount.</summary>
        public static Wallet Load(int startGold)
        {
            if (wallet != null) return wallet;
            wallet = new Wallet(PlayerPrefs.GetInt(Key, startGold));
            wallet.Changed += Save;
            return wallet;
        }

        /// <summary>Sets the amount and saves it, for example to refill while testing in the Editor.</summary>
        public static void Reset(int gold)
        {
            Load(gold).Set(gold);
            Save();
        }

        /// <summary>Forgets the loaded wallet so the next <see cref="Load"/> reads PlayerPrefs again.</summary>
        internal static void Unload()
        {
            if (wallet != null) wallet.Changed -= Save;
            wallet = null;
        }

        static void Save()
        {
            PlayerPrefs.SetInt(Key, wallet.Gold);
            PlayerPrefs.Save();
        }
    }
}
