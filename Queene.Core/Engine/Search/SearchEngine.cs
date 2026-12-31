using Queene.Core.Consts;
using Queene.Core.Models;
using System;
using System.Collections.Generic;

namespace Queene.Core.Engine.Search
{
    public class SearchEngine
    {
        public const int Infinity = 999999;
        public const int MaxDepth = 32;

        //scores further from zero than this are mates
        private const int MateThreshold = Infinity - 1000;

        private readonly Board _board;
        private readonly QuiescenceSearch _quiescenceSearch;
        private readonly int _initialDepth;
        private readonly TranspositionTable _table;
        private readonly KillerMoves _killers;
        private readonly HistoryTable _history = new();

        public SearchStats Stats { get; } = new SearchStats();

        /// <param name="board">Position to search</param>
        /// <param name="initialDepth">Depth which Run is going to be called with</param>
        /// <param name="table">Optional, can be shared with other engines</param>
        public SearchEngine(Board board, int initialDepth, TranspositionTable table = null)
        {
            _board = board;
            _quiescenceSearch = new QuiescenceSearch(_board, Stats);
            _initialDepth = initialDepth;
            _table = table;
            _killers = new KillerMoves(initialDepth);
        }

        /// <summary>
        /// Fail hard negamax with alpha-beta pruning
        /// </summary>
        public (int, List<ExtendedMove>) Run(int alpha, int beta, int depth)
        {
            var ply = _initialDepth - depth;

            if (depth == 0)
                return _quiescenceSearch.Run(alpha, beta, ply);

            //positions of depth zero are counted by the quiescence search
            Stats.NodesSearched++;

            var hash = _board.BoardContext.Hash;
            Move hashMove = default;

            if (_table != null && _table.TryGet(hash, out var entry))
            {
                hashMove = entry.BestMove;

                //a score inside of the window is searched again, so the principal variation stays complete
                if (entry.Depth >= depth)
                {
                    var stored = FromTableScore(entry.Score, ply);

                    if (entry.Bound != BoundType.Upper && stored >= beta)
                        return (beta, []);

                    if (entry.Bound != BoundType.Lower && stored <= alpha)
                        return (alpha, []);
                }
            }

            Span<Move> moves = stackalloc Move[BoardConsts.MAX_MOVES_NUMBER];
            int count = _board.GenerateMoves(moves);

            if (count == 0)
            {
                //shortest path to mate, otherwise draw
                var result = _board.BoardContext.IsCheck ? -(Infinity - ply) : 0;
                Store(hash, result, depth, ply, BoundType.Exact, default);

                return (result, []);
            }

            Span<int> scores = stackalloc int[count];
            MoveOrdering.ScoreMoves(_board.BoardContext, moves[..count], scores, hashMove, _killers.Get(ply), _history);

            List<ExtendedMove> pv = [];
            int bestScore = -Infinity;
            int originalAlpha = alpha;
            Move bestMove = default;

            for (int i = 0; i < count; i++)
            {
                var move = MoveOrdering.PickBest(moves[..count], scores, i);
                var extMove = _board.MakeMove(move);

                var (currentScore, currentPv) = Run(-beta, -alpha, depth - 1);

                _board.UnmakeMove(extMove);

                var score = -currentScore;

                if (score > bestScore)
                {
                    bestScore = score;
                    bestMove = move;
                    pv = [extMove]; //best move [PV]
                    pv.AddRange(currentPv);
                }

                if (score >= beta)
                {
                    //captures and promotions are already searched early
                    if (MoveOrdering.Score(_board.BoardContext, move) == 0)
                    {
                        _killers.Add(ply, move);
                        _history.Add(_board.BoardContext.Player.Current, move, depth);
                    }

                    Store(hash, beta, depth, ply, BoundType.Lower, move);
                    return (beta, pv); //cut off
                }

                if (score > alpha)
                    alpha = score;
            }

            //when no move raised alpha, none of them is known to be the best one
            if (alpha > originalAlpha)
                Store(hash, alpha, depth, ply, BoundType.Exact, bestMove);
            else
                Store(hash, alpha, depth, ply, BoundType.Upper, hashMove);

            return (alpha, pv);
        }

        private void Store(ulong hash, int score, int depth, int ply, BoundType bound, Move bestMove) =>
            _table?.Store(hash, new TranspositionEntry(ToTableScore(score, ply), depth, bound, bestMove));

        //mate scores count plies from the root, in the table they count from the stored position,
        //which can be reached again at another distance from the root
        private static int ToTableScore(int score, int ply) =>
            score > MateThreshold ? score + ply : score < -MateThreshold ? score - ply : score;

        private static int FromTableScore(int score, int ply) =>
            score > MateThreshold ? score - ply : score < -MateThreshold ? score + ply : score;
    }
}
