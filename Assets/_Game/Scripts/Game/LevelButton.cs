using UnityEngine;
using UnityEngine.UI;

namespace ArrowOut.Game
{
    /// <summary>Một ô trong màn hình chọn màn.</summary>
    sealed class LevelButton : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] Text number, caption;
        [SerializeField] Color wonColor;

        public Button Button => button;

        public void Show(int levelNumber, string levelName, bool open, bool won)
        {
            number.text = levelNumber.ToString();
            caption.text = open ? levelName : "Chưa mở";
            button.interactable = open;
            if (won) button.image.color = wonColor;
        }
    }
}
