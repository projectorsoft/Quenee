using Queene.Core;
using Queene.Core.Engine.Search;
using Queene.Core.Models;
using System.Threading;
using System.Threading.Tasks;

namespace Queene.Gui.Session
{
    /// <returns>Move of the computer in the position, null when it has none</returns>
    public delegate Task<Move?> FindMove(string fen, int depth, CancellationToken cancellation);

    public static class Computer
    {
        /// <param name="game">Used by the search only, not the one which is shown</param>
        public static FindMove Search(IQueeneGame game) => (fen, depth, cancellation) => Task.Run(() =>
        {
            game.SetupPosition(fen);


            var found = new ParallelSearch(game).RunInParallel(depth, cancellation: cancellation, useAllThreads: true);

            return found?.Move;
        }, cancellation);
    }
}
