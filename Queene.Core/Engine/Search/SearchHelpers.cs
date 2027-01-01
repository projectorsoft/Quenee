using Queene.Core.Models;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Queene.Core.Engine.Search
{
    /// <summary>
    /// Threads which search the position of the game along with the main search and leave their results
    /// in the shared table, see https://www.chessprogramming.org/Lazy_SMP
    /// </summary>
    internal sealed class SearchHelpers : IDisposable
    {
        private readonly CancellationTokenSource _stop = new();
        private readonly Task[] _threads;

        public SearchHelpers(IQueeneGame game, TranspositionTable table, int maxDepth)
        {
            //cloned here, as reading the position of the game is not thread safe. One thread is left to the main search.
            var boards = Enumerable.Range(0, Environment.ProcessorCount - 1).Select(_ => game.CloneBoard()).ToArray();

            _threads = boards
                .Select((board, i) => Task.Factory.StartNew(() => Search(board, table, i, maxDepth),
                    CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default))
                .ToArray();
        }

        private void Search(Board board, TranspositionTable table, int helper, int maxDepth)
        {
            try
            {
                //not all of them at the same depth, so they do not repeat each other. Going deeper than the main search
                //would only take time and memory from it.
                for (var depth = 1 + helper % 4; depth <= maxDepth && !_stop.IsCancellationRequested; depth++)
                    new SearchEngine(board, depth, table, cancellation: _stop.Token)
                        .Run(-SearchEngine.Infinity, SearchEngine.Infinity, depth);
            }
            catch (OperationCanceledException)
            {
                //the board is left in the middle of the search, it is not used again
            }
        }

        public void Dispose()
        {
            _stop.Cancel();
            Task.WaitAll(_threads);
            _stop.Dispose();
        }
    }
}
