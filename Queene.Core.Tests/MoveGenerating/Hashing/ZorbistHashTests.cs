using FluentAssertions;
using Queene.Core.Enums;
using Queene.Core.Fen;
using Queene.Core.Models;
using Queene.Core.MovesGenerating.Pieces;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Queene.Core.Tests.MoveGenerating.Hashing
{
    public class ZorbistHashTests : TestsBase
    {
        [Fact]
        public void ShouldInitializeZorbistHashes()
        {
            //Arrange
            //Act

            //Assert
            for (PlayerEnum player = PlayerEnum.Black; player <= PlayerEnum.White; player++)
                for (PieceTypeEnum piece = PieceTypeEnum.Knight; piece <= PieceTypeEnum.King; piece++)
                {
                    for (int square = 0; square < 64; square++)
                        _zorbistHash.Pieces[(byte)player][(byte)piece][square].Should().BeGreaterThan(0);
                }

            for (PlayerEnum player = PlayerEnum.Black; player <= PlayerEnum.White; player++)
            {
                for (int i = 0; i < 8; i++)
                    _zorbistHash.EnPassante[(byte)player][i].Should().BeGreaterThan(0);
            }

            for (PlayerEnum player = PlayerEnum.Black; player <= PlayerEnum.White; player++)
                _zorbistHash.Player[(byte)player].Should().BeGreaterThan(0);

            for (PlayerEnum player = PlayerEnum.Black; player <= PlayerEnum.White; player++)
            {
                _zorbistHash.KingSideCastle[(byte)player].Should().BeGreaterThan(0);
                _zorbistHash.QueenSideCastle[(byte)player].Should().BeGreaterThan(0);
            }
        }

        [Fact]
        public void ShouldCreateHashBasedOnBitBoard()
        {
            //Arrange
            var board = new Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame(FenHelper.FEN_INITIAL_START_POSITION);

            //Act
            //Assert
            board.BoardContext.Hash.Should().BeGreaterThan(0);
        }

        [Fact]
        public void ShouldNotAllowCastlingWithOtherRookAfterRookWasCaptured()
        {
            // Arrange: white rook from h1 is captured on its square, then the a1 rook goes to h1
            var board = new Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame("4k2r/8/8/8/8/8/8/R3K2R b KQk - 0 1");
            var hash = board.BoardContext.Hash;
            var madeMoves = new Stack<ExtendedMove>();

            // Act
            foreach (var moveName in new[] { "H8-H1", "E1-E2", "H1-H8", "A1-H1", "H8-G8", "E2-E1", "G8-F8" })
                madeMoves.Push(board.MakeMove(board.GenerateMoves().First(m => m.ToString() == moveName)));

            // Assert
            board.GenerateMoves().Should().NotContain(m => m.IsCastleMove());
            board.BoardContext.CanCastleKingSide(Player.White).Should().BeFalse();

            while (madeMoves.Count > 0)
                board.UnmakeMove(madeMoves.Pop());

            board.BoardContext.CanCastleKingSide(Player.White).Should().BeTrue();
            board.BoardContext.Hash.Should().Be(hash);
        }

        [Theory]
        //castling, en passant, promotions
        [InlineData("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", 4)]
        [InlineData("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1", 3)]
        [InlineData("r3k2r/Pppp1ppp/1b3nbN/nP6/BBP1P3/q4N2/Pp1P2PP/R2Q1RK1 w kq - 0 1", 3)]
        [InlineData("8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1", 4)]
        [InlineData("8/8/1k6/2b5/2pP4/8/5K2/8 b - d3 0 1", 4)]
        public void ShouldKeepHashEqualToCreatedHashAfterEveryMove(string fen, int depth)
        {
            // Arrange
            var board = new Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame(fen);

            // Act & Assert
            AssertHashInTree(board, depth);
        }

        [Theory]
        [InlineData("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1", 3)]
        [InlineData("r3k2r/1b4bq/8/8/8/8/7B/R3K2R w KQkq - 0 1", 2)]
        public void ShouldHashBeTheSameAsForPositionLoadedFromFen(string fen, int depth)
        {
            // Arrange
            var board = new Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame(fen);
            var loadedBoard = new Board(_bitBoardContextConverter, _zorbistHash);

            // Act & Assert
            AssertHashMatchesFenInTree(board, loadedBoard, depth);
        }

        private static void AssertHashMatchesFenInTree(Board board, Board loadedBoard, int depth)
        {
            if (depth == 0)
                return;

            foreach (var move in board.GenerateMoves())
            {
                var extMove = board.MakeMove(move);
                var newFen = board.GetFen();
                loadedBoard.NewGame(newFen);

                if (board.BoardContext.Hash != loadedBoard.BoardContext.Hash)
                    Assert.Fail($"Hash differs after {move} leading to {newFen}");

                AssertHashMatchesFenInTree(board, loadedBoard, depth - 1);
                board.UnmakeMove(extMove);
            }
        }

        private void AssertHashInTree(Board board, int depth)
        {
            if (depth == 0)
                return;

            foreach (var move in board.GenerateMoves())
            {
                var hash = board.BoardContext.Hash;
                var extMove = board.MakeMove(move);

                //message is built only on failure, FEN conversion is too slow to do for every node
                if (board.BoardContext.Hash != _zorbistHash.CreateHash(board.BoardContext))
                    Assert.Fail($"Hash differs after {move} leading to {board.GetFen()}");

                AssertHashInTree(board, depth - 1);
                board.UnmakeMove(extMove);

                if (board.BoardContext.Hash != hash)
                    Assert.Fail($"Hash not restored after unmaking {move} in {board.GetFen()}");
            }
        }

        [Theory]
        [InlineData("r3k2r/Pppp1p1p/1b3nbN/nP6/BBP1P1pP/q4N2/Pp1P2P1/R2Q1RK1 w kq - 0 1", 1, 0)]
        [InlineData("r3k2r/pppppppp/nbq5/8/8/5QBN/PPPPPPPP/R3K2R w KQkq - 0 1", 3, 2)]
        public void ShouldHashBeTheSameAfterUnmakeStandardKingMove(string fen, byte square, byte toSquare)
        {
            // Arrange
            var boardState = FenHelper.CreateBoardState(fen);
            _bitBoard.SetupBoard(boardState);
            var hash = _bitBoard.Context.Hash;

            var piece = new King(_bitBoard.Context, _movesList, _zorbistHash);

            // Act
            piece.GenerateMoves(MoveGenerationTypeEnum.All);
            var move = _movesList.Get().First(m => m.GetFromSquare() == square && m.GetToSquare() == toSquare);
            var extMove = new ExtendedMove(move, _bitBoard.Context);

            _bitBoard.MakeMove(ref extMove);
            _bitBoard.UnmakeMove(ref extMove);

            // Assert
            _bitBoard.Context.Hash.Should().Be(hash);
        }

        [Theory]
        [InlineData("r3k2r/pppppppp/nbq5/8/8/5QBN/PPPPPPPP/R3K2R w KQkq - 0 1", 3, 1)]
        [InlineData("r3k2r/pppppppp/nbq5/8/8/5QBN/PPPPPPPP/R3K2R w KQkq - 0 1", 3, 5)]
        [InlineData("r3k2r/pppppppp/nbq5/8/8/5QBN/PPPPPPPP/R3K2R b KQkq - 0 1", 59, 57)]
        [InlineData("r3k2r/pppppppp/nbq5/8/8/5QBN/PPPPPPPP/R3K2R b KQkq - 0 1", 59, 61)]
        public void ShouldHashBeTheSameAfterUnmakeCastleMove(string fen, byte square, byte toSquare)
        {
            // Arrange
            var boardState = FenHelper.CreateBoardState(fen);
            _bitBoard.SetupBoard(boardState);
            var hash = _bitBoard.Context.Hash;

            var piece = new King(_bitBoard.Context, _movesList, _zorbistHash);

            // Act
            piece.GenerateMoves(MoveGenerationTypeEnum.All);
            var move = _movesList.Get().First(m => m.GetFromSquare() == square && m.GetToSquare() == toSquare);
            var extMove = new ExtendedMove(move, _bitBoard.Context);

            _bitBoard.MakeMove(ref extMove);
            _bitBoard.UnmakeMove(ref extMove);

            // Assert
            _bitBoard.Context.Hash.Should().Be(hash);
        }

        [Theory]
        [InlineData("rnbqkbnr/p1pppppp/8/8/Pp6/8/1PPPPPPP/RNBQKBNR b KQkq a3 0 1", 30, 23)]
        [InlineData("rnbqkbnr/p1pppppp/8/Pp6/8/8/1PPPPPPP/RNBQKBNR w KQkq b6 0 1", 39, 46)]
        public void ShouldHashBeTheSameAfterUnmakeEnPassanteMove(string fen, byte square, byte toSquare)
        {
            // Arrange
            var boardState = FenHelper.CreateBoardState(fen);
            _bitBoard.SetupBoard(boardState);
            var hash = _bitBoard.Context.Hash;

            var piece = new Pawn(_bitBoard.Context, _movesList, _zorbistHash);

            // Act
            piece.GenerateMoves(MoveGenerationTypeEnum.All);
            var move = _movesList.Get().First(m => m.GetFromSquare() == square && m.GetToSquare() == toSquare);
            var extMove = new ExtendedMove(move, _bitBoard.Context);

            _bitBoard.MakeMove(ref extMove);
            _bitBoard.UnmakeMove(ref extMove);

            // Assert
            _bitBoard.Context.Hash.Should().Be(hash);
        }

        [Theory]
        //[InlineData("4kr1q/6P1/8/8/8/8/6p1/3K1N1B w - - 0 1", 49, 57)]
        //[InlineData("4kr1q/6P1/8/8/8/8/6p1/3K1N1B w - - 0 1", 49, 56)]
        //[InlineData("4kr1q/6P1/8/8/8/8/6p1/3K1N1B w - - 0 1", 49, 58)]
        //[InlineData("4kr1q/6P1/8/8/8/8/6p1/3K1N1B b - - 0 1", 9, 1)]
        //[InlineData("4kr1q/6P1/8/8/8/8/6p1/3K1N1B b - - 0 1", 9, 0)]
        [InlineData("4kr1q/6P1/8/8/8/8/6p1/3K1N1B b - - 0 1", 9, 2)]
        public void ShouldHashBeTheSameAfterUnmakePromotionMove(string fen, byte square, byte toSquare)
        {
            // Arrange
            var boardState = FenHelper.CreateBoardState(fen);
            _bitBoard.SetupBoard(boardState);
            var hash = _bitBoard.Context.Hash;

            var piece = new Pawn(_bitBoard.Context, _movesList, _zorbistHash);

            // Act
            piece.GenerateMoves(MoveGenerationTypeEnum.All);
            var move = _movesList.Get().First(m => m.GetFromSquare() == square && m.GetToSquare() == toSquare);
            var extMove = new ExtendedMove(move, _bitBoard.Context);

            _bitBoard.MakeMove(ref extMove);
            _bitBoard.UnmakeMove(ref extMove);

            // Assert
            _bitBoard.Context.Hash.Should().Be(hash);
        }
    }
}
