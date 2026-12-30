using Queene.Core.Consts;
using Queene.Core.Models;
using Queene.Core.MovesGenerating.Hashing;
using System;

namespace Queene.Core.Engine.PerftCounter
{
    public class Perft
    {
        private readonly Board _board;

        public Perft(Board board)
        {
            _board = board;
        }

        public ulong Run(int depth)
        {
            Span<Move> moves = stackalloc Move[BoardConsts.MAX_MOVES_NUMBER];
            int count = _board.GenerateMoves(moves);

            if (depth == 1)
                return (ulong)count;

            //if (PerftTranspositionTable.TryGet(_board.BoardContext.Hash, depth, out ulong cachedNodes))
            //    return cachedNodes;

            ulong nodes = 0;

            for (int i = 0; i < count; i++)
            {
                var extMove = _board.MakeMove(moves[i]);

                nodes += Run(depth - 1);

                _board.UnmakeMove(extMove);
            }

            //PerftTranspositionTable.Store(_board.BoardContext.Hash, depth, nodes);

            return nodes;
        }
    }
}
