using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ArrowOut.Game
{
    /// <summary>Button face sinks onto its bottom edge when pressed and clicks when tapped.</summary>
    sealed class PressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        [Tooltip("Mặt nút, lún xuống khi nhấn")]
        [SerializeField] RectTransform face;
        [Tooltip("Mặt nút lún xuống bao nhiêu khi nhấn")]
        [SerializeField, Min(0)] float depth = 10;

        Button button;
        Vector2 rest;

        void Awake()
        {
            button = GetComponent<Button>();
            rest = face.anchoredPosition;
        }

        void OnDisable() => Release();

        public void OnPointerDown(PointerEventData e)
        {
            if (button.interactable) face.anchoredPosition = rest + Vector2.down * depth;
        }

        public void OnPointerUp(PointerEventData e) => Release();

        public void OnPointerClick(PointerEventData e)
        {
            if (button.interactable) Sfx.Play(Sfx.Click);
        }

        void Release() => face.anchoredPosition = rest;
    }
}
