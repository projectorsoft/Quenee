using FluentAssertions;
using Queene.Core.Engine.Search;
using Queene.Core.Tests.MoveGenerating;
using System.Linq;
using Xunit;

namespace Queene.Core.Tests.Engine
{
    public class InternalIterativeDeepeningTests : TestsBase
    {
        [Theory(DisplayName = "Should change the order of moves only, not the result")]
        [InlineData("r1bqkbnr/pppp1ppp/2n5/4p3/2B1P3/5N2/PPPP1PPP/RNBQK2R b KQkq - 3 3", 4)]
        [InlineData("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1", 3)]
        [InlineData("8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1", 5)]
        [InlineData("7k/8/8/8/8/8/R7/1R4K1 w - - 0 1", 5)]
        public void ShouldNotChangeResult(string fen, int depth)
        {
            var without = Search(fen, depth, int.MaxValue);
            //as often as possible
            var with = Search(fen, depth, 2);

            with.Run(-SearchEngine.Infinity, SearchEngine.Infinity, depth)
                .Should().Be(without.Run(-SearchEngine.Infinity, SearchEngine.Infinity, depth));

            with.Stats.NodesSearched.Should().NotBe(without.Stats.NodesSearched, "the shallower searches are counted too");

            var board = CreateBoard(fen);

            foreach (var move in with.PrincipalVariation.ToArray())
            {
                board.GenerateMoves().Should().Contain(move);
                board.MakeMove(move);
            }
        }

        //without null moves, as their cut offs may change the result
        private SearchEngine Search(string fen, int depth, int minDepth) =>
            new(CreateBoard(fen), depth, useNullMove: false, internalDeepeningMinDepth: minDepth);

        private Board CreateBoard(string fen)
        {
            var board = new Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame(fen);

            return board;
        }
    }
}
