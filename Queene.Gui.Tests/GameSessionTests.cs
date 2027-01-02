using FluentAssertions;
using Queene.Core;
using Queene.Core.Consts;
using Queene.Core.Converters;
using Queene.Core.Enums;
using Queene.Core.Magics;
using Queene.Core.MovesGenerating.Hashing;
using Queene.Gui.Session;
using System;
using System.Linq;
using Xunit;

namespace Queene.Gui.Tests
{
    public class GameSessionTests
    {
        private const string Start = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

        private readonly GameSession _session = new(new Game(
            new BitBoardContextConverter(new BoardStateToFenConverter()),
            new MagicsBinaryPersisterService(),
            new ZorbistHash()));

        [Fact(DisplayName = "Should start with the initial position and an empty move list")]
        public void ShouldStartNewGame()
        {
            Play("e2e4");

            _session.NewGame();

            _session.Fen.Should().Be(Start);
            _session.MoveRows.Should().BeEmpty();
            _session.LegalMoves.Should().HaveCount(20);
            _session.LastMove.Should().BeNull();
            _session.CanUndo.Should().BeFalse();
            _session.CanRedo.Should().BeFalse();
        }

        [Fact(DisplayName = "Should list made moves in pairs")]
        public void ShouldListMoves()
        {
            Play("e2e4", "e7e5", "g1f3");

            _session.MoveRows.Should().Equal(new MoveRow(1, "e4", "e5"), new MoveRow(2, "Nf3", ""));
            _session.IsWhiteToMove.Should().BeFalse();
        }

        [Fact(DisplayName = "Should number moves from the set position, also when black starts")]
        public void ShouldListMovesFromPosition()
        {
            _session.TrySetPosition("4k3/8/8/8/8/8/7P/4K3 b - - 0 12", out _).Should().BeTrue();

            Play("e8d8", "e1d2");

            _session.MoveRows.Should().Equal(new MoveRow(12, "...", "Kd8"), new MoveRow(13, "Kd2", ""));
        }

        [Fact(DisplayName = "Should take moves back and make them again")]
        public void ShouldUndoAndRedo()
        {
            Play("e2e4", "e7e5");
            var fen = _session.Fen;

            _session.Undo().Should().BeTrue();
            _session.Undo().Should().BeTrue();
            _session.Undo().Should().BeFalse();
            _session.Fen.Should().Be(Start);
            _session.MoveRows.Should().BeEmpty();

            _session.Redo().Should().BeTrue();
            _session.Redo().Should().BeTrue();
            _session.Redo().Should().BeFalse();
            _session.Fen.Should().Be(fen);
            _session.MoveRows.Should().Equal(new MoveRow(1, "e4", "e5"));
        }

        [Fact(DisplayName = "Should forget taken back moves after another move")]
        public void ShouldClearRedo()
        {
            Play("e2e4");
            _session.Undo();

            Play("d2d4");

            _session.CanRedo.Should().BeFalse();
            _session.MoveRows.Should().Equal(new MoveRow(1, "d4", ""));
        }

        [Fact(DisplayName = "Should not accept an illegal move")]
        public void ShouldRejectIllegalMove()
        {
            var move = _session.LegalMoves[0];
            _session.Play(move);

            _session.Invoking(x => x.Play(move)).Should().Throw<ArgumentException>();
            _session.MoveRows.Should().HaveCount(1);
        }

        [Theory(DisplayName = "Should know the state of the game")]
        [InlineData(Start, GameStatus.Playing)]
        [InlineData("4k3/8/8/8/8/8/8/r3K3 w - - 0 1", GameStatus.Check)]
        [InlineData("R5k1/5ppp/8/8/8/8/8/4K3 b - - 0 1", GameStatus.Checkmate)]
        [InlineData("7k/5Q2/6K1/8/8/8/8/8 b - - 0 1", GameStatus.Stalemate)]
        public void ShouldKnowStatus(string fen, GameStatus expected)
        {
            _session.TrySetPosition(fen, out _).Should().BeTrue();

            _session.Status.Should().Be(expected);
        }

        [Theory(DisplayName = "Should keep the game when the position is not accepted")]
        [InlineData("")]
        [InlineData("not a fen")]
        [InlineData("4k3/8/8/8/8/8/8/P3K3 w - - 0 1")]      //pawn on the first rank
        [InlineData("8/8/8/3kK3/8/8/8/8 w - - 0 1")]        //kings next to each other
        [InlineData("4k3/8/8/8/8/8/8/4R2K w - - 0 1")]      //black is in check on white's turn
        [InlineData("4k3/3P4/8/8/8/8/8/4K3 w - - 0 1")]     //the same by a pawn
        public void ShouldRejectPosition(string fen)
        {
            Play("e2e4");
            var position = _session.Fen;

            _session.TrySetPosition(fen, out var error).Should().BeFalse();

            error.Should().NotBeNullOrEmpty();

            _session.Fen.Should().Be(position);
            _session.Undo().Should().BeTrue();
        }

        [Fact(DisplayName = "Should tell which piece stands on a square")]
        public void ShouldReadPieces()
        {
            _session.PieceAt(Square("e1")).Should().Be((PieceTypeEnum.King, true));
            _session.PieceAt(Square("d8")).Should().Be((PieceTypeEnum.Queen, false));
            _session.PieceAt(Square("e4")).Should().BeNull();
        }

        [Fact(DisplayName = "Should draw when the position is on the board for the third time")]
        public void ShouldDrawByRepetition()
        {
            string[] shuffle = ["g1f3", "g8f6", "f3g1", "f6g8"];

            Play(shuffle);
            _session.Status.Should().Be(GameStatus.Playing);

            Play(shuffle);

            _session.Status.Should().Be(GameStatus.Repetition);
            _session.LegalMoves.Should().BeEmpty();

            _session.Undo();
            _session.Status.Should().Be(GameStatus.Playing);
            _session.Redo();
            _session.Status.Should().Be(GameStatus.Repetition);
        }

        [Theory(DisplayName = "Should end a drawn game")]
        [InlineData("4k3/8/8/8/8/8/8/3NK3 w - - 0 1", GameStatus.InsufficientMaterial)]
        [InlineData("4k3/8/8/8/8/8/8/R3K3 w - - 100 80", GameStatus.FiftyMoves)]
        [InlineData("R5k1/5ppp/8/8/8/8/8/4K3 b - - 100 80", GameStatus.Checkmate)]
        public void ShouldEndDrawnGame(string fen, GameStatus expected)
        {
            _session.TrySetPosition(fen, out _).Should().BeTrue();

            _session.Status.Should().Be(expected);
            _session.LegalMoves.Should().BeEmpty();
        }

        private void Play(params string[] moves)
        {
            foreach (var move in moves)
                _session.Play(_session.LegalMoves.Single(m =>
                    m.GetFromSquare() == Square(move[..2]) && m.GetToSquare() == Square(move[2..])));
        }

        private static int Square(string name) => Array.IndexOf(BoardConsts.SQUARES_NAMES, name.ToUpperInvariant());
    }
}
