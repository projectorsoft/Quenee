using FluentAssertions;
using Queene.Core.Engine.Search;
using Queene.Core.Tests.MoveGenerating;
using Xunit;

namespace Queene.Core.Tests.Engine
{
    public class LateMoveReductionsTests : TestsBase
    {
        [Theory(DisplayName = "Should know whether the side to move is in check")]
        [InlineData("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", false)]
        [InlineData("4k3/8/8/8/8/8/8/4RK2 b - - 0 1", true)] //rook
        [InlineData("4k3/8/8/8/8/8/4p3/4R1K1 b - - 0 1", false)] //the rook is blocked
        [InlineData("4k3/8/3N4/8/8/8/8/4K3 b - - 0 1", true)] //knight
        [InlineData("4k3/3P4/8/8/8/8/8/4K3 b - - 0 1", true)] //pawn
        [InlineData("4k3/8/8/1B6/8/8/8/4K3 b - - 0 1", true)] //bishop
        [InlineData("4k3/8/8/8/8/8/3q4/4K3 w - - 0 1", true)] //queen
        public void ShouldDetectCheck(string fen, bool expected)
        {
            var board = CreateBoard(fen);

            board.IsInCheck().Should().Be(expected);
            board.GetFen().Should().Be(fen);
        }

        [Theory(DisplayName = "Should search fewer positions")]
        [InlineData("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", 5)]
        [InlineData("r1bqkbnr/pppp1ppp/2n5/4p3/2B1P3/5N2/PPPP1PPP/RNBQK2R b KQkq - 3 3", 5)]
        public void ShouldSearchFewerPositions(string fen, int depth)
        {
            Search(fen, depth, useReductions: true).Nodes
                .Should().BeLessThan(Search(fen, depth, useReductions: false).Nodes);
        }

        [Theory(DisplayName = "Should still find mates and win material")]
        [InlineData("7k/8/8/8/8/8/R7/1R4K1 w - - 0 1", 5, SearchEngine.Infinity - 3)]
        [InlineData("6k1/5ppp/8/8/8/8/8/R5K1 w - - 0 1", 5, SearchEngine.Infinity - 1)]
        //the knight forks king and queen, black is a queen against a knight before that
        [InlineData("q3k3/8/8/3N4/8/8/8/4K3 w - - 0 1", 5, 200)]
        public void ShouldFindTactics(string fen, int depth, int atLeast)
        {
            Search(fen, depth, useReductions: true).Score.Should().BeGreaterOrEqualTo(atLeast);
        }

        private (int Score, long Nodes) Search(string fen, int depth, bool useReductions)
        {
            var search = new SearchEngine(CreateBoard(fen), depth, useReductions: useReductions);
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
