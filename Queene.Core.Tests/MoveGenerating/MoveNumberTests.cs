using FluentAssertions;
using Queene.Core.Consts;
using Queene.Core.Models;
using System.Linq;
using Xunit;

namespace Queene.Core.Tests.MoveGenerating
{
    public class MoveNumberTests : TestsBase
    {
        [Theory(DisplayName = "Should keep move numbers of the loaded position")]
        [InlineData("4k3/8/8/8/8/8/4P3/4K3 w - - 7 30", "7 30")]
        [InlineData("4k3/8/8/8/8/8/4P3/4K3 b - -", "0 1")]
        public void ShouldKeepMoveNumbersOfTheLoadedPosition(string fen, string expected)
        {
            var board = new Board(_bitBoardContextConverter, _zorbistHash);

            board.NewGame(fen);

            board.GetFen().Should().EndWith(" " + expected);
        }

        [Theory(DisplayName = "Should update move numbers on make and restore them on unmake")]
        //quiet move counts, full move number grows only after black
        [InlineData("4k1n1/8/8/8/8/8/4P3/4K1N1 w - - 7 30", "G1F3", "8 30")]
        [InlineData("4k1n1/8/8/8/8/8/4P3/4K1N1 b - - 7 30", "G8F6", "8 31")]
        //pawn move and capture reset the half move number
        [InlineData("4k1n1/8/8/8/8/8/4P3/4K1N1 w - - 7 30", "E2E4", "0 30")]
        [InlineData("4k3/8/8/8/8/5n2/4P3/2K3N1 b - - 7 30", "F3G1", "0 31")]
        public void ShouldUpdateMoveNumbers(string fen, string moveName, string expected)
        {
            var board = new Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame(fen);
            var before = board.GetFen();
            var move = board.GenerateMoves().Single(m =>
                BoardConsts.SQUARES_NAMES[m.GetFromSquare()] + BoardConsts.SQUARES_NAMES[m.GetToSquare()] == moveName);

            var extMove = board.MakeMove(move);

            board.GetFen().Should().EndWith(" " + expected);

            board.UnmakeMove(extMove);

            board.GetFen().Should().Be(before);
        }
    }
}
