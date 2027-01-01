using FluentAssertions;
using Queene.Core.Exceptions;
using Queene.Core.Fen;
using System;
using Xunit;

namespace Queene.Core.Tests.Fen
{
    /// <summary>
    /// Validator on its own. It expects at least four sections separated by single spaces,
    /// filling in missing sections is the job of FenHelper.
    /// </summary>
    public class FenHelperValidatorTests
    {
        private const string Kings = "4k3/8/8/8/8/8/8/4K3";

        [Theory(DisplayName = "Should accept valid fen")]
        [InlineData(FenHelper.FEN_INITIAL_START_POSITION)]
        [InlineData(Kings + " w - -")]
        [InlineData(Kings + " b - - 7")]
        [InlineData(Kings + " b - - 7 30")]
        [InlineData(Kings + " b - - 255 255")]
        [InlineData("  " + Kings + " w - - 0 1  ")]
        [InlineData("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1")]
        [InlineData("2b1kb2/1r2p1rp/2p3pn/P2PP3/2PB4/N5P1/p4PBP/R1N1K2R b KQ -")]
        [InlineData("rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq e3 0 1")]
        [InlineData("rnbqkbnr/pppp1ppp/8/4p3/8/8/PPPPPPPP/RNBQKBNR w KQkq e6 0 2")]
        public void ShouldAcceptValidFen(string fen)
        {
            Action act = () => FenHelperValidator.Validate(fen);

            act.Should().NotThrow();
        }

        [Theory(DisplayName = "Should reject empty fen")]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void ShouldRejectEmptyFen(string fen)
        {
            ShouldThrow(fen, FenHelperValidator.InvalidFen);
        }

        [Theory(DisplayName = "Should reject fen with less than four sections")]
        [InlineData(Kings)]
        [InlineData(Kings + " w")]
        [InlineData(Kings + " w -")]
        public void ShouldRejectTooFewSections(string fen)
        {
            ShouldThrow(fen, FenHelperValidator.InvalidFenFormat);
        }

        [Theory(DisplayName = "Should accept all pieces of both colours")]
        [InlineData("qrbnk3/pppppppp/8/8/8/8/PPPPPPPP/QRBNK3")]
        [InlineData("qqqqk3/pppp4/8/8/8/8/PPPP4/QQQQK3")]
        [InlineData("1k6/2p5/3P4/4n3/5N2/6b1/7B/K7")]
        public void ShouldAcceptPieces(string pieces)
        {
            Action act = () => FenHelperValidator.Validate(pieces + " w - -");

            act.Should().NotThrow();
        }

        [Theory(DisplayName = "Should reject wrong number of ranks")]
        [InlineData("4k3/4K3")]
        [InlineData("4k3/8/8/8/8/8/4K3")]
        [InlineData("4k3/8/8/8/8/8/8/8/4K3")]
        [InlineData("4k3/8/8/8/8/8/8/4K3/")]
        public void ShouldRejectWrongNumberOfRanks(string pieces)
        {
            ShouldThrow(pieces + " w - -", FenHelperValidator.InvalidPiecesSection);
        }

        [Theory(DisplayName = "Should reject rank which does not have eight squares")]
        [InlineData("3k3/8/8/8/8/8/8/4K3")]
        [InlineData("4k3/7/8/8/8/8/8/4K3")]
        [InlineData("4k3/8/9/8/8/8/8/4K3")]
        [InlineData("4k3/8/8/44p/8/8/8/4K3")]
        [InlineData("4k3/8/8/8/ppppppp/8/8/4K3")]
        [InlineData("4k3/8/8/8/8/ppppppppp/8/4K3")]
        [InlineData("4k3/8/8/8/8/8//4K3")]
        public void ShouldRejectWrongRankLength(string pieces)
        {
            ShouldThrow(pieces + " w - -", FenHelperValidator.InvalidPiecesSection);
        }

        [Theory(DisplayName = "Should reject unknown characters")]
        [InlineData("4k3/8/8/8/7x/8/8/4K3")]
        [InlineData("4k3/8/8/8/7-/8/8/4K3")]
        public void ShouldRejectUnknownCharacters(string pieces)
        {
            ShouldThrow(pieces + " w - -", FenHelperValidator.InvalidPiecesSection);
        }

        [Theory(DisplayName = "Should require exactly one king of each colour")]
        [InlineData("8/8/8/8/8/8/8/8")]
        [InlineData("4k3/8/8/8/8/8/8/8")]
        [InlineData("8/8/8/8/8/8/8/4K3")]
        [InlineData("4k3/8/8/8/8/8/8/3KK3")]
        [InlineData("3kk3/8/8/8/8/8/8/4K3")]
        public void ShouldRequireOneKingOfEachColour(string pieces)
        {
            ShouldThrow(pieces + " w - -", FenHelperValidator.InvalidPiecesSection);
        }

        [Theory(DisplayName = "Should validate side to move")]
        [InlineData("w", true)]
        [InlineData("b", true)]
        [InlineData("W", true)]
        [InlineData("B", true)]
        [InlineData("x", false)]
        [InlineData("-", false)]
        [InlineData("wb", false)]
        public void ShouldValidateSideToMove(string section, bool isValid)
        {
            ShouldValidate($"{Kings} {section} - -", isValid, FenHelperValidator.InvalidPlayerSection);
        }

        [Theory(DisplayName = "Should validate castling rights")]
        [InlineData("-", true)]
        [InlineData("K", true)]
        [InlineData("q", true)]
        [InlineData("Kq", true)]
        [InlineData("KQkq", true)]
        [InlineData("qkQK", true)]
        [InlineData("A", false)]
        [InlineData("Kx", false)]
        [InlineData("0", false)]
        [InlineData("KK", false)]
        [InlineData("kqk", false)]
        [InlineData("-K", false)]
        [InlineData("KQkqK", false)]
        public void ShouldValidateCastlingRights(string section, bool isValid)
        {
            ShouldValidate($"{Kings} w {section} -", isValid, FenHelperValidator.InvalidCastlingSection);
        }

        [Theory(DisplayName = "Should validate en passant square on every file")]
        [InlineData("a")]
        [InlineData("b")]
        [InlineData("c")]
        [InlineData("d")]
        [InlineData("e")]
        [InlineData("f")]
        [InlineData("g")]
        [InlineData("h")]
        public void ShouldValidateEnPassantSquareOnEveryFile(string file)
        {
            var index = file[0] - 'a';
            var rank = (char pawn) => (index > 0 ? index.ToString() : "") + pawn + (index < 7 ? (7 - index).ToString() : "");

            ShouldValidate($"4k3/8/8/{rank('p')}/8/8/8/4K3 w - {file}6", true, FenHelperValidator.InvalidEnpassantSection);
            ShouldValidate($"4k3/8/8/8/{rank('P')}/8/8/4K3 b - {file}3", true, FenHelperValidator.InvalidEnpassantSection);
        }

        [Theory(DisplayName = "Should reject invalid en passant square")]
        [InlineData("w", "e")]
        [InlineData("w", "6")]
        [InlineData("w", "i6")]
        [InlineData("w", "e9")]
        [InlineData("w", "e66")]
        [InlineData("w", "6e")]
        [InlineData("w", "e5")] //rank which can never be passed
        [InlineData("w", "e3")] //rank of the other side
        [InlineData("b", "e6")]
        [InlineData("w", "e6")] //no pawn on the board
        [InlineData("b", "e3")]
        public void ShouldRejectInvalidEnPassantSquare(string player, string section)
        {
            ShouldThrow($"{Kings} {player} - {section}", FenHelperValidator.InvalidEnpassantSection);
        }

        [Theory(DisplayName = "Should reject invalid move numbers")]
        [InlineData("x", "x")]
        [InlineData("-1", "-1")]
        [InlineData("256", "256")]
        [InlineData("1.5", "1.5")]
        [InlineData("x 1", "x")]
        [InlineData("0 y", "y")]
        [InlineData("0 256", "256")]
        public void ShouldRejectInvalidMoveNumbers(string sections, string invalidValue)
        {
            ShouldThrow($"{Kings} w - - {sections}", $"'{invalidValue}' is not valid number");
        }

        [Theory(DisplayName = "Should reject positions which can not be played")]
        [InlineData("4k3/8/8/8/8/8/8/P3K3 w - - 0 1", "Pawns can not stand on the first or the last rank")]
        [InlineData("p3k3/8/8/8/8/8/8/4K3 b - - 0 1", "Pawns can not stand on the first or the last rank")]
        [InlineData("8/8/8/3kK3/8/8/8/8 w - - 0 1", "Kings can not stand next to each other")]
        [InlineData("8/8/8/3k4/4K3/8/8/8 w - -", "Kings can not stand next to each other")]
        [InlineData("4k3/8/8/8/8/8/8/4R2K w - - 0 1", "The side which is not on turn is in check")]  //rook
        [InlineData("4k3/3P4/8/8/8/8/8/4K3 w - - 0 1", "The side which is not on turn is in check")] //white pawn
        [InlineData("4k3/8/8/8/8/8/3p4/4K3 b - - 0 1", "The side which is not on turn is in check")] //black pawn
        [InlineData("4k3/8/3N4/8/8/8/8/4K3 w - -", "The side which is not on turn is in check")]         //knight
        [InlineData("4k3/8/8/1B6/8/8/8/4K3 w - -", "The side which is not on turn is in check")]         //bishop
        [InlineData("4k3/8/8/8/8/8/8/q3K3 b - -", "The side which is not on turn is in check")]          //queen
        public void ShouldRejectPosition(string fen, string message) =>
            FluentActions.Invoking(() => FenHelperValidator.Validate(fen))
                .Should().Throw<FenValidationException>().WithMessage(message);

        [Theory(DisplayName = "Should accept positions which can be played")]
        [InlineData("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1")]
        [InlineData("4k3/8/8/8/8/8/8/4R2K b - - 0 1")]   //the side on turn is in check
        [InlineData("4k3/4p3/8/8/8/8/8/4R2K w - -")]         //the rook is blocked
        [InlineData("4k3/8/8/8/8/8/3P4/4K3 w - -")]          //a pawn does not attack backwards
        public void ShouldAcceptPosition(string fen) =>
            FluentActions.Invoking(() => FenHelperValidator.Validate(fen)).Should().NotThrow();

        private static void ShouldValidate(string fen, bool isValid, string message)
        {
            if (isValid)
            {
                Action act = () => FenHelperValidator.Validate(fen);
                act.Should().NotThrow();
            }
            else
                ShouldThrow(fen, message);
        }

        private static void ShouldThrow(string fen, string message)
        {
            Action act = () => FenHelperValidator.Validate(fen);

            act.Should().Throw<FenValidationException>().WithMessage(message);
        }
    }
}
