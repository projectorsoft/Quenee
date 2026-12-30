using Queene.Core.Engine.Search.Evaluation;
using Queene.Core.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Queene.Core.Engine.Search
{
    public class ParallelSearch(IQueeneGame game, bool usePvs = true)
    {
        private readonly IQueeneGame _game = game;
        private readonly bool _usePvs = usePvs;

        public delegate void PrintResults(string move, long count, string pv);
        public event PrintResults OnPrintResults;

        public SearchStats Stats { get; } = new SearchStats();

        public ExtendedMove RunInParallel(int depth) => RunRootSearch(depth);

        public ExtendedMove RunRootSearch(int depth)
        {
            var board = _game.CloneBoard();
            if (MaterialEvaluation.IsInsufficientMaterial(board.BoardContext))
                return default;

            var moves = _game.GenerateMoves();
            if (moves.Length == 0)
                return default;

            var candidates = moves.Select(move => new RootCandidate(move, board, depth, _usePvs)).ToArray();
            var bestCandidateIndex = 0;
            var maximumDepth = Math.Max(1, depth);

            for (var iterationDepth = 1; iterationDepth <= maximumDepth; iterationDepth++)
            {
                var orderedCandidates = candidates
                    .OrderBy(candidate => candidate == candidates[bestCandidateIndex] ? 0 : 1)
                    .ThenByDescending(candidate => candidate.PreviousIterationNodes)
                    .ToArray();

                var alpha = -SearchEngine.Infinity;
                var bestScore = -SearchEngine.Infinity;
                foreach (var candidate in orderedCandidates)
                {
                    var rootMove = board.MakeMove(candidate.Move);
                    var previousNodeCount = candidate.Search.Stats.TotalNodesSearched;
                    int score;
                    List<ExtendedMove> pv;
                    try
                    {
                        var isFinalIteration = iterationDepth == maximumDepth;
                        var child = !isFinalIteration && _usePvs && alpha > -SearchEngine.Infinity
                            ? candidate.Search.RunFixedDepth(-alpha - 1, -alpha,
                                iterationDepth - 1, candidate.Pv)
                            : candidate.Search.RunFixedDepth(-SearchEngine.Infinity, SearchEngine.Infinity,
                                iterationDepth - 1, candidate.Pv);
                        score = -child.Item1;
                        pv = new List<ExtendedMove>(child.Item2);

                        if (!isFinalIteration && _usePvs && alpha > -SearchEngine.Infinity && score > alpha)
                        {
                            candidate.Search.Stats.PvsResearches++;
                            child = candidate.Search.RunFixedDepth(
                                -SearchEngine.Infinity, -alpha, iterationDepth - 1, candidate.Pv);
                            score = -child.Item1;
                            pv = new List<ExtendedMove>(child.Item2);
                        }
                    }
                    finally
                    {
                        board.UnmakeMove(rootMove);
                    }

                    rootMove.Value = score;
                    candidate.RootMove = rootMove;
                    candidate.Score = score;
                    candidate.Pv = pv;
                    candidate.PreviousIterationNodes =
                        candidate.Search.Stats.TotalNodesSearched - previousNodeCount;

                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestCandidateIndex = Array.IndexOf(candidates, candidate);
                    }

                    if (score > alpha)
                        alpha = score;
                }

                Stats.SearchIterations++;
                Stats.BestValue = candidates[bestCandidateIndex].Score;
                Stats.PV = [candidates[bestCandidateIndex].RootMove, .. candidates[bestCandidateIndex].Pv];
            }

            foreach (var candidate in candidates)
            {
                AccumulateStats(candidate.Search.Stats);
                var pv = string.Join(", ", candidate.Pv.Select(move => move.ToString()));
                OnPrintResults?.Invoke(candidate.RootMove.ToString(), candidate.Score, pv);
            }

            var bestMove = candidates[bestCandidateIndex].RootMove;
            bestMove.Value = candidates[bestCandidateIndex].Score;
            return bestMove;
        }

        private void AccumulateStats(SearchStats stats)
        {
            Stats.NodesSearched += stats.NodesSearched;
            Stats.QuiescenceNodesSearched += stats.QuiescenceNodesSearched;
            Stats.MovesGenerated += stats.MovesGenerated;
            Stats.BetaCutoffs += stats.BetaCutoffs;
            Stats.FirstMoveBetaCutoffs += stats.FirstMoveBetaCutoffs;
            Stats.TranspositionTableProbes += stats.TranspositionTableProbes;
            Stats.TranspositionTableHits += stats.TranspositionTableHits;
            Stats.TranspositionTableCutoffs += stats.TranspositionTableCutoffs;
            Stats.PvsResearches += stats.PvsResearches;
        }

        private sealed class RootCandidate
        {
            public Move Move { get; }
            public ExtendedMove RootMove { get; set; }
            public int Score { get; set; }
            public long PreviousIterationNodes { get; set; }
            public List<ExtendedMove> Pv { get; set; } = [];
            public SearchEngine Search { get; }
            public SearchHeuristics Heuristics { get; } = new SearchHeuristics();

            public RootCandidate(Move move, Board board, int depth, bool usePvs)
            {
                Move = move;
                Search = new SearchEngine(board, depth, Heuristics, usePvs);
            }
        }
    }
}
