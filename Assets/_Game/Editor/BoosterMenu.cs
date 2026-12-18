using ArrowOut.Data;
using ArrowOut.Game;
using UnityEditor;
using UnityEngine;

namespace ArrowOut.Editor
{
    /// <summary>Refills the player's boosters and gold while testing, without winning levels or buying in the shop.</summary>
    static class BoosterMenu
    {
        const int GoldStep = 100;

        [MenuItem("Arrow Out/Refill Boosters")]
        static void Refill()
        {
            GameConfig config = GameConfig.Current;
            Boosters.Reset(config.startHints, config.startFreezes);
            Debug.Log($"Đã nạp lại booster: {config.startHints} Gợi ý, {config.startFreezes} Ngưng đọng.");
        }

        [MenuItem("Arrow Out/Add 100 Gold")]
        static void AddGold()
        {
            Gold.Load(GameConfig.Current.startGold).Add(GoldStep);
            Debug.Log($"Đã cộng {GoldStep} vàng, giờ có {Gold.Load(0).Gold} vàng.");
        }

        [MenuItem("Arrow Out/Reset Gold")]
        static void ResetGold()
        {
            int start = GameConfig.Current.startGold;
            Gold.Reset(start);
            Debug.Log($"Đã đặt lại vàng về {start}.");
        }
    }
}
