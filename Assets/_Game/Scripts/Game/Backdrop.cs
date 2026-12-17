using UnityEngine;

namespace ArrowOut.Game
{
    /// <summary>Background behind the board, always covering the parent camera's view.</summary>
    /// <remarks>
    /// Only runs in Play Mode. It used to have [ExecuteAlways], so outside Play Mode it rescaled to the Game view size,
    /// which kept marking Game.unity as unsaved and stopped Unity from running tests.
    /// </remarks>
    [RequireComponent(typeof(SpriteRenderer))]
    sealed class Backdrop : MonoBehaviour
    {
        void LateUpdate()
        {
            var cam = GetComponentInParent<Camera>();
            Sprite sprite = GetComponent<SpriteRenderer>().sprite;
            if (!cam || !sprite) return;
            float height = cam.orthographicSize * 2;
            Vector2 size = sprite.bounds.size;
            Vector3 scale = Vector3.one * Mathf.Max(height / size.y, height * cam.aspect / size.x);
            if (transform.localScale != scale) transform.localScale = scale;
        }
    }
}
