using ArrowOut.Core;
using UnityEngine;

namespace ArrowOut.Game
{
    /// <summary>Sợi dây buộc hai mũi tên, kéo theo khi chúng di chuyển và đứt khi bị kéo quá dài.</summary>
    sealed class LinkView : MonoBehaviour
    {
        const float Stretch = 2.5f; // dài thêm tối đa trước khi đứt, tính bằng ô

        ArrowView a, b;
        float maxLength;
        int knotA, knotB; // thứ tự ô trên thân, tính từ đuôi
        Strip edge, rope;
        Transform endA, endB;

        public void Init(Arrow arrowA, ArrowView viewA, Arrow arrowB, ArrowView viewB)
        {
            a = viewA;
            b = viewB;
            FindClosestCells(arrowA, arrowB);
            edge = Strip.Create("Edge", transform, Palette.Ink, 0.2f, Layers.Link);
            rope = Strip.Create("Rope", transform, Palette.Rope, 0.11f, Layers.Link + 1);
            endA = NewKnot();
            endB = NewKnot();
            maxLength = Vector3.Distance(a.PointOnBody(knotA), b.PointOnBody(knotB)) + Stretch;
            LateUpdate();
        }

        void FindClosestCells(Arrow arrowA, Arrow arrowB)
        {
            float best = float.MaxValue;
            for (int i = 0; i < arrowA.Body.Count; i++)
                for (int j = 0; j < arrowB.Body.Count; j++)
                {
                    float distance = (BoardView.Center(arrowA.Body[i]) - BoardView.Center(arrowB.Body[j])).sqrMagnitude;
                    if (distance >= best) continue;
                    best = distance;
                    knotA = i;
                    knotB = j;
                }
        }

        Transform NewKnot()
        {
            Transform knot = Shapes.NewSprite("Knot", transform, Shapes.Circle, Palette.Ink, Layers.Link + 2).transform;
            knot.localScale = Vector3.one * 0.3f;
            Shapes.NewSprite("Center", knot, Shapes.Circle, Palette.Rope, Layers.Link + 3).transform.localScale =
                Vector3.one * 0.6f;
            return knot;
        }

        void LateUpdate()
        {
            if (!a || !b || Vector3.Distance(a.PointOnBody(knotA), b.PointOnBody(knotB)) > maxLength)
            {
                Destroy(gameObject);
                return;
            }
            Vector3 from = a.PointOnBody(knotA), to = b.PointOnBody(knotB);
            edge.SetPoints(from, to);
            rope.SetPoints(from, to);
            endA.localPosition = from;
            endB.localPosition = to;
        }
    }
}
