using FluentAssertions;
using Queene.Core.Engine.Search.Evaluation;
using Queene.Core.Tests.MoveGenerating;
using Xunit;

namespace Queene.Core.Tests.Engine
{
    public class EvaluationTests : TestsBase
    {
        [Theory(DisplayName = "Should add piece value and square bonus")]
        [InlineData("4k3/8/8/8/8/8/4P3/4K3", 80)]   //pawn e2
        [InlineData("4k3/8/8/8/4P3/8/8/4K3", 120)]  //pawn e4
        [InlineData("4k3/8/8/8/8/8/8/N3K3", 270)]   //knight a1
        [InlineData("4k3/8/8/8/3N4/8/8/4K3", 340)]  //knight d4
        [InlineData("4k3/8/8/8/2B5/8/8/4K3", 340)]  //bishop c4
        [InlineData("4k3/8/8/8/8/8/8/3RK3", 505)]   //rook d1
        [InlineData("4k3/R7/8/8/8/8/8/4K3", 505)]   //rook a7
        [InlineData("4k3/8/8/8/Q7/8/8/4K3", 900)]   //queen a4
        [InlineData("4k3/8/8/8/7Q/8/8/4K3", 895)]   //queen h4, the table is not symmetric
        public void ShouldScorePiece(string pieces, int expected)
        {
            Evaluate(pieces + " w - - 0 1").Should().Be(expected);
        }

        [Theory(DisplayName = "Should score from the point of view of the side to move")]
        [InlineData("4k3/8/8/8/4P3/8/8/4K3 w - - 0 1", 120)]
        [InlineData("4k3/8/8/8/4P3/8/8/4K3 b - - 0 1", -120)]
        [InlineData("4k3/8/8/4p3/8/8/8/4K3 b - - 0 1", 120)] //mirrored position
        [InlineData("4k3/8/8/8/7q/8/8/4K3 b - - 0 1", 895)] //h4 is a5 mirrored, the queen table is not symmetric
        public void ShouldScoreForSideToMove(string fen, int expected)
        {
            Evaluate(fen).Should().Be(expected);
        }

        [Theory(DisplayName = "Should be equal in symmetric positions")]
        [InlineData("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1")]
        [InlineData("r3k2r/pppqbppp/2n2n2/3pp3/3PP3/2N2N2/PPPQBPPP/R3K2R b KQkq - 0 1")]
        public void ShouldBeEqual(string fen)
        {
            Evaluate(fen).Should().Be(0);
        }

        [Theory(DisplayName = "Should use end game king table only in end games")]
        [InlineData("4k3/8/8/8/4K3/8/8/8", true, 70)]           //no queens, king in the centre
        [InlineData("r2qk3/8/8/8/8/8/8/R2Q2K1", false, 30)]     //queen and rook
        [InlineData("3qk1n1/8/8/8/8/8/8/3Q2K1", true, -280)]    //queen and one minor piece
        [InlineData("1n1qk1n1/8/8/8/8/8/8/3Q2K1", false, -530)] //queen and two minor pieces
        [InlineData("3qk3/8/8/8/8/8/8/Q2Q2K1", false, 910)]     //two queens
        [InlineData("r3k2r/8/8/8/8/8/8/R3K2R", true, 0)]        //rooks only
        public void ShouldDetectEndGame(string pieces, bool isEndGame, int expected)
        {
            var board = CreateBoard(pieces + " w - - 0 1");

            Evaluation.IsEndGame(board.BoardContext).Should().Be(isEndGame);
            Evaluation.MaterialAndSquares(board.BoardContext, isEndGame).Should().Be(expected);
        }

        private int Evaluate(string fen)
        {
            var context = CreateBoard(fen).BoardContext;
            var score = Evaluation.MaterialAndSquares(context, Evaluation.IsEndGame(context));

            return score * Evaluation.SideToMoveMultiplier[context.Player.Current];
        }

        private Board CreateBoard(string fen)
        {
            var board = new Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame(fen);

            return board;
        }
    }
}
