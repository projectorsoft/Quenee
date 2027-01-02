using FluentAssertions;
using Queene.Core.Consts;
using Queene.Core.Converters;
using Queene.Core.Engine.Search;
using Queene.Core.Magics;
using Queene.Core.MovesGenerating.Hashing;
using System;
using System.Linq;
using Xunit;

namespace Queene.Core.Tests
{
    public class RepetitionTests
    {
        private readonly Game _game = new(new BitBoardContextConverter(new BoardStateToFenConverter()),
            new MagicsBinaryPersisterService(), new ZorbistHash());

        public RepetitionTests() => _game.NewGame();

        private void Play(params string[] moves)
        {
            foreach (var move in moves)
            {
                var from = Array.IndexOf(BoardConsts.SQUARES_NAMES, move[..2].ToUpperInvariant());
                var to = Array.IndexOf(BoardConsts.SQUARES_NAMES, move[2..].ToUpperInvariant());

                _game.MakeMove(_game.GenerateMoves().First(m => m.GetFromSquare() == from && m.GetToSquare() == to));
            }
        }

        private static readonly string[] Shuffle = ["g1f3", "g8f6", "f3g1", "f6g8"];

        [Fact(DisplayName = "Should count how many times the position was on the board")]
        public void ShouldCount()
        {
            _game.CountRepetitions().Should().Be(0);

            Play(Shuffle);
            _game.CountRepetitions().Should().Be(1);

            Play(Shuffle);
            _game.CountRepetitions().Should().Be(2);

            _game.UnmakeMove();
            Play("f6g8");
            _game.CountRepetitions().Should().Be(2);
        }

        [Fact(DisplayName = "Should ignore an en passant square which no pawn can use")]
        public void ShouldIgnoreUselessEnPassant()
        {
            Play("e2e4");
            Play("g8f6", "g1f3", "f6g8", "f3g1");

            _game.CountRepetitions().Should().Be(1);
        }

        [Fact(DisplayName = "Should tell positions apart when en passant was possible")]
        public void ShouldKeepUsefulEnPassant()
        {
            _game.SetupPosition("4k1n1/8/8/8/3p4/8/4P3/4K1N1 w - - 0 1");
            Play("e2e4");
            Play("g8f6", "g1f3", "f6g8", "f3g1");

            _game.CountRepetitions().Should().Be(0);
        }

        [Fact(DisplayName = "Should forget the history on a new position and copy it to a clone")]
        public void ShouldKeepHistoryWithTheGame()
        {
            Play(Shuffle);

            _game.CloneBoard().CountRepetitions().Should().Be(1);

            _game.NewGame();
            _game.CountRepetitions().Should().Be(0);
        }

        [Fact(DisplayName = "Should let the losing side escape into a repetition")]
        public void ShouldSearchForRepetition()
        {
            //black is a queen down, but going back repeats the position
            _game.SetupPosition("6nk/8/8/8/8/8/8/1NQ1K3 w - - 0 1");
            Play("b1c3", "g8f6", "c3b1");

            var best = new ParallelSearch(_game).RunInParallel(4);

            best.Value.Move.ToString().Should().BeEquivalentTo("f6-g8");
            best.Value.Value.Should().Be(0);
        }
    }
}
