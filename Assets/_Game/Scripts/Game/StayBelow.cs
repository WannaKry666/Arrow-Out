using UnityEngine;

namespace ArrowOut.Game
{
    /// <summary>
    /// Keeps this frame below another frame (for example the top bar). The position set in the prefab is the desired one;
    /// it is pushed down only when the screen is short enough for the two frames to overlap.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    sealed class StayBelow : MonoBehaviour
    {
        [Tooltip("Khung cần nằm dưới, ví dụ thanh trên cùng")]
        [SerializeField] RectTransform limit;
        [Tooltip("Khoảng cách tối thiểu tới cạnh dưới của khung kia"), SerializeField, Min(0)] float gap = 20;

        readonly Vector3[] corners = new Vector3[4];
        RectTransform rect;
        Vector2 rest;

        void Awake()
        {
            rect = (RectTransform)transform;
            rest = rect.anchoredPosition;
        }

        void LateUpdate()
        {
            Vector2 target = rest;
            rect.GetWorldCorners(corners);
            float top = corners[1].y + (rest.y - rect.anchoredPosition.y) * rect.parent.lossyScale.y;
            limit.GetWorldCorners(corners);
            float overlap = top - (corners[0].y - gap * limit.lossyScale.y);
            if (overlap > 0) target.y -= overlap / rect.parent.lossyScale.y;
            if (rect.anchoredPosition != target) rect.anchoredPosition = target;
        }
    }
}
