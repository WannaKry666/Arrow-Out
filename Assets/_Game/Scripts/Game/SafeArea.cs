using UnityEngine;

namespace ArrowOut.Game
{
    /// <summary>Shrinks the frame to the part of the screen not covered by a notch or gesture bar.</summary>
    sealed class SafeArea : MonoBehaviour
    {
        Rect applied;

        /// <summary>Safe area as a fraction of the screen, 0 to 1.</summary>
        public static Rect Normalized
        {
            get
            {
                Rect safe = Screen.safeArea;
                if (Screen.width <= 0 || Screen.height <= 0) return new Rect(0, 0, 1, 1);
                return new Rect(safe.x / Screen.width, safe.y / Screen.height,
                    safe.width / Screen.width, safe.height / Screen.height);
            }
        }

        void OnEnable() => Apply();

        void Update()
        {
            if (applied != Normalized) Apply();
        }

        void Apply()
        {
            applied = Normalized;
            var rect = (RectTransform)transform;
            rect.anchorMin = applied.min;
            rect.anchorMax = applied.max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
