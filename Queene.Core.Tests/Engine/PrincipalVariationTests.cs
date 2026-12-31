using FluentAssertions;
using Queene.Core.Engine.Search;
using Queene.Core.Enums;
using Queene.Core.Models;
using Queene.Core.Tests.MoveGenerating;
using System.Linq;
using Xunit;

namespace Queene.Core.Tests.Engine
{
    public class PrincipalVariationTests : TestsBase
    {
        [Fact(DisplayName = "Should put the move in front of the line of the next ply")]
        public void ShouldCollectLines()
        {
            var table = new PrincipalVariationTable();
            var first = new Move(1, 2, MoveTypeEnum.Move);
            var second = new Move(3, 4, MoveTypeEnum.Move);
            var third = new Move(5, 6, MoveTypeEnum.Move);

            table.Update(2, third);
            table.Update(1, second);
            table.Update(0, first);
            table.Line(0).ToArray().Should().Equal(first, second, third);

            table.Clear(1);
            table.Update(0, third);
            table.Line(0).ToArray().Should().Equal(third);
        }

        [Fact(DisplayName = "Should ignore plies which do not fit in the table")]
        public void ShouldIgnoreTooDeepPlies()
        {
            var table = new PrincipalVariationTable();
            var move = new Move(1, 2, MoveTypeEnum.Move);

            table.Clear(PrincipalVariationTable.MaxPly);
            table.Update(PrincipalVariationTable.MaxPly, move);
            table.Update(PrincipalVariationTable.MaxPly - 1, move);

            table.Line(PrincipalVariationTable.MaxPly - 1).ToArray().Should().Equal(move);
        }

        [Theory(DisplayName = "Should return legal moves which lead to the score of the search")]
        [InlineData("4k3/8/8/3q3r/4P3/2N5/8/3QK3 w - - 0 1", 3)]
        [InlineData("4k3/8/2p5/3p4/2B1N3/8/8/3RK3 w - - 0 1", 3)]
        [InlineData("8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1", 4)]
        [InlineData("7k/8/8/8/8/8/R7/1R4K1 w - - 0 1", 4)]
        [InlineData("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", 3)]
        public void ShouldReturnTheLine(string fen, int depth)
        {
            var search = new SearchEngine(CreateBoard(fen), depth);
            var score = search.Run(-SearchEngine.Infinity, SearchEngine.Infinity, depth);
            var line = search.PrincipalVariation.ToArray();
            var board = CreateBoard(fen);

            line.Should().NotBeEmpty();

            foreach (var move in line)
            {
                board.GenerateMoves().Should().Contain(move);
                board.MakeMove(move);
            }

            var end = new QuiescenceSearch(board).Run(-SearchEngine.Infinity, SearchEngine.Infinity, line.Length);
            (line.Length % 2 == 0 ? end : -end).Should().Be(score);
        }

        [Theory(DisplayName = "Should find the same score when the previous line is searched first")]
        [InlineData("r1bqkbnr/pppp1ppp/2n5/4p3/2B1P3/5N2/PPPP1PPP/RNBQK2R b KQkq - 3 3", 3)]
        [InlineData("8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1", 4)]
        public void ShouldNotChangeScoreWithPreviousLine(string fen, int depth)
        {
            var shallow = new SearchEngine(CreateBoard(fen), depth - 1);
            shallow.Run(-SearchEngine.Infinity, SearchEngine.Infinity, depth - 1);
            var expected = new SearchEngine(CreateBoard(fen), depth).Run(-SearchEngine.Infinity, SearchEngine.Infinity, depth);

            var search = new SearchEngine(CreateBoard(fen), depth, previousPv: shallow.PrincipalVariation.ToArray());

            search.Run(-SearchEngine.Infinity, SearchEngine.Infinity, depth).Should().Be(expected);
        }

        [Theory(DisplayName = "Should find the same score with narrow windows around it")]
        [InlineData("r1bqkbnr/pppp1ppp/2n5/4p3/2B1P3/5N2/PPPP1PPP/RNBQK2R b KQkq - 3 3", 3)]
        [InlineData("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1", 3)]
        [InlineData("8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1", 5)]
        [InlineData("7k/8/8/8/8/8/R7/1R4K1 w - - 0 1", 4)]
        public void ShouldAgreeWithNarrowWindows(string fen, int depth)
        {
            //without reductions, as they make the result depend on the window a little
            int Search(int alpha, int beta) => new SearchEngine(CreateBoard(fen), depth, useReductions: false).Run(alpha, beta, depth);
            var score = Search(-SearchEngine.Infinity, SearchEngine.Infinity);

            Search(score - 1, score + 1).Should().Be(score);
            Search(score, score + 1).Should().Be(score);
            Search(score - 1, score).Should().Be(score);
        }

        private Board CreateBoard(string fen)
        {
            var board = new Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame(fen);

            return board;
        }
    }
}
