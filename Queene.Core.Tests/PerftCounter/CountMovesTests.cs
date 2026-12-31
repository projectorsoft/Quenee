using FluentAssertions;
using Queene.Core.Enums;
using Queene.Core.Tests.MoveGenerating;
using Queene.Core.Tests.PerftCounter.TestData;
using Xunit;

namespace Queene.Core.Tests.PerftCounter
{
    public class CountMovesTests : TestsBase
    {
        [Theory(DisplayName = "Should count the same number of moves as are generated")]
        [ClassData(typeof(PerftTestData))]
        public void ShouldCountGeneratedMoves(string fen, int ply, ulong expectedResult)
        {
            var board = new Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame(fen);

            AssertCounts(board, depth: 2);

            //counting must not change what is generated afterwards
            board.CountMoves();
            board.GenerateMoves().Should().OnlyHaveUniqueItems().And.NotContain(move => !move.IsValidMove());
        }

        private static void AssertCounts(Board board, int depth)
        {
            var captures = board.GenerateMoves(MoveGenerationTypeEnum.OnlyCaptures);
            board.CountMoves(MoveGenerationTypeEnum.OnlyCaptures).Should().Be(captures.Length, board.GetFen());

            var moves = board.GenerateMoves();
            board.CountMoves().Should().Be(moves.Length, board.GetFen());

            if (depth == 0)
                return;

            foreach (var move in moves)
            {
                var extMove = board.MakeMove(move);
                AssertCounts(board, depth - 1);
                board.UnmakeMove(extMove);
            }
        }
    }
}
