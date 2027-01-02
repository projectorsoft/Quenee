using FluentAssertions;
using Queene.Core.Converters;
using Queene.Core.Engine.Search;
using Queene.Core.Magics;
using Queene.Core.MovesGenerating.Hashing;
using System;
using System.Diagnostics;
using Xunit;

namespace Queene.Core.Tests.Engine
{
    public class MateStopTests
    {
        [Theory(DisplayName = "Should stop before the asked depth when the mate is certain")]
        [InlineData("7r/8/pR6/7k/2PP1nb1/2P1p1P1/P6q/5K2 w - - 2 39", -(SearchEngine.Infinity - 3))]   //gets mated
        [InlineData("6k1/5ppp/8/8/8/8/8/R3K3 w - - 0 1", SearchEngine.Infinity)]                       //mates
        public void ShouldStopOnMate(string fen, int expected)
        {
            var game = new Game(new BitBoardContextConverter(new BoardStateToFenConverter()),
                new MagicsBinaryPersisterService(), new ZorbistHash());
            game.SetupPosition(fen);
            var search = new ParallelSearch(game);
            var reported = 0;
            search.OnPrintResults += (_, _, _, _) => reported++;
            var time = Stopwatch.StartNew();

            var best = search.RunInParallel(15, useAllThreads: true);

            time.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(5));
            best.Value.Value.Should().Be(expected);
            //every root move, as for the full depth
            reported.Should().Be(game.GenerateMoves().Length);
        }
    }
}
