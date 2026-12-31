using FluentAssertions;
using Queene.Core.Engine.Search;
using Queene.Core.Tests.MoveGenerating;
using System.Linq;
using Xunit;

namespace Queene.Core.Tests.Engine
{
    public class StaticExchangeEvaluationTests : TestsBase
    {
        [Theory(DisplayName = "Should evaluate the exchange started by the move")]
        //both examples of https://www.chessprogramming.org/SEE_-_The_Swap_Algorithm
        [InlineData("1k1r4/1pp4p/p7/4p3/8/P5P1/1PP4P/2K1R3 w - - 0 1", "E1-E5", 100)]
        [InlineData("1k1r3q/1ppn3p/p4b2/4p3/8/P2N2P1/1PP1R1BP/2K1Q3 w - - 0 1", "D3-E5", -220)]
        //pawn defended by a pawn
        [InlineData("4k3/8/3p4/4p3/8/8/4Q3/4K3 w - - 0 1", "E2-E5", -800)]
        [InlineData("4k3/8/3p4/4p3/3P4/8/8/4K3 w - - 0 1", "D4-E5", 0)]
        //the second rook stands behind the first one
        [InlineData("4r1k1/8/8/4p3/8/8/4R3/4R1K1 w - - 0 1", "E2-E5", 100)]
        [InlineData("4r1k1/4r3/8/4p3/8/8/4R3/4R1K1 w - - 0 1", "E2-E5", -400)]
        //the queen stands behind the bishop
        [InlineData("4k3/8/5n2/3p4/8/1B6/Q7/4K3 w - - 0 1", "B3-D5", 90)]
        //the king takes back only when the square is not defended any more
        [InlineData("8/8/4k3/3p4/8/8/8/3RK3 w - - 0 1", "D1-D5", -400)]
        [InlineData("8/8/4k3/3p4/8/8/3R4/3RK3 w - - 0 1", "D2-D5", 100)]
        //quiet move to an attacked square
        [InlineData("4k3/8/3p4/8/8/5N2/8/4K3 w - - 0 1", "F3-E5", -320)]
        [InlineData("4k3/8/8/8/8/5N2/8/4K3 w - - 0 1", "F3-E5", 0)]
        //en passant, the second one is taken back
        [InlineData("4k3/8/8/3pP3/8/8/8/4K3 w - d6 0 1", "E5-D6", 100)]
        [InlineData("4k3/2p5/8/3pP3/8/8/8/4K3 w - d6 0 1", "E5-D6", 0)]
        //black to move
        [InlineData("4k3/8/8/4p3/3P4/8/8/3QK3 b - - 0 1", "E5-D4", 0)]
        public void ShouldEvaluateExchange(string fen, string move, int expected)
        {
            var board = CreateBoard(fen);

            StaticExchangeEvaluation.Evaluate(board.BoardContext, board.GenerateMoves().First(m => m.ToString() == move))
                .Should().Be(expected);
        }

        [Theory(DisplayName = "Should count promotions")]
        [InlineData("4k3/P7/8/8/8/8/8/4K3 w - - 0 1", "A7-A8", 800)]
        [InlineData("r3k3/1P6/8/8/8/8/8/4K3 w - - 0 1", "B7-A8", 1300)] //takes the rook and promotes
        [InlineData("1r2k3/P7/8/8/8/8/8/4K3 w - - 0 1", "A7-A8", -100)] //the rook takes the new queen
        public void ShouldCountPromotions(string fen, string move, int expected)
        {
            var board = CreateBoard(fen);
            var promotion = board.GenerateMoves()
                .First(m => m.ToString().StartsWith(move) && m.IsPromotionMove() && m.GetPromotionPieceType() == Enums.PieceTypeEnum.Queen);

            StaticExchangeEvaluation.Evaluate(board.BoardContext, promotion).Should().Be(expected);
        }

        private Board CreateBoard(string fen)
        {
            var board = new Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame(fen);

            return board;
        }
    }
}
