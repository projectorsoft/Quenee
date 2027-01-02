using Queene.Core;
using Queene.Core.Engine.Search;
using Queene.Core.Models;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Queene.Gui.Session
{
    /// <param name="fen">Position which the moves lead from</param>
    /// <returns>Move of the computer after the moves, null when it has none</returns>
    public delegate Task<Move?> FindMove(string fen, IReadOnlyList<Move> moves, int depth, CancellationToken cancellation);

    public static class Computer
    {
        /// <param name="game">Used by the search only, not the one which is shown</param>
        public static FindMove Search(IQueeneGame game) => (fen, moves, depth, cancellation) => Task.Run(() =>
        {
            game.SetupPosition(fen);

            //the moves tell which positions would repeat
            foreach (var move in moves)
                game.MakeMove(move);


            var found = new ParallelSearch(game).RunInParallel(depth, cancellation: cancellation, useAllThreads: true);

            return found?.Move;
        }, cancellation);
    }
}
