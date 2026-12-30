using Queene.Core.Enums;
using Queene.Core.Engine.Search.Evaluation;
using Queene.Core.Models;
using System.Collections.Generic;

namespace Queene.Core.Engine.Search
{
    public class QuiescenceSearch
    {
        public const int MaxPly = 32;
        private readonly Board _board;
        private readonly SearchStats _stats;
        private readonly Move[][] _moveBuffers;
        private readonly List<ExtendedMove>[] _pvBuffers;

        public QuiescenceSearch(Board board)
            : this(board, new SearchStats())
        {
        }

        public QuiescenceSearch(Board board, SearchStats stats)
            : this(board, stats, CreateMoveBuffers(), CreatePvBuffers())
        {
        }

        internal QuiescenceSearch(
            Board board,
            SearchStats stats,
            Move[][] moveBuffers,
            List<ExtendedMove>[] pvBuffers)
        {
            _board = board;
            _stats = stats;
            _moveBuffers = moveBuffers;
            _pvBuffers = pvBuffers;
        }

        public (int, List<ExtendedMove>) Run(int alpha, int beta, int? standPat = null)
        {
            return RunAtPly(alpha, beta, standPat, 0);
        }

        internal (int, List<ExtendedMove>) RunAtPly(int alpha, int beta, int? standPat, int initialPly)
        {
            return Run(alpha, beta, standPat, initialPly, 0);
        }

        private (int, List<ExtendedMove>) Run(
            int alpha,
            int beta,
            int? standPat,
            int ply,
            int quiescencePly)
        {
            _stats.QuiescenceNodesSearched++;
            var pv = GetPvBuffer(ply);
            pv.Clear();
            if (MaterialEvaluation.IsInsufficientMaterial(_board.BoardContext))
                return (0, pv);

            var isInCheck = _board.IsInCheck;
            var eval = standPat ?? Evaluation.Evaluation.Evaluate(_board.BoardContext);
            var bestScore = isInCheck ? -SearchEngine.Infinity : eval;

            if (!isInCheck)
            {
                if (eval >= beta)
                    return (bestScore, pv);

                if (eval > alpha)
                    alpha = eval;
            }

            var moves = _board.GenerateMoves(_moveBuffers[ply], out var moveCount,
                isInCheck ? MoveGenerationTypeEnum.All : MoveGenerationTypeEnum.OnlyCaptures);
            _moveBuffers[ply] = moves;
            _stats.MovesGenerated += moveCount;

            if (moveCount == 0)
            {
                if (isInCheck)
                    return (-SearchEngine.Infinity + ply, pv);

                var allMoves = _board.GenerateMoves(_moveBuffers[ply], out var allMoveCount);
                _moveBuffers[ply] = allMoves;
                _stats.MovesGenerated += allMoveCount;
                if (allMoveCount == 0)
                    return (0, pv);
            }

            if (quiescencePly >= MaxPly)
                return (bestScore, pv);

            for (var index = 0; index < moveCount; index++)
            {
                MoveOrdering.SelectNextMove(moves, index, _board.BoardContext, default,
                    moveCount: moveCount);
                var extMove = _board.MakeMove(moves[index]);
                int score;
                List<ExtendedMove> currentPv;
                try
                {
                    var child = Run(-beta, -alpha, null, ply + 1, quiescencePly + 1);
                    score = -child.Item1;
                    currentPv = child.Item2;
                }
                finally
                {
                    _board.UnmakeMove(extMove);
                }

                if (score >= beta)
                {
                    _stats.BetaCutoffs++;
                    if (index == 0)
                        _stats.FirstMoveBetaCutoffs++;
                    return (score, pv);
                }

                if (score > bestScore)
                    bestScore = score;

                if (score > alpha)
                {
                    alpha = score;
                    pv.Clear();
                    pv.Add(extMove);
                    pv.AddRange(currentPv);
                }
            }

            return (bestScore, pv);
        }

        private static Move[][] CreateMoveBuffers()
        {
            var buffers = new Move[SearchEngine.MaxDepth + MaxPly + 2][];
            for (var ply = 0; ply < buffers.Length; ply++)
                buffers[ply] = System.Array.Empty<Move>();
            return buffers;
        }

        private static List<ExtendedMove>[] CreatePvBuffers()
        {
            return new List<ExtendedMove>[SearchEngine.MaxDepth + MaxPly + 2];
        }

        private List<ExtendedMove> GetPvBuffer(int ply)
        {
            return _pvBuffers[ply] ??= new List<ExtendedMove>();
        }
    }
}
