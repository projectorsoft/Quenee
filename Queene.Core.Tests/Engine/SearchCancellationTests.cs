using FluentAssertions;
using Queene.Core.Converters;
using Queene.Core.Engine.Search;
using Queene.Core.Magics;
using Queene.Core.MovesGenerating.Hashing;
using System;
using System.Diagnostics;
using System.Threading;
using Xunit;

namespace Queene.Core.Tests.Engine
{
    public class SearchCancellationTests
    {
        private static Game CreateGame(string fen)
        {
            var game = new Game(new BitBoardContextConverter(new BoardStateToFenConverter()),
                new MagicsBinaryPersisterService(), new ZorbistHash());
            game.SetupPosition(fen);

            return game;
        }

        [Theory(DisplayName = "Should stop the search and return the move of the last finished depth")]
        [InlineData("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1")]
        [InlineData("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1")]
        [InlineData("4k3/8/8/8/8/8/4P3/4K3 w - - 0 1")]
        public void ShouldStop(string fen)
        {
            var game = CreateGame(fen);
            using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(500));
            var time = Stopwatch.StartNew();

            var move = new ParallelSearch(game).RunInParallel(SearchEngine.MaxDepth, cancellation: cancellation.Token);

            time.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(5));
            move.Should().NotBeNull();
            game.GenerateMoves().Should().Contain(move.Value.Move);
            game.GetFen().Should().Be(fen);
        }

        [Fact(DisplayName = "Should return no move when stopped before the first depth")]
        public void ShouldReturnNothingWhenCancelled()
        {
            var game = CreateGame("4k3/8/8/8/8/8/4P3/4K3 w - - 0 1");

            new ParallelSearch(game).RunInParallel(4, cancellation: new CancellationToken(true)).Should().BeNull();
        }
    }
}
