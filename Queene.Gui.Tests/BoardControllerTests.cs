using FluentAssertions;
using Microsoft.Xna.Framework;
using Queene.Core;
using Queene.Core.Consts;
using Queene.Core.Converters;
using Queene.Core.Enums;
using Queene.Core.Magics;
using Queene.Core.MovesGenerating.Hashing;
using Queene.Gui.Chessboard;
using Queene.Gui.Popups;
using Queene.Gui.Session;
using System;
using System.Linq;
using Xunit;

namespace Queene.Gui.Tests
{
    public class BoardControllerTests
    {
        private readonly GameSession _session;
        private readonly BoardController _board;

        public BoardControllerTests()
        {
            _session = new GameSession(new Core.Game(
                new BitBoardContextConverter(new BoardStateToFenConverter()),
                new MagicsBinaryPersisterService(),
                new ZorbistHash()));
            _board = new BoardController(_session);
        }

        [Fact(DisplayName = "Should show where the clicked piece can move")]
        public void ShouldSelectPiece()
        {
            Click("g1");

            _board.Selected.Should().Be(Square("g1"));
            _board.Targets.Should().BeEquivalentTo(new[] { Square("f3"), Square("h3") });
        }

        [Theory(DisplayName = "Should drop the selection on other squares")]
        [InlineData("g1")]      //the same piece again
        [InlineData("e5")]      //empty, not a target
        [InlineData("e7")]      //a piece of the other side
        public void ShouldClearSelection(string square)
        {
            Click("g1", square);

            _board.Selected.Should().BeNull();
            _board.Targets.Should().BeEmpty();
        }

        [Fact(DisplayName = "Should move the selected piece to the clicked target")]
        public void ShouldPlayMove()
        {
            Click("e2", "e4");

            _session.LastMove.ToString().Should().BeEquivalentTo("e2-e4");
            _board.Selected.Should().BeNull();
            _board.Animation.Slides.Should().Equal(
                new Slide(new Piece(PieceTypeEnum.Pawn, true), Square("e2"), Square("e4")));
            _board.Animation.Captured.Should().BeNull();
        }

        [Fact(DisplayName = "Should finish the animation after its time")]
        public void ShouldAnimate()
        {
            Click("e2", "e4");

            _board.Update(MoveAnimation.Duration / 2);
            _board.Animation.Progress.Should().BeApproximately(0.5f, 0.001f);

            _board.Update(MoveAnimation.Duration / 2);
            _board.Animation.Should().BeNull();
        }

        [Theory(DisplayName = "Should move the rook too when castling")]
        [InlineData("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1", "e1", "g1", "h1", "f1")]
        [InlineData("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1", "e1", "c1", "a1", "d1")]
        [InlineData("r3k2r/8/8/8/8/8/8/R3K2R b KQkq - 0 1", "e8", "g8", "h8", "f8")]
        [InlineData("r3k2r/8/8/8/8/8/8/R3K2R b KQkq - 0 1", "e8", "c8", "a8", "d8")]
        public void ShouldAnimateCastling(string fen, string from, string to, string rookFrom, string rookTo)
        {
            SetPosition(fen);

            Click(from, to);

            _board.Animation.Slides.Select(s => (s.Piece.Type, s.From, s.To)).Should().Equal(
                (PieceTypeEnum.King, Square(from), Square(to)),
                (PieceTypeEnum.Rook, Square(rookFrom), Square(rookTo)));
            _session.PieceAt(Square(rookTo)).Should().NotBeNull();
        }

        [Theory(DisplayName = "Should keep the captured piece until the move arrives")]
        [InlineData("4k3/8/8/3p4/4P3/8/8/4K3 w - - 0 1", "e4", "d5", "d5")]
        [InlineData("4k3/8/8/3pP3/8/8/8/4K3 w - d6 0 1", "e5", "d6", "d5")]     //en passant
        [InlineData("4k3/8/8/8/3Pp3/8/8/4K3 b - d3 0 1", "e4", "d3", "d4")]
        public void ShouldAnimateCapture(string fen, string from, string to, string captured)
        {
            SetPosition(fen);

            Click(from, to);

            _board.Animation.Captured.Value.Square.Should().Be(Square(captured));
        }
        [Theory(DisplayName = "Should let the promoted piece be chosen")]
        [InlineData("7k/4P3/8/8/8/8/8/4K3 w - - 0 1", "e7", "e8", "e8", PieceTypeEnum.Queen)]
        [InlineData("7k/4P3/8/8/8/8/8/4K3 w - - 0 1", "e7", "e8", "e7", PieceTypeEnum.Knight)]
        [InlineData("7k/4P3/8/8/8/8/8/4K3 w - - 0 1", "e7", "e8", "e6", PieceTypeEnum.Rook)]
        [InlineData("4k3/8/8/8/8/8/3p4/7K b - - 0 1", "d2", "d1", "d4", PieceTypeEnum.Bishop)]
        public void ShouldPromote(string fen, string from, string to, string choice, PieceTypeEnum expected)
        {
            SetPosition(fen);
            var isWhite = _session.IsWhiteToMove;

            Click(from, to);

            _board.PromotionChoices.Should().HaveCount(4);
            _session.LastMove.Should().BeNull();

            Click(choice);

            _session.PieceAt(Square(to)).Should().Be((expected, isWhite));
            _board.PromotionChoices.Should().BeEmpty();
            _board.Animation.Slides[0].Piece.Type.Should().Be(PieceTypeEnum.Pawn);
        }

        [Fact(DisplayName = "Should give up the promotion on a click next to the choices")]
        public void ShouldCancelPromotion()
        {
            SetPosition("7k/4P3/8/8/8/8/8/4K3 w - - 0 1");

            Click("e7", "e8", "a1");

            _board.PromotionChoices.Should().BeEmpty();
            _board.Selected.Should().BeNull();
            _session.LastMove.Should().BeNull();
        }

        [Theory(DisplayName = "Should tell how the game has ended")]
        [InlineData(GameStatus.Checkmate, true, "Checkmate. Black wins.")]
        [InlineData(GameStatus.Checkmate, false, "Checkmate. White wins.")]
        [InlineData(GameStatus.Stalemate, true, "Stalemate. The game is a draw.")]
        [InlineData(GameStatus.Repetition, true, "Draw by repetition. The same position has occurred three times.")]
        [InlineData(GameStatus.FiftyMoves, true, "Draw by the fifty-move rule.")]
        [InlineData(GameStatus.InsufficientMaterial, false, "Draw. Neither side has enough pieces to mate.")]
        [InlineData(GameStatus.Check, true, null)]
        [InlineData(GameStatus.Playing, false, null)]
        public void ShouldDescribeGameOver(GameStatus status, bool isWhiteToMove, string expected) =>
            GameOver.Message(status, isWhiteToMove).Should().Be(expected);

        [Fact(DisplayName = "Should put the squares of the board in the window, white at the bottom")]
        public void ShouldLayOutSquares()
        {
            var layout = BoardLayout.Fit(1160, 760, 380);

            layout.SquareSize.Should().Be(80);
            layout.Frame.Should().Be(new Rectangle(26, 24, 704, 704));
            layout.Panel(380).Should().Be(new Rectangle(754, 24, 380, 704));
            layout.Square(Square("a8")).Location.Should().Be(new Point(58, 56));
            layout.Square(Square("h1")).Location.Should().Be(new Point(58 + 7 * 80, 56 + 7 * 80));

            for (var square = 0; square < 64; square++)
                layout.SquareAt(layout.Square(square).Center).Should().Be(square);

            layout.SquareAt(new Point(57, 100)).Should().BeNull();
            layout.SquareAt(new Point(58 + layout.Size, 100)).Should().BeNull();
        }

        [Theory(DisplayName = "Should keep the board and the panel in the middle of a wide window")]
        [InlineData(1160, 26)]
        [InlineData(1920, 406)]
        public void ShouldCenter(int width, int margin)
        {
            var layout = BoardLayout.Fit(width, 760, 380);

            layout.Frame.Left.Should().Be(margin);
            (width - layout.Panel(380).Right).Should().Be(margin);
        }

        [Theory(DisplayName = "Should animate a move backwards on undo and again on redo")]
        [InlineData("4k3/8/8/8/8/8/4P3/4K3 w - - 0 1", "e2", "e4", PieceTypeEnum.Pawn)]
        [InlineData("4k3/8/8/3p4/4P3/8/8/4K3 w - - 0 1", "e4", "d5", PieceTypeEnum.Pawn)]     //capture
        [InlineData("4k3/8/8/3pP3/8/8/8/4K3 w - d6 0 1", "e5", "d6", PieceTypeEnum.Pawn)]     //en passant
        [InlineData("7k/4P3/8/8/8/8/8/4K3 w - - 0 1", "e7", "e8", PieceTypeEnum.Pawn)]        //promotion
        public void ShouldAnimateUndoAndRedo(string fen, string from, string to, PieceTypeEnum type)
        {
            SetPosition(fen);
            Click(from, to);

            //a queen
            if (_board.PromotionChoices.Count > 0)
                Click(to);

            var captured = _board.Animation.Captured;

            _board.Undo();

            _board.Animation.Slides.Should().Equal(new Slide(new Piece(type, true), Square(to), Square(from)));
            _board.Animation.Captured.Should().BeNull();

            _board.Redo();

            _board.Animation.Slides.Should().Equal(new Slide(new Piece(type, true), Square(from), Square(to)));
            _board.Animation.Captured.Should().Be(captured);
        }

        [Fact(DisplayName = "Should move the rook back when castling is taken back")]
        public void ShouldAnimateCastlingUndo()
        {
            SetPosition("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");
            Click("e1", "g1");

            _board.Undo();

            _board.Animation.Slides.Select(s => (s.From, s.To)).Should().Equal(
                (Square("g1"), Square("e1")), (Square("f1"), Square("h1")));
        }

        [Fact(DisplayName = "Should not animate when there is nothing to undo or redo")]
        public void ShouldNotAnimateWithoutMoves()
        {
            _board.Undo();
            _board.Redo();

            _board.Animation.Should().BeNull();
        }

        [Fact(DisplayName = "Should turn the board around when flipped")]
        public void ShouldFlip()
        {
            var layout = BoardLayout.Fit(1160, 760, 380) with { IsFlipped = true };

            //h1 in the top left corner
            layout.Square(0).Location.Should().Be(new Point(layout.Left, layout.Top));

            for (var square = 0; square < 64; square++)
                layout.SquareAt(layout.Square(square).Center).Should().Be(square);
        }

        [Fact(DisplayName = "Should put the flip button and the turn indicator in the top corners of the frame")]
        public void ShouldPlaceCorners()
        {
            var layout = BoardLayout.Fit(1160, 760, 380);

            layout.FlipButton.Should().Be(new Rectangle(30, 28, 24, 24));
            layout.TurnIndicator.Should().Be(new Rectangle(702, 28, 24, 24));
        }

        [Fact(DisplayName = "Should remove the background around a piece and keep its inside")]
        public void ShouldPrepareSprites()
        {
            //a black frame on a light background, with a light gray inside
            const int size = 20;
            var pixels = Enumerable.Repeat(Color.White, size * size).ToArray();

            for (var y = 5; y < 15; y++)
                for (var x = 5; x < 15; x++)
                    pixels[y * size + x] = x is 5 or 14 || y is 5 or 14 ? Color.Black : new Color(230, 230, 230);

            SpriteSheet.RemoveBackground(pixels, size, size);

            pixels[0].A.Should().Be(0);
            pixels[10 * size + 10].Should().Be(Color.White);
            SpriteSheet.FindPieces(pixels, size, size).Should().ContainSingle()
                .Which.Should().Equal(new Rectangle(5, 5, 10, 10));
        }

        [Fact(DisplayName = "Should drop the selection and the animation when the position changes")]
        public void ShouldResetOnChange()
        {
            Click("e2", "e4", "e7");

            _session.Undo();

            _board.Selected.Should().BeNull();
            _board.Targets.Should().BeEmpty();
            _board.Animation.Should().BeNull();
        }

        private void SetPosition(string fen) => _session.TrySetPosition(fen, out _).Should().BeTrue();

        private void Click(params string[] squares)
        {
            foreach (var square in squares)
                _board.Click(Square(square));
        }

        private static int Square(string name) => Array.IndexOf(BoardConsts.SQUARES_NAMES, name.ToUpperInvariant());
    }
}
