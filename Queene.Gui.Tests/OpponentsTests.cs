using FluentAssertions;
using Queene.Core;
using Queene.Core.Consts;
using Queene.Core.Converters;
using Queene.Core.Magics;
using Queene.Core.Models;
using Queene.Core.MovesGenerating.Hashing;
using Queene.Gui.Chessboard;
using Queene.Gui.Session;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Queene.Gui.Tests
{
    public class OpponentsTests
    {
        private readonly GameSession _session;
        private readonly BoardController _board;
        private readonly Opponents _opponents;

        private TaskCompletionSource<Move?> _search;
        private CancellationToken _cancellation;
        private int _searches;
        private int _depth;

        public OpponentsTests()
        {
            _session = new GameSession(CreateGame());
            _board = new BoardController(_session);
            _opponents = new Opponents(_board, (_, _, depth, cancellation) =>
            {
                _searches++;
                _depth = depth;
                _cancellation = cancellation;
                _search = new TaskCompletionSource<Move?>();

                return _search.Task;
            });
        }

        [Fact(DisplayName = "Should not move for two players")]
        public void ShouldLetTwoPlayersPlay()
        {
            _opponents.NewGame(null);
            Play("e2", "e4");
            Frames();

            _searches.Should().Be(0);
            _opponents.IsComputerTurn.Should().BeFalse();
        }

        [Fact(DisplayName = "Should answer the move of the person")]
        public void ShouldAnswer()
        {
            _opponents.NewGame(true);
            Frames();
            _searches.Should().Be(0);

            Play("e2", "e4");
            Frames();
            _opponents.IsThinking.Should().BeTrue();

            Answer("e7", "e5");

            _session.LastMove.ToString().Should().BeEquivalentTo("e7-e5");
            _opponents.IsComputerTurn.Should().BeFalse();
        }

        [Fact(DisplayName = "Should start when the person plays black")]
        public void ShouldStartAsWhite()
        {
            _opponents.NewGame(false);
            Frames();

            Answer("e2", "e4");

            _session.MadeCount.Should().Be(1);
            //there is nothing of the person to take back
            _opponents.CanUndo.Should().BeFalse();
        }

        [Fact(DisplayName = "Should take back and repeat the move of the person with the answer")]
        public void ShouldUndoBoth()
        {
            _opponents.NewGame(true);
            Play("e2", "e4");
            Frames();
            Answer("e7", "e5");

            _opponents.Undo();
            Frames();
            _session.MadeCount.Should().Be(0);

            _opponents.Redo();
            Frames();
            _session.MadeCount.Should().Be(2);
            _searches.Should().Be(1);
        }

        [Fact(DisplayName = "Should stop thinking when the move of the person is taken back")]
        public void ShouldCancelOnUndo()
        {
            _opponents.NewGame(true);
            Play("e2", "e4");
            Frames();

            _opponents.Undo();

            _cancellation.IsCancellationRequested.Should().BeTrue();
            //a result which comes late is not played
            Answer("e7", "e5");
            _session.MadeCount.Should().Be(0);
        }

        [Fact(DisplayName = "Should wait while paused")]
        public void ShouldPause()
        {
            _opponents.NewGame(false);
            Frames();
            _search.SetResult(Move("e2", "e4"));

            _opponents.Update(isPaused: true);
            _session.MadeCount.Should().Be(0);

            Frames();
            _session.MadeCount.Should().Be(1);
        }

        [Fact(DisplayName = "Should search again when the depth is changed")]
        public void ShouldUseDepth()
        {
            _opponents.NewGame(false);
            Frames();
            _depth.Should().Be(Opponents.DefaultDepth);
            var first = _search;
            var firstCancellation = _cancellation;

            _opponents.Depth = 4;

            firstCancellation.IsCancellationRequested.Should().BeTrue();
            first.SetResult(null);
            Frames();
            _searches.Should().Be(2);
            _depth.Should().Be(4);
        }

        [Theory(DisplayName = "Should keep the depth in its range")]
        [InlineData(1, 2)]
        [InlineData(9, 9)]
        [InlineData(30, 16)]
        public void ShouldLimitDepth(int depth, int expected)
        {
            _opponents.Depth = depth;

            _opponents.Depth.Should().Be(expected);
        }

        [Fact(DisplayName = "Should play the move found until now when stopped")]
        public void ShouldPlayWhenStopped()
        {
            _opponents.NewGame(false);
            Frames();

            _opponents.StopThinking();

            _cancellation.IsCancellationRequested.Should().BeTrue();
            _opponents.IsThinking.Should().BeFalse();
            Answer("e2", "e4");
            _session.MadeCount.Should().Be(1);
            _searches.Should().Be(1);
        }

        [Fact(DisplayName = "Should not play the stopped move after the position has changed")]
        public void ShouldDropStoppedMove()
        {
            _opponents.NewGame(false);
            Frames();
            _opponents.StopThinking();
            var stopped = _search;
            var move = Move("e2", "e4");

            _opponents.NewGame(true);
            stopped.SetResult(move);
            Frames();

            _session.MadeCount.Should().Be(0);
        }

        [Theory(DisplayName = "Should turn the board to the side of the person on a new game")]
        [InlineData(null, false)]
        [InlineData(true, false)]
        [InlineData(false, true)]
        public void ShouldFlipForBlack(bool? humanIsWhite, bool expected)
        {
            _board.IsFlipped = !expected;

            _opponents.NewGame(humanIsWhite);

            _board.IsFlipped.Should().Be(expected);
        }

        [Fact(DisplayName = "Should make one move for the side on turn when asked")]
        public void ShouldMoveWhenAsked()
        {
            _opponents.NewGame(null);

            _opponents.MoveNow();
            _opponents.CanMoveNow.Should().BeFalse();
            Frames();
            Answer("e2", "e4");

            _session.MadeCount.Should().Be(1);
            //not for the other side too
            _searches.Should().Be(1);
            _opponents.CanMoveNow.Should().BeTrue();
        }

        [Fact(DisplayName = "Should answer after the move made for the person")]
        public void ShouldAnswerRequestedMove()
        {
            _opponents.NewGame(true);

            _opponents.MoveNow();
            Frames();
            Answer("e2", "e4");

            _searches.Should().Be(2);
            _opponents.IsComputerTurn.Should().BeTrue();
            _opponents.CanMoveNow.Should().BeFalse();
        }

        [Fact(DisplayName = "Should forget the request when the person moves first")]
        public void ShouldDropRequest()
        {
            _opponents.NewGame(null);
            _opponents.MoveNow();
            Frames();

            Play("e2", "e4");
            _cancellation.IsCancellationRequested.Should().BeTrue();
            _search.SetResult(null);
            Frames();

            _session.MadeCount.Should().Be(1);
            _searches.Should().Be(1);
        }

        [Fact(DisplayName = "Should find a move of a real search")]
        public async Task ShouldSearch()
        {
            var find = Computer.Search(CreateGame());

            var move = await find("6k1/5ppp/8/8/8/8/8/R3K3 w - - 0 1", [], 4, CancellationToken.None);

            move.ToString().Should().BeEquivalentTo("a1-a8");
        }

        private static Core.Game CreateGame() => new(
            new BitBoardContextConverter(new BoardStateToFenConverter()),
            new MagicsBinaryPersisterService(),
            new ZorbistHash());

        private Move Move(string from, string to) => _session.LegalMoves.First(m =>
            m.GetFromSquare() == Square(from) && m.GetToSquare() == Square(to));

        private static int Square(string name) => Array.IndexOf(BoardConsts.SQUARES_NAMES, name.ToUpperInvariant());

        private void Play(string from, string to) => _board.Play(Move(from, to));

        private void Answer(string from, string to)
        {
            var found = _session.LegalMoves.Where(m => m.GetFromSquare() == Square(from)).Cast<Move?>()
                .FirstOrDefault(m => m.Value.GetToSquare() == Square(to));

            _search.SetResult(found);
            Frames();
        }

        //long enough for the animations between them
        private void Frames()
        {
            for (var i = 0; i < 6; i++)
            {
                _board.Update(MoveAnimation.Duration);
                _opponents.Update(isPaused: false);
            }
        }
    }
}
