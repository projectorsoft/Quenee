using FluentAssertions;
using Queene.Core.Enums;
using Queene.Core.Exceptions;
using Queene.Core.Fen;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Queene.Core.Tests.Fen
{
    public class FenHelperTests
    {
        private const string Pieces = "2b1kb2/1r2p1rp/2p3pn/P2PP3/2PB4/N5P1/p4PBP/R1N1K2R";
        private const string Kings = "4k3/8/8/8/8/8/8/4K3";

        #region Pieces

        [Fact(DisplayName = "Should place all pieces of the start position")]
        public void ShouldPlaceAllPiecesOfTheStartPosition()
        {
            var state = FenHelper.CreateBoardState(FenHelper.FEN_INITIAL_START_POSITION);

            AssertPieces(state.WhitePieces,
                pawns: "a2 b2 c2 d2 e2 f2 g2 h2", knights: "b1 g1", bishops: "c1 f1", rooks: "a1 h1", queens: "d1", kings: "e1");
            AssertPieces(state.BlackPieces,
                pawns: "a7 b7 c7 d7 e7 f7 g7 h7", knights: "b8 g8", bishops: "c8 f8", rooks: "a8 h8", queens: "d8", kings: "e8");
        }

        [Fact(DisplayName = "Should place pieces of an irregular position")]
        public void ShouldPlacePiecesOfAnIrregularPosition()
        {
            var state = FenHelper.CreateBoardState(Pieces + " b KQ -");

            AssertPieces(state.WhitePieces,
                pawns: "a5 d5 e5 c4 g3 f2 h2", knights: "a3 c1", bishops: "d4 g2", rooks: "a1 h1", queens: "", kings: "e1");
            AssertPieces(state.BlackPieces,
                pawns: "e7 h7 c6 g6 a2", knights: "h6", bishops: "c8 f8", rooks: "b7 g7", queens: "", kings: "e8");
        }

        [Theory(DisplayName = "Should map corner squares to bit indexes")]
        [InlineData("k7/8/8/8/8/8/8/7K", 63, 0)] //a8, h1
        [InlineData("7k/8/8/8/8/8/8/K7", 56, 7)] //h8, a1
        public void ShouldMapCornerSquares(string pieces, byte blackKing, byte whiteKing)
        {
            var state = FenHelper.CreateBoardState(pieces + " w - -");

            state.BlackPieces[PieceTypeEnum.King].Should().Equal(blackKing);
            state.WhitePieces[PieceTypeEnum.King].Should().Equal(whiteKing);
        }

        #endregion

        #region Sections

        [Theory(DisplayName = "Should read the side to move")]
        [InlineData("w", PlayerEnum.White)]
        [InlineData("b", PlayerEnum.Black)]
        [InlineData("W", PlayerEnum.White)]
        [InlineData("B", PlayerEnum.Black)]
        public void ShouldReadTheSideToMove(string section, PlayerEnum expected)
        {
            FenHelper.CreateBoardState($"{Kings} {section} - -").TurnToMove.Should().Be(expected);
        }

        [Theory(DisplayName = "Should read castling rights")]
        [InlineData("-", CastleTypeEnum.None, CastleTypeEnum.None)]
        [InlineData("K", CastleTypeEnum.CastleKingSide, CastleTypeEnum.None)]
        [InlineData("Q", CastleTypeEnum.CastleQueenSide, CastleTypeEnum.None)]
        [InlineData("k", CastleTypeEnum.None, CastleTypeEnum.CastleKingSide)]
        [InlineData("q", CastleTypeEnum.None, CastleTypeEnum.CastleQueenSide)]
        [InlineData("KQ", CastleTypeEnum.Both, CastleTypeEnum.None)]
        [InlineData("kq", CastleTypeEnum.None, CastleTypeEnum.Both)]
        [InlineData("Kk", CastleTypeEnum.CastleKingSide, CastleTypeEnum.CastleKingSide)]
        [InlineData("Kq", CastleTypeEnum.CastleKingSide, CastleTypeEnum.CastleQueenSide)]
        [InlineData("Qk", CastleTypeEnum.CastleQueenSide, CastleTypeEnum.CastleKingSide)]
        [InlineData("Qq", CastleTypeEnum.CastleQueenSide, CastleTypeEnum.CastleQueenSide)]
        [InlineData("KQk", CastleTypeEnum.Both, CastleTypeEnum.CastleKingSide)]
        [InlineData("KQq", CastleTypeEnum.Both, CastleTypeEnum.CastleQueenSide)]
        [InlineData("Kkq", CastleTypeEnum.CastleKingSide, CastleTypeEnum.Both)]
        [InlineData("Qkq", CastleTypeEnum.CastleQueenSide, CastleTypeEnum.Both)]
        [InlineData("KQkq", CastleTypeEnum.Both, CastleTypeEnum.Both)]
        [InlineData("qkQK", CastleTypeEnum.Both, CastleTypeEnum.Both)] //order does not matter
        public void ShouldReadCastlingRights(string section, CastleTypeEnum white, CastleTypeEnum black)
        {
            var state = FenHelper.CreateBoardState($"r3k2r/8/8/8/8/8/8/R3K2R w {section} -");

            state.WhiteCastlingRights.Should().Be(white);
            state.BlackCastlingRights.Should().Be(black);
        }

        [Theory(DisplayName = "Should read the en passant square")]
        [InlineData(Kings + " w - -", null)]
        [InlineData(Kings + " b - -", null)]
        [InlineData("4k3/8/8/p7/8/8/8/4K3 w - a6", "a6")]
        [InlineData("4k3/8/8/7p/8/8/8/4K3 w - h6", "h6")]
        [InlineData("4k3/8/8/4p3/8/8/8/4K3 W - E6", "E6")]
        [InlineData("4k3/8/8/8/P7/8/8/4K3 b - a3", "a3")]
        [InlineData("4k3/8/8/8/7P/8/8/4K3 b - h3", "h3")]
        [InlineData("4k3/8/8/8/4P3/8/8/4K3 B - E3", "E3")]
        public void ShouldReadTheEnPassantSquare(string fen, string expected)
        {
            FenHelper.CreateBoardState(fen).EnPassant.Should().Be(expected);
        }

        [Theory(DisplayName = "Should read move numbers")]
        [InlineData("0 1", 0, 1)]
        [InlineData("12 34", 12, 34)]
        [InlineData("255 255", 255, 255)]
        public void ShouldReadMoveNumbers(string sections, byte halfMove, byte fullMove)
        {
            var state = FenHelper.CreateBoardState($"{Kings} w - - {sections}");

            state.HalfMoveNumber.Should().Be(halfMove);
            state.FullMoveNumber.Should().Be(fullMove);
        }

        [Fact(DisplayName = "Should ignore sections after the full move number")]
        public void ShouldIgnoreExtraSections()
        {
            FenHelper.CreateBoardState($"{Kings} w - - 3 4 extra").FullMoveNumber.Should().Be(4);
        }

        [Theory(DisplayName = "Should write the same fen which was read")]
        [InlineData(FenHelper.FEN_INITIAL_START_POSITION)]
        [InlineData(Pieces + " b KQ - 0 1")]
        [InlineData(Kings + " w - - 12 34")]
        [InlineData("r3k2r/8/8/8/4P3/8/8/R3K2R b Kq e3 0 5")]
        public void ShouldWriteTheSameFenWhichWasRead(string fen)
        {
            FenHelper.CreateBoardState(fen).ToString().Should().Be(fen);
        }

        #endregion

        #region Missing sections and whitespace

        [Theory(DisplayName = "Should use default values for missing sections")]
        [InlineData("", PlayerEnum.White, CastleTypeEnum.None, null, 0, 1)]
        [InlineData(" b", PlayerEnum.Black, CastleTypeEnum.None, null, 0, 1)]
        [InlineData(" b KQ", PlayerEnum.Black, CastleTypeEnum.Both, null, 0, 1)]
        [InlineData(" b KQ -", PlayerEnum.Black, CastleTypeEnum.Both, null, 0, 1)]
        [InlineData(" b KQ c3", PlayerEnum.Black, CastleTypeEnum.Both, "c3", 0, 1)]
        [InlineData(" b KQ - 7", PlayerEnum.Black, CastleTypeEnum.Both, null, 7, 1)]
        [InlineData(" b KQ - 7 30", PlayerEnum.Black, CastleTypeEnum.Both, null, 7, 30)]
        public void ShouldUseDefaultValuesForMissingSections(string sections, PlayerEnum player, CastleTypeEnum whiteCastling,
            string enPassant, byte halfMove, byte fullMove)
        {
            var state = FenHelper.CreateBoardState(Pieces + sections);

            state.TurnToMove.Should().Be(player);
            state.WhiteCastlingRights.Should().Be(whiteCastling);
            state.BlackCastlingRights.Should().Be(CastleTypeEnum.None);
            state.EnPassant.Should().Be(enPassant);
            state.HalfMoveNumber.Should().Be(halfMove);
            state.FullMoveNumber.Should().Be(fullMove);
        }

        [Theory(DisplayName = "Should ignore additional spaces")]
        [InlineData("   " + Kings + " b - - 2 3")]
        [InlineData(Kings + " b - - 2 3   ")]
        [InlineData(Kings + "    b   -  -    2     3")]
        public void ShouldIgnoreAdditionalSpaces(string fen)
        {
            var state = FenHelper.CreateBoardState(fen);

            state.TurnToMove.Should().Be(PlayerEnum.Black);
            state.HalfMoveNumber.Should().Be(2);
            state.FullMoveNumber.Should().Be(3);
        }

        #endregion

        #region Invalid input

        [Theory(DisplayName = "Should reject empty fen")]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void ShouldRejectEmptyFen(string fen)
        {
            ShouldThrow(fen, "Invalid Fen string");
        }

        [Theory(DisplayName = "Should reject invalid pieces section")]
        [InlineData("4k3/8/8/8/8/8/4K3")] //7 ranks
        [InlineData("4k3/8/8/8/8/8/8/8/4K3")] //9 ranks
        [InlineData("4k3/8/8/8/8/8/7/4K3")] //rank too short
        [InlineData("4k3/8/8/8/8/8/9/4K3")] //rank too long
        [InlineData("4k3/8/8/8/8/8/ppppppppp/4K3")] //too many pieces in a rank
        [InlineData("4k3/8/8/8/8/8/7x/4K3")] //unknown piece
        [InlineData("4k3/8/8/8/8/8/8/8")] //no white king
        [InlineData("8/8/8/8/8/8/8/4K3")] //no black king
        [InlineData("4k3/8/8/8/8/8/8/3KK3")] //two white kings
        [InlineData("3kk3/8/8/8/8/8/8/4K3")] //two black kings
        public void ShouldRejectInvalidPiecesSection(string pieces)
        {
            ShouldThrow(pieces + " w - -", FenHelperValidator.InvalidPiecesSection);
        }

        [Theory(DisplayName = "Should reject invalid side to move")]
        [InlineData("x")]
        [InlineData("wb")]
        [InlineData("white")]
        [InlineData("-")]
        public void ShouldRejectInvalidSideToMove(string section)
        {
            ShouldThrow($"{Kings} {section} - -", FenHelperValidator.InvalidPlayerSection);
        }

        [Theory(DisplayName = "Should reject invalid castling section")]
        [InlineData("KQkqK")] //too long
        [InlineData("K-")]
        [InlineData("--")]
        [InlineData("XY")]
        [InlineData("KX")]
        [InlineData("x")]
        [InlineData("KK")] //a right can be listed only once
        [InlineData("KQkk")]
        public void ShouldRejectInvalidCastlingSection(string section)
        {
            ShouldThrow($"{Kings} w {section} -", FenHelperValidator.InvalidCastlingSection);
        }

        [Theory(DisplayName = "Should reject invalid en passant section")]
        [InlineData("e")]
        [InlineData("i3")]
        [InlineData("e9")]
        [InlineData("e33")]
        [InlineData("e1")] //only the third and the sixth rank are possible
        [InlineData("e2")]
        [InlineData("e4")]
        [InlineData("e5")]
        [InlineData("e7")]
        [InlineData("e8")]
        public void ShouldRejectInvalidEnPassantSection(string section)
        {
            ShouldThrow($"{Kings} w - {section}", FenHelperValidator.InvalidEnpassantSection);
            ShouldThrow($"{Kings} b - {section}", FenHelperValidator.InvalidEnpassantSection);
        }

        [Theory(DisplayName = "Should reject en passant rank of the side to move")]
        [InlineData("w", "a3")]
        [InlineData("W", "e3")]
        [InlineData("b", "a6")]
        [InlineData("B", "e6")]
        public void ShouldRejectEnPassantRankOfTheSideToMove(string player, string section)
        {
            ShouldThrow($"{Kings} {player} - {section}", FenHelperValidator.InvalidEnpassantSection);
        }

        [Theory(DisplayName = "Should reject en passant square without a pawn which could have just moved two squares")]
        [InlineData(Kings + " w - e6")] //no pawn
        [InlineData(Kings + " b - e3")]
        [InlineData("4k3/8/8/4P3/8/8/8/4K3 w - e6")] //pawn of the side to move
        [InlineData("4k3/8/8/8/4p3/8/8/4K3 b - e3")]
        [InlineData("4k3/8/8/4n3/8/8/8/4K3 w - e6")] //not a pawn
        [InlineData("4k3/8/8/3p1p2/8/8/8/4K3 w - e6")] //pawns on the neighbouring files
        [InlineData("4k3/8/4p3/8/8/8/8/4K3 w - e6")] //pawn moved only one square
        [InlineData("4k3/8/4n3/4p3/8/8/8/4K3 w - e6")] //en passant square is occupied
        [InlineData("4k3/4n3/8/4p3/8/8/8/4K3 w - e6")] //initial square of the pawn is occupied
        [InlineData("4k3/8/8/8/4P3/4N3/8/4K3 b - e3")]
        [InlineData("4k3/8/8/8/4P3/8/4N3/4K3 b - e3")]
        public void ShouldRejectEnPassantWithoutDoubleMovedPawn(string fen)
        {
            ShouldThrow(fen, FenHelperValidator.InvalidEnpassantSection);
        }

        [Theory(DisplayName = "Should reject invalid move numbers")]
        [InlineData("abc 1")]
        [InlineData("-1 1")]
        [InlineData("256 1")]
        [InlineData("0 abc")]
        [InlineData("0 -1")]
        [InlineData("0 256")]
        public void ShouldRejectInvalidMoveNumbers(string sections)
        {
            var act = () => FenHelper.CreateBoardState($"{Kings} w - - {sections}");

            act.Should().Throw<FenValidationException>().WithMessage("*is not valid number");
        }

        #endregion

        private static void ShouldThrow(string fen, string message)
        {
            Action act = () => FenHelper.CreateBoardState(fen);

            act.Should().Throw<FenValidationException>().WithMessage(message);
        }

        private static void AssertPieces(Dictionary<PieceTypeEnum, List<byte>> pieces,
            string pawns, string knights, string bishops, string rooks, string queens, string kings)
        {
            var expected = new Dictionary<PieceTypeEnum, string>
            {
                [PieceTypeEnum.Pawn] = pawns,
                [PieceTypeEnum.Knight] = knights,
                [PieceTypeEnum.Bishop] = bishops,
                [PieceTypeEnum.Rook] = rooks,
                [PieceTypeEnum.Queen] = queens,
                [PieceTypeEnum.King] = kings
            };

            foreach (var (pieceType, squares) in expected)
            {
                //h1 is 0, a1 is 7, a8 is 63
                var indexes = squares.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                    .Select(s => (byte)((s[1] - '1') * 8 + ('h' - s[0])));

                pieces[pieceType].Should().BeEquivalentTo(indexes, "{0} squares should match", pieceType);
            }
        }
    }
}
