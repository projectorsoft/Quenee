using FluentAssertions;
using Queene.Core.Enums;
using Queene.Core.Fen;
using Queene.Core.Models;
using Queene.Core.MovesGenerating.Pieces;
using Queene.Core.Tests.MoveGenerating.Pieces.TestData;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Queene.Core.Tests.MoveGenerating.Pieces
{
    public class BishopTests : PieceTestsBase
    {
        public BishopTests() : base()
        {
        }

        [Theory(DisplayName = "Should generate valid bishop moves when king is in check")]
        [ClassData(typeof(BishopMovesTestData))]
        public void ShouldGenerateValidBishopMovesWhenKingIsInCheck(string fen, List<Move> expectedMoves)
        {
            // Arrange
            var boardState = FenHelper.CreateBoardState(fen);

            _bitBoard.SetupBoard(boardState);

            var bishop = new Bishop(_bitBoard.Context, _movesList, _zorbistHash);

            // Act
            bishop.GenerateMoves(MoveGenerationTypeEnum.All);

            // Assert
            var moves = _movesList.Get().Select(m => new ExtendedMove(m, _bitBoard.Context)).Where(m => !m.Captured.HasValue).Select(m => m.Move);
            moves.Should().BeEquivalentTo(expectedMoves);
        }

        [Theory(DisplayName = "Should generate valid bishop captures when king is in check")]
        [ClassData(typeof(BishopCapturesTestData))]
        public void ShouldGenerateValidBishopCapturesWhenKingIsInCheck(string fen, List<Move> expectedMoves)
        {
            // Arrange
            var boardState = FenHelper.CreateBoardState(fen);

            _bitBoard.SetupBoard(boardState);

            var bishop = new Bishop(_bitBoard.Context, _movesList, _zorbistHash);

            // Act
            bishop.GenerateMoves(MoveGenerationTypeEnum.OnlyCaptures);

            // Assert
            var moves = _movesList.Get();
            moves.Should().BeEquivalentTo(expectedMoves);
        }

        [Theory(DisplayName = "Should generate valid bishop moves when bishop is pinned")]
        [ClassData(typeof(BishopMovesPinTestData))]
        public void ShouldGenerateValidBishopMovesWhenBishopIsPinned(string fen, List<Move> expectedMoves)
        {
            // Arrange
            var boardState = FenHelper.CreateBoardState(fen);

            _bitBoard.SetupBoard(boardState);

            var bishop = new Bishop(_bitBoard.Context, _movesList, _zorbistHash);

            // Act
            bishop.GenerateMoves(MoveGenerationTypeEnum.All);

            // Assert
            var moves = _movesList.Get().Select(m => new ExtendedMove(m, _bitBoard.Context)).Where(m => !m.Captured.HasValue).Select(m => m.Move);
            moves.Should().BeEquivalentTo(expectedMoves);
        }

        [Theory(DisplayName = "Should generate valid Bishop captures when Bishop is pinned")]
        [ClassData(typeof(BishopCapturesPinTestData))]
        public void ShouldGenerateValidBishopCapturesWhenBishopIsPinned(string fen, List<Move> expectedMoves)
        {
            // Arrange
            var boardState = FenHelper.CreateBoardState(fen);

            _bitBoard.SetupBoard(boardState);

            var bishop = new Bishop(_bitBoard.Context, _movesList, _zorbistHash);

            // Act
            bishop.GenerateMoves(MoveGenerationTypeEnum.OnlyCaptures);

            // Assert
            var moves = _movesList.Get();
            moves.Should().BeEquivalentTo(expectedMoves);
        }

        [Theory(DisplayName = "Should generate exactly the expected bishop moves")]
        [InlineData("4k3/8/8/8/8/2p5/8/2B1K3 w - - 0 1", "c1b2, c1a3, c1d2, c1e3, c1f4, c1g5, c1h6")]
        //pinned bishop can move along the pin and capture the pinner
        [InlineData("4k3/8/8/b7/8/8/3B4/4K3 w - - 0 1", "d2c3, d2b4, d2a5")]
        public void ShouldGenerateExactlyBishopMoves(string fen, string expected)
        {
            ShouldGenerate(PieceTypeEnum.Bishop, fen, expected);
        }

        [Theory(DisplayName = "Should generate the same bishop moves as the reference generator")]
        [MemberData(nameof(ReferencePositions))]
        public void ShouldMatchReferenceBishopMoves(string fen, int depth)
        {
            ShouldMatchReference(PieceTypeEnum.Bishop, fen, depth);
        }
    }
}
