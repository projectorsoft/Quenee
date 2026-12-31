using Queene.Core.Consts;
using Queene.Core.Models;
using Queene.Core.MovesGenerating.Hashing;
using System;

namespace Queene.Core.Engine.PerftCounter
{
    /// <param name="board">Board with the position to count moves of</param>
    /// <param name="table">
    /// Optional, avoids counting repeated positions again. Leave it out to verify move generation,
    /// as it relies on the position hash.
    /// </param>
    public class Perft(Board board, PerftTranspositionTable table = null)
    {
        private readonly Board _board = board;
        private readonly PerftTranspositionTable _table = table;

        public ulong Run(int depth)
        {
            Span<Move> moves = stackalloc Move[BoardConsts.MAX_MOVES_NUMBER];

            //the moves of the last ply are only counted, which is also cheaper than a table lookup
            if (depth == 1)
                return (ulong)_board.CountMoves();

            var hash = _board.BoardContext.Hash;

            if (_table != null && _table.TryGet(hash, depth, out ulong cachedNodes))
                return cachedNodes;

            int count = _board.GenerateMoves(moves);
            ulong nodes = 0;

            for (int i = 0; i < count; i++)
            {
                var extMove = _board.MakeMove(moves[i]);

                nodes += Run(depth - 1);

                _board.UnmakeMove(extMove);
            }

            _table?.Store(hash, depth, nodes);

            return nodes;
        }
    }
}
