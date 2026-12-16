using System;
using System.Collections.Generic;
using ArrowOut.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ArrowOut.Game
{
    /// <summary>Màn hình chọn màn. Số nút lấy từ danh sách file nên có thêm file là có thêm nút.</summary>
    sealed class LevelMenu : MonoBehaviour
    {
        [SerializeField] RectTransform content;
        [SerializeField] LevelButton buttonPrefab;

        readonly List<Button> buttons = new List<Button>();

        public IReadOnlyList<Button> Buttons => buttons;
        public bool Visible => gameObject.activeSelf;

        public void Show(IReadOnlyList<LevelFile> levels, Action<int> play)
        {
            Samples.Clear(content);
            buttons.Clear();
            for (int i = 0; i < levels.Count; i++)
            {
                int index = i;
                LevelButton item = Instantiate(buttonPrefab, content);
                item.name = levels[i].FileName;
                item.Show(i + 1, levels[i].Data.name, Progress.IsUnlocked(levels, i), Progress.IsWon(levels[i]));
                item.Button.onClick.AddListener(() => play(index));
                buttons.Add(item.Button);
            }
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);
    }

    static class Samples
    {
        /// <summary>Xóa các con cũ, kể cả tim và nút mẫu đặt sẵn trong prefab để dễ chỉnh bố cục.</summary>
        public static void Clear(Transform parent)
        {
            foreach (Transform child in parent)
            {
                child.gameObject.SetActive(false); // Destroy chờ tới cuối khung hình, ẩn ngay để không chiếm chỗ
                UnityEngine.Object.Destroy(child.gameObject);
            }
        }
    }
}
