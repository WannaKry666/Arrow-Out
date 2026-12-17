using System;
using System.Collections.Generic;
using ArrowOut.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ArrowOut.Game
{
    /// <summary>
    /// Main screen: three robots around the arrow jar, a sign showing the next level number, and a big Play button.
    /// Play always opens the first level not yet won; once all are won it opens the last one.
    /// </summary>
    sealed class LevelMenu : MonoBehaviour
    {
        [Tooltip("Nút mở bảng cài đặt")]
        [SerializeField] Button settingsButton;
        [Tooltip("Nút mở shop")]
        [SerializeField] Button shopButton;
        [Tooltip("Nút Chơi to, mở màn đầu tiên chưa thắng")]
        [SerializeField] Button playButton;
        [Tooltip("Số level sắp chơi trên biển")]
        [SerializeField] Text number;
        [Tooltip("Hộp mũi tên, nảy lên khi hiện màn hình chính")]
        [SerializeField] RectTransform jar;

        public Button SettingsButton => settingsButton;
        public Button ShopButton => shopButton;
        public Button PlayButton => playButton;
        public bool Visible => gameObject.activeSelf;

        /// <summary>Level the Play button opens, counted from 0; -1 when there are no levels.</summary>
        public int PlayIndex { get; private set; }

        public void Show(IReadOnlyList<LevelFile> levels, Action<int> play)
        {
            gameObject.SetActive(true);
            int next = NextLevel(levels);
            bool allWon = next < 0 && levels.Count > 0;
            PlayIndex = allWon ? levels.Count - 1 : next;

            number.text = PlayIndex < 0 ? "-" : (PlayIndex + 1).ToString();

            playButton.interactable = PlayIndex >= 0;
            playButton.onClick.RemoveAllListeners();
            int index = PlayIndex;
            playButton.onClick.AddListener(() => play(index));
            StartCoroutine(Tween.Pop(jar, 0.9f, 0.35f));
        }

        public void Hide() => gameObject.SetActive(false);

        /// <summary>The first level not yet won, -1 when all are won or there are no levels.</summary>
        /// <remarks>Every level before it is won, so it is always unlocked (see <see cref="Progress.IsUnlocked"/>).</remarks>
        public static int NextLevel(IReadOnlyList<LevelFile> levels)
        {
            for (int i = 0; i < levels.Count; i++)
                if (!Progress.IsWon(levels[i])) return i;
            return -1;
        }
    }

    static class Samples
    {
        /// <summary>Removes old children, including the sample hearts and buttons placed in the prefab for layout.</summary>
        public static void Clear(Transform parent)
        {
            foreach (Transform child in parent)
            {
                child.gameObject.SetActive(false); // Destroy waits until the end of the frame; hide now so it takes no space
                UnityEngine.Object.Destroy(child.gameObject);
            }
        }
    }
}
