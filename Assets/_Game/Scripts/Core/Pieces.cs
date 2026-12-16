using System.Collections.Generic;

namespace ArrowOut.Core
{
    public sealed class Arrow
    {
        public string Id { get; internal set; }
        public string Color { get; internal set; }

        /// <summary>Các ô của thân, từ đuôi tới đầu.</summary>
        public IReadOnlyList<Cell> Body { get; internal set; }

        public Dir HeadDir { get; internal set; }

        /// <summary>Đường thoát khi bảng không còn mũi tên nào khác. Vật cố định không đổi nên chỉ tính một lần.</summary>
        public Route Route { get; internal set; }

        public ArrowGroup Group { get; internal set; }

        public Cell Head => Body[Body.Count - 1];

        public override string ToString() => Id;
    }

    /// <summary>Những mũi tên đi cùng nhau: một mũi tên đơn, hoặc một cặp liên kết.</summary>
    public sealed class ArrowGroup
    {
        public IReadOnlyList<Arrow> Arrows { get; internal set; }

        /// <summary>Các nhóm khác nằm trên đường thoát của nhóm này lúc đầu màn.</summary>
        public IReadOnlyCollection<ArrowGroup> Blockers { get; internal set; }

        public bool IsLinked => Arrows.Count > 1;
    }

    public sealed class Corner
    {
        public Cell Cell { get; internal set; }
        public Dir OpenA { get; internal set; }
        public Dir OpenB { get; internal set; }
    }

    public sealed class Pipe
    {
        /// <summary>Các ô từ miệng thứ nhất tới miệng thứ hai.</summary>
        public IReadOnlyList<Cell> Cells { get; internal set; }

        /// <summary>Steps[i] là hướng đi từ Cells[i] sang Cells[i+1].</summary>
        public IReadOnlyList<Dir> Steps { get; internal set; }
    }
}
