using Queene.Core.Models;

namespace Queene.Core.Engine.Search
{
    /// <summary>
    /// How often a quiet move of a side from one square to another caused a cut off, in any position.
    /// Cut offs far from the leaves count more, see https://www.chessprogramming.org/History_Heuristic
    /// Not thread safe.
    /// </summary>
    public sealed class HistoryTable
    {
        //scores stay below this, so history moves are searched after the other ordered moves
        public const int MaxScore = 1 << 19;

        private readonly int[] _scores = new int[2 * 64 * 64];

        public int Get(int player, Move move) => _scores[Index(player, move)];

        public void Add(int player, Move move, int depth)
        {
            var index = Index(player, move);
            _scores[index] += depth * depth;

            //halving every score keeps their order
            if (_scores[index] >= MaxScore)
                for (int i = 0; i < _scores.Length; i++)
                    _scores[i] /= 2;
        }

        private static int Index(int player, Move move) =>
            (player << 12) | (move.GetFromSquare() << 6) | move.GetToSquare();
    }
}
