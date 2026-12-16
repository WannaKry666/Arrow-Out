using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ArrowOut.Game
{
    /// <summary>Bàn tay chỉ vào mũi tên nên nhấn, dùng cho màn có "guide": true.</summary>
    sealed class GuideHand : MonoBehaviour
    {
        const float Size = 1.5f;

        Vector3 target;

        public Vector3 Target => target;

        public static GuideHand Create(Transform parent)
        {
            var hand = new GameObject("GuideHand").AddComponent<GuideHand>();
            hand.transform.SetParent(parent, false);
            hand.transform.localScale = Vector3.one * Size;
            hand.transform.localRotation = Quaternion.Euler(0, 0, 25);
            Shapes.NewSprite("Outline", hand.transform, Shapes.HandOutline, Palette.Ink, Layers.Guide);
            Shapes.NewSprite("Fill", hand.transform, Shapes.Hand, Color.white, Layers.Guide + 1);
            return hand;
        }

        public void PointAt(Vector3 position)
        {
            target = position;
            LateUpdate();
        }

        void LateUpdate()
        {
            // Nhấp nhô dọc theo ngón tay, đầu ngón chạm đúng đích.
            float lift = 0.18f * (0.5f + 0.5f * Mathf.Sin(Time.time * 6));
            Vector3 finger = transform.localRotation * Vector3.up;
            transform.localPosition = target - finger * (Shapes.HandTip * Size + lift);
        }
    }

    /// <summary>Giấy màu rơi khi thắng, vẽ trên cả giao diện.</summary>
    sealed class Confetti : MonoBehaviour
    {
        const int Count = 70;
        const float Seconds = 2.6f;

        /// <param name="board">Giấy màu biến mất cùng bảng khi sang màn khác.</param>
        public static void Burst(Camera cam, Transform board)
        {
            var confetti = new GameObject("Confetti").AddComponent<Confetti>();
            confetti.transform.SetParent(board, false);
            confetti.StartCoroutine(confetti.Fall(cam));
        }

        IEnumerator Fall(Camera cam)
        {
            float height = cam.orthographicSize * 2, width = height * cam.aspect;
            Vector3 center = cam.transform.position;
            center.z = 0;
            List<GameConfig.ArrowColor> colors = GameConfig.Current.arrowColors;
            var pieces = new Transform[Count];
            var speed = new Vector3[Count];
            var spin = new float[Count];
            for (int i = 0; i < Count; i++)
            {
                Transform piece = Shapes.NewSprite("Piece", transform, Shapes.Rounded,
                    colors[i % colors.Count].color, Layers.Confetti).transform;
                piece.localScale = new Vector3(0.016f, 0.01f) * height;
                piece.position = center + new Vector3(Random.Range(-0.5f, 0.5f) * width,
                    Random.Range(0.5f, 0.9f) * height);
                pieces[i] = piece;
                speed[i] = new Vector3(Random.Range(-0.08f, 0.08f), Random.Range(-0.75f, -0.45f)) * height;
                spin[i] = Random.Range(-400f, 400f);
            }
            for (float t = 0; t < Seconds; t += Time.deltaTime)
            {
                for (int i = 0; i < Count; i++)
                {
                    pieces[i].position += speed[i] * Time.deltaTime;
                    pieces[i].Rotate(0, 0, spin[i] * Time.deltaTime);
                }
                yield return null;
            }
            Destroy(gameObject);
        }
    }

    static class Tween
    {
        /// <summary>Phóng từ cỡ ban đầu về cỡ thật, hơi quá đà rồi lắng lại.</summary>
        public static IEnumerator Pop(Transform target, float from, float seconds)
        {
            for (float t = 0; t < seconds && target; t += Time.deltaTime)
            {
                float k = t / seconds - 1;
                target.localScale = Vector3.one * Mathf.LerpUnclamped(from, 1, 1 + 2.70158f * k * k * k + 1.70158f * k * k);
                yield return null;
            }
            if (target) target.localScale = Vector3.one;
        }
    }
}
