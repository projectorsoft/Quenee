using Queene.Core.Models;
using Queene.Core.MovesGenerating.Hashing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Queene.Core.Engine.PerftCounter
{
    public class ParallelPerft(IQueeneGame game)
    {
        private readonly IQueeneGame _game = game;

        public delegate void PrintResults(string move, ulong count);

        /// <summary>
        /// Raised once per root move, from the thread which finished it
        /// </summary>
        public event PrintResults OnPrintResults;

        /// <param name="depth">Number of plies to count</param>
        /// <param name="maxParallelOperations">Number of workers, one per processor when not positive</param>
        /// <param name="useTranspositionTable">Faster for higher depths, see Perft</param>
        public ulong RunInParallel(int depth, int maxParallelOperations, bool useTranspositionTable = false)
        {
            var moves = _game.GenerateMoves();

            if (moves == null || moves.Length == 0)
                return 0UL;

            var workers = maxParallelOperations > 0 ? maxParallelOperations : Environment.ProcessorCount;

            //cloned one by one, as reading the position of the game is not thread safe
            var boards = Enumerable.Range(0, workers).Select(_ => _game.CloneBoard()).ToArray();

            var rootNodes = new long[moves.Length];
            var remainingItems = new int[moves.Length];
            var items = SplitWork(boards[0], moves, depth, remainingItems);
            var table = useTranspositionTable ? new PerftTranspositionTable() : null;

            //root moves without any reply have no work items
            for (int i = 0; i < moves.Length; i++)
                if (remainingItems[i] == 0)
                    OnPrintResults?.Invoke(moves[i].ToString(), 0);

            var nextItem = -1;

            Parallel.For(0, workers, new ParallelOptions { MaxDegreeOfParallelism = workers }, worker =>
            {
                var board = boards[worker];
                var perft = new Perft(board, table);

                //items differ a lot in size, so they are taken one at a time
                for (int i; (i = Interlocked.Increment(ref nextItem)) < items.Count;)
                {
                    var (root, reply) = items[i];
                    var nodes = CountNodes(board, perft, moves[root], reply, depth);

                    Interlocked.Add(ref rootNodes[root], (long)nodes);

                    if (Interlocked.Decrement(ref remainingItems[root]) == 0)
                        OnPrintResults?.Invoke(moves[root].ToString(), (ulong)Interlocked.Read(ref rootNodes[root]));
                }
            });

            return (ulong)rootNodes.Sum();
        }

        /// <summary>
        /// One item per position two plies down, or per root move when the depth is too small for that
        /// </summary>
        private static List<(int Root, Move? Reply)> SplitWork(Board board, Move[] moves, int depth, int[] itemsPerRoot)
        {
            var items = new List<(int, Move?)>();

            for (int root = 0; root < moves.Length; root++)
            {
                if (depth < 3)
                {
                    items.Add((root, null));
                    itemsPerRoot[root] = 1;
                    continue;
                }

                var extMove = board.MakeMove(moves[root]);
                var replies = board.GenerateMoves();
                board.UnmakeMove(extMove);

                foreach (var reply in replies)
                    items.Add((root, reply));

                itemsPerRoot[root] = replies.Length;
            }

            return items;
        }

        private static ulong CountNodes(Board board, Perft perft, Move move, Move? reply, int depth)
        {
            if (depth <= 1)
                return 1;

            var extMove = board.MakeMove(move);
            ulong nodes;

            if (reply is Move second)
            {
                var extReply = board.MakeMove(second);
                nodes = perft.Run(depth - 2);
                board.UnmakeMove(extReply);
            }
            else
                nodes = perft.Run(depth - 1);

            board.UnmakeMove(extMove);

            return nodes;
        }
    }
}
