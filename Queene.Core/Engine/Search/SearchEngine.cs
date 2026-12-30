using Queene.Core.Models;
using Queene.Core.Engine.Search.Evaluation;
using Queene.Core.MovesGenerating.Hashing;
using System.Collections.Generic;

namespace Queene.Core.Engine.Search
{
    public class SearchEngine
    {
        public const int Infinity = 999999;
        public const int MaxDepth = 32;

        private readonly Board _board;
        private readonly QuiescenceSearch _quiescenceSearch;
        private readonly SearchHeuristics _heuristics;
        private readonly bool _usePvs;
        private readonly Move[][] _moveBuffers = CreateMoveBuffers();
        private readonly List<ExtendedMove>[] _pvBuffers = CreatePvBuffers();

        public SearchStats Stats { get; } = new SearchStats();

        public SearchEngine(Board board, int initialDepth)
            : this(board, initialDepth, new SearchHeuristics())
        {
        }

        public SearchEngine(Board board, int initialDepth, SearchHeuristics heuristics)
            : this(board, initialDepth, heuristics, true)
        {
        }

        public SearchEngine(Board board, int initialDepth, SearchHeuristics heuristics, bool usePvs)
        {
            _board = board;
            _heuristics = heuristics;
            _usePvs = usePvs;
            _quiescenceSearch = new QuiescenceSearch(_board, Stats, _moveBuffers, _pvBuffers);
        }

        public (int, List<ExtendedMove>) Run(int alpha, int beta, int depth)
        {
            if (depth <= 0)
                return SearchNode(alpha, beta, depth, [], 0);

            var originalAlpha = alpha;
            var originalBeta = beta;
            List<ExtendedMove> previousPv = [];
            var bestScore = 0;

            for (var iterationDepth = 1; iterationDepth <= depth; iterationDepth++)
            {
                var (score, pv) = SearchNode(originalAlpha, originalBeta, iterationDepth, previousPv, 0);
                bestScore = score;
                previousPv = new List<ExtendedMove>(pv);
                Stats.SearchIterations++;
                Stats.BestValue = score;
                Stats.PV = new List<ExtendedMove>(previousPv);
            }

            return (bestScore, previousPv);
        }

        public (int, List<ExtendedMove>) RunFixedDepth(int alpha, int beta, int depth)
        {
            return RunFixedDepth(alpha, beta, depth, []);
        }

        public (int, List<ExtendedMove>) RunFixedDepth(
            int alpha,
            int beta,
            int depth,
            List<ExtendedMove> previousPv)
        {
            return SearchNode(alpha, beta, depth, previousPv, 0);
        }

        private (int, List<ExtendedMove>) SearchNode(
            int alpha,
            int beta,
            int depth,
            List<ExtendedMove> previousPv,
            int ply)
        {
            if (depth <= 0)
                return _quiescenceSearch.RunAtPly(alpha, beta,
                    Evaluation.Evaluation.Evaluate(_board.BoardContext), ply);

            Stats.NodesSearched++;
            var pv = GetPvBuffer(ply);
            pv.Clear();
            if (MaterialEvaluation.IsInsufficientMaterial(_board.BoardContext))
                return (0, pv);

            var key = _board.BoardContext.Hash;
            var originalAlpha = alpha;
            var originalBeta = beta;
            Move hashMove = default;
            var hasHashEntry = false;

            Stats.TranspositionTableProbes++;
            if (SearchTranspositionTable.TryProbe(key, depth, alpha, beta, ply,
                out var cachedScore, out hashMove, out var canCutoff))
            {
                Stats.TranspositionTableHits++;
                hasHashEntry = true;
                if (canCutoff && ply > 0)
                {
                    Stats.TranspositionTableCutoffs++;
                    return (cachedScore, pv);
                }
            }

            var moves = _board.GenerateMoves(_moveBuffers[ply], out var moveCount);
            _moveBuffers[ply] = moves;
            Stats.MovesGenerated += moveCount;

            if (moveCount == 0)
            {
                var terminalScore = _board.BoardContext.IsCheck ? -Infinity + ply : 0;
                SearchTranspositionTable.Store(key, depth, terminalScore,
                    SearchTranspositionTable.FlagExact, default, ply);
                return (terminalScore, pv);
            }

            var preferredMove = ply < previousPv.Count && PromoteMove(moves, moveCount, previousPv[ply].Move)
                ? previousPv[ply].Move
                : default;

            var bestScore = -Infinity;

            for (var i = 0; i < moveCount; i++)
            {
                MoveOrdering.SelectNextMove(moves, i, _board.BoardContext, preferredMove,
                    _heuristics, ply, moveCount, hasHashEntry ? hashMove : default);
                var searchedMove = moves[i];
                var extMove = _board.MakeMove(searchedMove);
                int score;
                List<ExtendedMove> currentPv;
                try
                {
                    var child = i == 0 || !_usePvs
                        ? SearchNode(-beta, -alpha, depth - 1, previousPv, ply + 1)
                        : SearchNode(-alpha - 1, -alpha, depth - 1, previousPv, ply + 1);
                    score = -child.Item1;
                    currentPv = child.Item2;

                    if (_usePvs && i > 0 && score > alpha && score < beta)
                    {
                        Stats.PvsResearches++;
                        child = SearchNode(-beta, -alpha, depth - 1, previousPv, ply + 1);
                        score = -child.Item1;
                        currentPv = child.Item2;
                    }
                }
                finally
                {
                    _board.UnmakeMove(extMove);
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    pv.Clear();
                    pv.Add(extMove);
                    pv.AddRange(currentPv);
                }

                if (score >= beta)
                {
                    Stats.BetaCutoffs++;
                    if (i == 0)
                        Stats.FirstMoveBetaCutoffs++;

                    for (var searchedIndex = 0; searchedIndex < i; searchedIndex++)
                        _heuristics.RecordQuietFailure(moves[searchedIndex], _board.BoardContext, depth);
                    _heuristics.RecordQuietCutoff(searchedMove, _board.BoardContext, ply, depth);

                    SearchTranspositionTable.Store(key, depth, bestScore,
                        SearchTranspositionTable.FlagLower, pv[0].Move, ply);
                    return (beta, pv);
                }

                if (score > alpha)
                    alpha = score;
            }

            var bound = bestScore <= originalAlpha
                ? SearchTranspositionTable.FlagUpper
                : bestScore >= originalBeta
                    ? SearchTranspositionTable.FlagLower
                    : SearchTranspositionTable.FlagExact;
            SearchTranspositionTable.Store(key, depth, bestScore, bound,
                pv.Count == 0 ? default : pv[0].Move, ply);

            return (bestScore, pv);
        }

        private static Move[][] CreateMoveBuffers()
        {
            var buffers = new Move[MaxDepth + QuiescenceSearch.MaxPly + 2][];
            for (var ply = 0; ply < buffers.Length; ply++)
                buffers[ply] = System.Array.Empty<Move>();
            return buffers;
        }

        private static List<ExtendedMove>[] CreatePvBuffers()
        {
            return new List<ExtendedMove>[MaxDepth + QuiescenceSearch.MaxPly + 2];
        }

        private List<ExtendedMove> GetPvBuffer(int ply)
        {
            return _pvBuffers[ply] ??= new List<ExtendedMove>();
        }

        private static bool PromoteMove(Move[] moves, int moveCount, Move preferredMove)
        {
            if (preferredMove.IsNullMove())
                return false;

            for (var i = 0; i < moveCount; i++)
            {
                if (moves[i] != preferredMove)
                    continue;

                if (i > 0)
                    (moves[0], moves[i]) = (moves[i], moves[0]);
                return true;
            }

            return false;
        }
    }
}
