using FluentAssertions;
using Queene.Core.Engine.Search.Evaluation;
using Queene.Core.Enums;
using Queene.Core.Models;
using Queene.Core.Tests.MoveGenerating;
using Xunit;

namespace Queene.Core.Tests.Engine
{
    public class PassedPawnEvaluationTests : TestsBase
    {
        [Theory(DisplayName = "Should penalize blockaded passed pawns")]
        [InlineData("4k3/8/8/3P4/8/8/8/4K3 w - - 0 1", 0)]
        [InlineData("4k3/8/3n4/3P4/8/8/8/4K3 w - - 0 1", -12)]
        [InlineData("4k3/8/3N4/3P4/8/8/8/4K3 w - - 0 1", 0)]     //own piece
        [InlineData("4k3/8/8/8/3p4/3B4/8/4K3 w - - 0 1", 12)]    //blockaded black pawn
        public void ShouldEvaluateBlockade(string fen, int expected) =>
            Evaluate(fen, isEndGame: false).Should().Be(expected);

        [Theory(DisplayName = "Should prefer the own king close to a passed pawn in end games")]
        [InlineData("4k3/8/8/8/3P4/8/8/N3K3 w - - 0 1", -2)]
        [InlineData("7k/8/8/3K4/3P4/8/8/N7 w - - 0 1", 8)]
        [InlineData("8/8/8/3k4/3P4/8/8/N3K3 w - - 0 1", -25)]    //the king blockades it too
        [InlineData("n3k3/8/8/3p4/8/8/8/4K3 b - - 0 1", 2)]
        public void ShouldEvaluateKingDistance(string fen, int expected) =>
            Evaluate(fen, isEndGame: true).Should().Be(expected);

        [Theory(DisplayName = "Should find passed pawns which the king can not catch")]
        [InlineData("8/8/8/P7/8/8/7k/K7 w - - 0 1", 470)]
        [InlineData("8/3k4/8/P7/8/8/8/K7 w - - 0 1", -8)]        //inside of the square
        [InlineData("8/4k3/8/P7/8/8/8/K7 w - - 0 1", 466)]       //one square outside of it
        [InlineData("8/4k3/8/P7/8/8/8/K7 b - - 0 1", -4)]        //the king moves first
        [InlineData("8/8/8/8/8/8/P6k/K7 w - - 0 1", 450)]        //double move
        [InlineData("K7/8/8/P7/8/8/7k/8 w - - 0 1", 12)]         //own king in the way
        [InlineData("8/8/8/P7/8/8/7k/K6n w - - 0 1", 0)]         //a knight can still help
        [InlineData("k7/7K/8/8/p7/8/8/8 b - - 0 1", -470)]
        public void ShouldApplyRuleOfSquare(string fen, int expected) =>
            Evaluate(fen, isEndGame: true).Should().Be(expected);

        private int Evaluate(string fen, bool isEndGame)
        {
            var board = new Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame(fen);
            var context = board.BoardContext;
            var pawns = PawnStructure.Evaluate(
                context.Pieces[Queene.Core.MovesGenerating.BoardContext.Index(Player.White, PieceTypeEnum.Pawn)],
                context.Pieces[Queene.Core.MovesGenerating.BoardContext.Index(Player.Black, PieceTypeEnum.Pawn)]);

            return PassedPawnEvaluation.Evaluate(context, pawns.Passed, isEndGame);
        }
    }
}
