using UnityEngine;
using UnityEngine.UI;

namespace ArrowOut.Game
{
    /// <summary>
    /// Shows the player's gold. When it appears it shows the current amount; while visible it counts toward changes,
    /// so a purchase in the shop counts down instead of jumping.
    /// </summary>
    sealed class GoldCounter : MonoBehaviour
    {
        [Tooltip("Chữ hiện số vàng")]
        [SerializeField] Text amount;
        [Tooltip("Đồng xu, nảy lên khi số vàng tăng")]
        [SerializeField] RectTransform coin;

        float shown;

        /// <summary>The number currently on screen, which may still be counting toward the real amount.</summary>
        public int Shown => Mathf.RoundToInt(shown);

        void OnEnable()
        {
            shown = GameController.PlayerGold.Gold;
            Write();
        }

        void Update()
        {
            int target = GameController.PlayerGold.Gold;
            if (Mathf.Approximately(shown, target)) return;
            bool rising = target > shown;
            float speed = Mathf.Max(30, Mathf.Abs(target - shown) * 4); // about a quarter of a second whatever the size
            shown = Mathf.MoveTowards(shown, target, speed * Time.unscaledDeltaTime);
            Write();
            if (rising && Mathf.Approximately(shown, target)) StartCoroutine(Tween.Pop(coin, 1.3f, 0.25f));
        }

        void Write() => amount.text = Shown.ToString();
    }
}
