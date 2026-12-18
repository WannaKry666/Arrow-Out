using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ArrowOut.Game
{
    /// <summary>
    /// Win panel: a ribbon with the level name, a rating from the hearts kept, the gold earned on a pile of coins,
    /// a big Continue button and a close button that goes back to the menu. The layout lives in the WinPanel prefab.
    /// </summary>
    sealed class WinPanel : MonoBehaviour
    {
        [Tooltip("Khung xanh, nảy lên khi mở; chiều cao đổi theo việc có phần thưởng hay không")]
        [SerializeField] RectTransform card;
        [Tooltip("Dải băng cam trên đầu khung, rơi xuống sau khung")]
        [SerializeField] RectTransform ribbon;
        [Tooltip("Chữ trên dải băng, ví dụ \"Màn 6\"")]
        [SerializeField] Text levelName;
        [Tooltip("Lời khen theo số tim còn, ví dụ \"Hoàn hảo!\"")]
        [SerializeField] Text rating;
        [Tooltip("Nhóm \"Phần thưởng:\" và đống xu, ẩn khi không được vàng")]
        [SerializeField] GameObject reward;
        [Tooltip("Đống đồng xu, nảy lên khi mở")]
        [SerializeField] RectTransform coins;
        [Tooltip("Số vàng thưởng, đếm từ 0 lên")]
        [SerializeField] Text rewardAmount;
        [Tooltip("Nút xanh lá: sang màn tiếp hoặc chơi lại")]
        [SerializeField] Button continueButton;
        [Tooltip("Chữ trên nút xanh lá")]
        [SerializeField] Text continueLabel;
        [Tooltip("Nút X đỏ ở góc: về màn hình chính")]
        [SerializeField] Button closeButton;
        [Tooltip("Chiều cao khung khi có phần thưởng")]
        [SerializeField] float cardHeight = 1000;
        [Tooltip("Phần thưởng chiếm bao nhiêu chiều cao; khung ngắn đi chừng này khi không được vàng")]
        [SerializeField] float rewardHeight = 380;
        [Tooltip("Số giây đếm vàng từ 0 lên")]
        [SerializeField] float countSeconds = 0.6f;

        public Button ContinueButton => continueButton;
        public Button CloseButton => closeButton;
        public bool Visible => gameObject.activeSelf;
        public string Rating => rating.text;
        public bool RewardVisible => reward.activeSelf;
        public Transform RewardTransform => reward.transform;
        /// <summary>The gold text once the count-up has finished.</summary>
        public string RewardText { get; private set; }

        /// <param name="gold">Gold just earned; 0 hides the reward and shortens the panel.</param>
        public void Show(string levelText, string ratingText, int gold, string continueText,
            UnityAction onContinue, UnityAction onClose)
        {
            levelName.text = levelText;
            rating.text = ratingText;
            continueLabel.text = continueText;
            continueButton.onClick.RemoveAllListeners();
            continueButton.onClick.AddListener(onContinue);
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(onClose);

            bool rewarded = gold > 0;
            reward.SetActive(rewarded);
            RewardText = GameText.Get(GameText.WinReward, gold);
            rewardAmount.text = GameText.Get(GameText.WinReward, 0);
            card.sizeDelta = new Vector2(card.sizeDelta.x, cardHeight - (rewarded ? 0 : rewardHeight));

            gameObject.SetActive(true);
            StopAllCoroutines();
            StartCoroutine(Tween.Pop(card, 0.8f, 0.35f));
            StartCoroutine(DropRibbon());
            if (rewarded) StartCoroutine(PopCoins(gold));
        }

        public void Hide() => gameObject.SetActive(false);

        IEnumerator DropRibbon()
        {
            ribbon.localScale = Vector3.zero;
            yield return new WaitForSeconds(0.12f);
            yield return Tween.Pop(ribbon, 0.4f, 0.35f);
        }

        IEnumerator PopCoins(int gold)
        {
            coins.localScale = Vector3.zero;
            yield return new WaitForSeconds(0.25f);
            StartCoroutine(Tween.Pop(coins, 0.3f, 0.45f));
            for (float t = 0; t < countSeconds; t += Time.deltaTime)
            {
                rewardAmount.text = GameText.Get(GameText.WinReward, Mathf.RoundToInt(gold * t / countSeconds));
                yield return null;
            }
            rewardAmount.text = RewardText;
        }
    }
}
