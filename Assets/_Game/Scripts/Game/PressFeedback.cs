using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ArrowOut.Game
{
    /// <summary>Nút lún xuống khi nhấn và kêu khi bấm.</summary>
    sealed class PressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        Button button;

        void Awake() => button = GetComponent<Button>();

        void OnDisable() => transform.localScale = Vector3.one;

        public void OnPointerDown(PointerEventData e)
        {
            if (button.interactable) transform.localScale = Vector3.one * 0.94f;
        }

        public void OnPointerUp(PointerEventData e) => transform.localScale = Vector3.one;

        public void OnPointerClick(PointerEventData e)
        {
            if (button.interactable) Sfx.Play(Sfx.Click);
        }
    }
}
