using FluentAssertions;
using Queene.Core.Engine.Search;
using Queene.Core.Tests.MoveGenerating;
using Xunit;

namespace Queene.Core.Tests.Engine
{
    public class NullMovePruningTests : TestsBase
    {
        private const string Start = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
        private const string Italian = "r1bqkbnr/pppp1ppp/2n5/4p3/2B1P3/5N2/PPPP1PPP/RNBQK2R b KQkq - 3 3";
        private const string Kiwipete = "r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1";

        [Theory(DisplayName = "Should pass the turn and take it back")]
        [InlineData(Start, "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR b KQkq - 0 1")]
        [InlineData("4k3/8/8/3pP3/8/8/8/4K3 w - d6 0 1", "4k3/8/8/3pP3/8/8/8/4K3 b - - 0 1")]
        public void ShouldMakeNullMove(string fen, string expected)
        {
            var board = CreateBoard(fen);
            var hash = board.BoardContext.Hash;

            var state = board.MakeNullMove();
            board.GetFen().Should().Be(expected);
            board.BoardContext.Hash.Should().Be(_zorbistHash.CreateHash(board.BoardContext));

            board.UnmakeNullMove(state);
            board.GetFen().Should().Be(fen);
            board.BoardContext.Hash.Should().Be(hash);
        }

        [Theory(DisplayName = "Should not prune when the side to move has only king and pawns")]
        [InlineData("8/8/8/4k3/8/4K3/4P3/8 w - - 0 1", 7)]
        [InlineData("8/5p2/4k3/8/8/2K5/2P5/8 w - - 0 1", 7)]
        public void ShouldNotPrunePawnEndings(string fen, int depth)
        {
            var with = Search(fen, depth, useNullMove: true);
            var without = Search(fen, depth, useNullMove: false);

            with.Should().Be(without);
        }

        [Theory(DisplayName = "Should search fewer positions and find the same score")]
        [InlineData(Italian, 5)]
        [InlineData(Kiwipete, 5)]
        public void ShouldSearchFewerPositions(string fen, int depth)
        {
            //null moves are tried in null window searches only
            var expected = Search(fen, depth, useNullMove: false);

            var result = Search(fen, depth, useNullMove: true);

            result.Score.Should().Be(expected.Score);
            result.Nodes.Should().BeLessThan(expected.Nodes);
        }

        [Theory(DisplayName = "Should still find a mate")]
        [InlineData("7k/8/8/8/8/8/R7/1R4K1 w - - 0 1", 5, 3)]
        [InlineData("6k1/5ppp/8/8/8/8/8/R5K1 w - - 0 1", 5, 1)]
        public void ShouldFindMate(string fen, int depth, int plies)
        {
            Search(fen, depth, useNullMove: true).Score.Should().Be(SearchEngine.Infinity - plies);
        }

        private (int Score, long Nodes) Search(string fen, int depth, bool useNullMove)
        {
            var search = new SearchEngine(CreateBoard(fen), depth, useNullMove: useNullMove, useReductions: false);
            var score = search.Run(-SearchEngine.Infinity, SearchEngine.Infinity, depth);

            return (score, search.Stats.NodesSearched);
        }

        private Board CreateBoard(string fen)
        {
            var board = new Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame(fen);

            return board;
        }
    }
}
