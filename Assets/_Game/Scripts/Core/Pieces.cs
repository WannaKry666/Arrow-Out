using System.Collections.Generic;

namespace ArrowOut.Core
{
    public sealed class Arrow
    {
        public string Id { get; internal set; }
        public string Color { get; internal set; }

        /// <summary>Body cells, from tail to head.</summary>
        public IReadOnlyList<Cell> Body { get; internal set; }

        public Dir HeadDir { get; internal set; }

        /// <summary>Cells the head passes through to leave the board, excluding its current cell. Never changes, so computed once.</summary>
        public IReadOnlyList<Cell> Route { get; internal set; }

        /// <summary>Other arrows on this arrow's escape route at the start of the level.</summary>
        public IReadOnlyCollection<Arrow> Blockers { get; internal set; }

        public Cell Head => Body[Body.Count - 1];

        public override string ToString() => Id;
    }
}
