using Queene.Core.Consts;
using Queene.Core.Models;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Queene.Core.Engine.Search
{
    /// <summary>
    /// Searches the root moves in parallel, one depth after another. The best move of the previous depth
    /// is searched first and alone, the others only have to show whether they are at least as good.
    /// </summary>
    public class ParallelSearch(IQueeneGame game)
    {
        private readonly IQueeneGame _game = game;

        /// <param name="move">Root move</param>
        /// <param name="score">Score of the move, or a value it can not exceed</param>
        /// <param name="pv">Moves expected after the root move, empty for an upper bound</param>
        /// <param name="isUpperBound">The move is worse than the best one and its exact score is not known</param>
        public delegate void PrintResults(string move, long score, string pv, bool isUpperBound);

        /// <summary>
        /// Raised for every root move of the last searched depth
        /// </summary>
        public event PrintResults OnPrintResults;

        /// <summary>
        /// Positions searched by the last run, one for every move made
        /// </summary>
        public long NodesSearched { get; private set; }

        private readonly record struct RootResult(ExtendedMove Move, int Score, bool IsExact, Move[] Line);

        /// <param name="depth">Number of half moves to search, at least one. Fewer are searched when a mate is found.</param>
        /// <param name="useTranspositionTable">Share results of searched positions between threads and depths</param>
        /// <param name="cancellation">Stops the search, the best move of the deepest finished depth is returned</param>
        /// <param name="useAllThreads">Keep the threads which have no root move busy, so the depth is reached sooner.
        /// Needs the table. The result may differ from run to run.</param>
        /// <returns>Best move, null when there is no legal move or no depth was finished</returns>
        public ExtendedMove? RunInParallel(int depth, bool useTranspositionTable = true, CancellationToken cancellation = default,
            bool useAllThreads = false)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(depth, 1);

            var moves = _game.GenerateMoves();

            NodesSearched = 0;

            if (moves.Length == 0)
                return null;

            //cloned one by one, as reading the position of the game is not thread safe
            var boards = Enumerable.Range(0, Math.Min(Environment.ProcessorCount, moves.Length))
                .Select(_ => _game.CloneBoard())
                .ToArray();
            var table = useTranspositionTable ? new TranspositionTable() : null;

            //disposed, so stopped, when this method is left
            using var helpers = useAllThreads && table != null ? new SearchHelpers(_game, table, depth) : null;

            var scores = new int[moves.Length];
            MoveOrdering.ScoreMoves(boards[0].BoardContext, moves, scores);

            for (int i = 0; i < moves.Length; i++)
                MoveOrdering.PickBest(moves, scores, i);

            //principal variation after every root move, found by the previous depth
            var lines = new Move[moves.Length][];
            ExtendedMove? finished = null;

            for (int current = 1; ; current++)
            {
                RootResult[] results;

                try
                {
                    results = SearchRootMoves(boards, moves, lines, current, table, isLast: current == depth, cancellation);
                }
                catch (OperationCanceledException)
                {
                    return finished;
                }

                var best = results.Max(x => x.Score);

                //the sort is stable: moves with the best score go first, the others keep their order
                var ordered = Enumerable.Range(0, moves.Length)
                    .OrderBy(i => results[i].IsExact && results[i].Score == best ? 0 : 1)
                    .ToArray();

                var bestMove = results[ordered[0]].Move;
                bestMove.Value = best;
                finished = bestMove;

                if (current == depth)
                    return finished;

                if (IsMateDecided(best, current))
                {
                    //the deeper search which would have reported them is not going to run
                    for (int i = 0; i < moves.Length; i++)
                        Report(moves[i], results[i]);

                    return finished;
                }

                moves = ordered.Select(i => moves[i]).ToArray();
                lines = ordered.Select(i => results[i].Line).ToArray();
            }
        }

        private RootResult[] SearchRootMoves(Board[] boards, Move[] moves, Move[][] lines, int depth, TranspositionTable table, bool isLast,
            CancellationToken cancellation)
        {
            var results = new RootResult[moves.Length];
            var alpha = -SearchEngine.Infinity;
            long nodes = 0;

            void Search(Board board, int index, int window)
            {
                var extMove = board.MakeMove(moves[index]);
                var engine = new SearchEngine(board, depth - 1, table, lines[index], cancellation: cancellation);
                var isFirst = window == -SearchEngine.Infinity;
                //moves after the first one are searched with a null window at first, as in the principal variation search
                var score = -engine.Run(isFirst ? -SearchEngine.Infinity : -window - 1, -window, depth - 1);

                //the move is not worse than the best one, so its score is needed
                if (!isFirst && score > window)
                    score = -engine.Run(-SearchEngine.Infinity, -window, depth - 1);

                var line = engine.PrincipalVariation.ToArray();
                board.UnmakeMove(extMove);

                //below the window the search only proves that the move is not better than that
                var isExact = isFirst || score > window;

                results[index] = new RootResult(extMove, score, isExact, line);
                Interlocked.Add(ref nodes, engine.Stats.NodesSearched);

                int seen;
                while (score > (seen = Volatile.Read(ref alpha)))
                    Interlocked.CompareExchange(ref alpha, score, seen);

                if (isLast)
                    Report(moves[index], results[index]);
            }

            cancellation.ThrowIfCancellationRequested();
            Search(boards[0], 0, -SearchEngine.Infinity);

            //taken one at a time, so they are searched in the given order
            var next = 0;

            Parallel.For(0, boards.Length, new ParallelOptions { MaxDegreeOfParallelism = boards.Length, CancellationToken = cancellation }, worker =>
            {
                for (int i; (i = Interlocked.Increment(ref next)) < moves.Length;)
                    //one below the best score, so moves equal to the best one get an exact score too
                    Search(boards[worker], i, Volatile.Read(ref alpha) - 1);
            });

            NodesSearched += nodes;

            return results;
        }

        //a mate which the searched depth fully covers, for either side: searching deeper can not change the result
        private static bool IsMateDecided(int score, int depth) =>
            Math.Abs(score) >= SearchEngine.MateThreshold && SearchEngine.Infinity - Math.Abs(score) < depth;

        private void Report(Move move, RootResult result) => OnPrintResults?.Invoke(
            move.ToString(), result.Score, result.IsExact ? Format(result.Line) : "", !result.IsExact);

        private static string Format(Move[] line) => string.Join(", ", line.Select(m =>
            BoardConsts.SQUARES_NAMES[m.GetFromSquare()] + BoardConsts.SQUARES_NAMES[m.GetToSquare()]));

    }
}
