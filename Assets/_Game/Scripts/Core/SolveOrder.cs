using System.Collections.Generic;
using System.Linq;

namespace ArrowOut.Core
{
    /// <summary>
    /// Solves round by round: each round removes every arrow that is free. An arrow's round is the earliest it can be removed;
    /// the number of rounds is the longest blocking chain. Arrows that can never be removed (blocked in a loop) are in <see cref="Stuck"/>.
    /// </summary>
    public sealed class SolveOrder
    {
        readonly List<List<Arrow>> rounds = new List<List<Arrow>>();
        readonly Dictionary<Arrow, int> roundOf = new Dictionary<Arrow, int>();

        /// <summary>Round i (from 0) holds the arrows removable in that round, in level file order.</summary>
        public IReadOnlyList<IReadOnlyList<Arrow>> Rounds => rounds;

        public IReadOnlyList<Arrow> Stuck { get; private set; }

        public bool Solvable => Stuck.Count == 0;

        /// <summary>The round it can be removed in, counted from 1 like the number shown in the tool; -1 if stuck.</summary>
        public int RoundOf(Arrow a) => roundOf.TryGetValue(a, out int r) ? r + 1 : -1;

        /// <summary>Every removable arrow, rounds joined in order.</summary>
        public IEnumerable<Arrow> Sequence => rounds.SelectMany(r => r);

        /// <summary>Requires <see cref="Arrow.Blockers"/> to be computed.</summary>
        public static SolveOrder Compute(IReadOnlyList<Arrow> arrows)
        {
            var order = new SolveOrder();
            var left = new HashSet<Arrow>(arrows);
            while (left.Count > 0)
            {
                List<Arrow> free = arrows.Where(a => left.Contains(a) && !a.Blockers.Any(left.Contains)).ToList();
                if (free.Count == 0) break;
                foreach (Arrow a in free) order.roundOf[a] = order.rounds.Count;
                order.rounds.Add(free);
                left.ExceptWith(free);
            }
            order.Stuck = arrows.Where(left.Contains).ToList();
            return order;
        }
    }
}
