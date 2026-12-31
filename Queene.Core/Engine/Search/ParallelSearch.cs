using Queene.Core.Models;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Queene.Core.Engine.Search
{
    public class ParallelSearch(IQueeneGame game)
    {
        private readonly IQueeneGame _game = game;

        public delegate void PrintResults(string move, long count, string pv);
        public event PrintResults OnPrintResults;

        /// <summary>
        /// Positions searched by the last run, one for every move made
        /// </summary>
        public long NodesSearched { get; private set; }


        /// <param name="depth">Number of half moves to search, at least one</param>
        /// <returns>Best move, null when there is no legal move</returns>
        public ExtendedMove? RunInParallel(int depth, bool useTranspositionTable = true)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(depth, 1);

            var moves = _game.GenerateMoves();

            NodesSearched = 0;

            if (moves.Length == 0)
                return null;


            long count = 0;
            var fen = _game.GetFen();

            ExtendedMove[] extMoves = new ExtendedMove[moves.Length];

            //shared by all root moves
            var table = useTranspositionTable ? new TranspositionTable() : null;

            var result = Parallel.ForEach(moves, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, (move, state, index) =>
            {
                var board = _game.CloneBoard();
                var extMove = board.MakeMove(move);

                var search = new SearchEngine(board, depth - 1, table);
                var (score, pv) = search.Run(-SearchEngine.Infinity, SearchEngine.Infinity, depth - 1);

                extMove.Value = -score;
                extMoves[index] = extMove;
                //search.Stats.BestMoves[depth] = extMove;

                Interlocked.Add(ref count, search.Stats.NodesSearched);

                //OnPrintResults?.Invoke(move.ToString(), score, search.Stats.ToString());
                OnPrintResults?.Invoke(move.ToString(), extMove.Value, string.Concat(pv.Select(m => $"{m.ToString()}, ")).TrimEnd(','));
            });

            NodesSearched = count;

            return extMoves.MaxBy(x => x.Value);
        }
    }
}
