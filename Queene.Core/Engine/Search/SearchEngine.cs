using Queene.Core.Consts;
using Queene.Core.Models;
using System;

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
        private readonly PrincipalVariationTable _pv = new();
        private readonly Move[] _previousPv;

        //true while the position is reached by the moves of the previous line
        private bool _followPv = true;

        public SearchStats Stats { get; } = new SearchStats();

        /// <summary>
        /// Moves both sides are expected to play, as found by the last Run
        /// </summary>
        public ReadOnlySpan<Move> PrincipalVariation => _pv.Line(0);

        /// <param name="board">Position to search</param>
        /// <param name="initialDepth">Depth which Run is going to be called with</param>
        /// <param name="table">Optional, can be shared with other engines</param>
        /// <param name="previousPv">Optional principal variation of a shallower search, its moves are searched first</param>
        public SearchEngine(Board board, int initialDepth, TranspositionTable table = null, Move[] previousPv = null)

        {
            _board = board;
            _quiescenceSearch = new QuiescenceSearch(_board, Stats, _pv);
            _initialDepth = initialDepth;
            _table = table;
            _killers = new KillerMoves(initialDepth);
            _previousPv = previousPv ?? [];
        }

        /// <summary>
        /// Fail hard principal variation search: negamax with alpha-beta pruning, where moves following
        /// the best one only have to show that they are not better, see https://www.chessprogramming.org/Principal_Variation_Search
        /// </summary>
        public int Run(int alpha, int beta, int depth)
        {
            var ply = _initialDepth - depth;

            //the same position may be searched again, with another window
            if (ply == 0)
                _followPv = true;

            if (depth == 0)
                return _quiescenceSearch.Run(alpha, beta, ply);

            //positions of depth zero are counted by the quiescence search
            Stats.NodesSearched++;
            _pv.Clear(ply);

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
                        return beta;

                    if (entry.Bound != BoundType.Lower && stored <= alpha)
                        return alpha;
                }
            }

            Span<Move> moves = stackalloc Move[BoardConsts.MAX_MOVES_NUMBER];
            int count = _board.GenerateMoves(moves);

            if (count == 0)
            {
                //shortest path to mate, otherwise draw
                var result = _board.BoardContext.IsCheck ? -(Infinity - ply) : 0;
                Store(hash, result, depth, ply, BoundType.Exact, default);

                return result;
            }

            Span<int> scores = stackalloc int[count];
            var pvMove = _followPv && ply < _previousPv.Length ? _previousPv[ply] : default;
            var firstMove = pvMove.IsNullMove() ? hashMove : pvMove;
            MoveOrdering.ScoreMoves(_board.BoardContext, moves[..count], scores, firstMove, _killers.Get(ply), _history);

            int bestScore = -Infinity;
            int originalAlpha = alpha;
            Move bestMove = default;
            bool raisedAlpha = false;

            for (int i = 0; i < count; i++)
            {
                var move = MoveOrdering.PickBest(moves[..count], scores, i);
                var extMove = _board.MakeMove(move);

                _followPv = move == pvMove;
                int score;

                if (!raisedAlpha)
                    score = -Run(-beta, -alpha, depth - 1);
                else
                {
                    //a null window can only tell whether the move is better than the best one
                    score = -Run(-alpha - 1, -alpha, depth - 1);

                    //it is, so its score is needed
                    if (score > alpha && score < beta)
                    {
                        _followPv = move == pvMove;
                        score = -Run(-beta, -alpha, depth - 1);
                    }
                }


                _board.UnmakeMove(extMove);

                if (score > bestScore)
                {
                    bestScore = score;
                    bestMove = move;
                    _pv.Update(ply, move);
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
                    return beta; //cut off
                }

                if (score > alpha)
                {
                    alpha = score;
                    raisedAlpha = true;
                }
            }

            //when no move raised alpha, none of them is known to be the best one
            if (alpha > originalAlpha)
                Store(hash, alpha, depth, ply, BoundType.Exact, bestMove);
            else
                Store(hash, alpha, depth, ply, BoundType.Upper, hashMove);

            return alpha;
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
