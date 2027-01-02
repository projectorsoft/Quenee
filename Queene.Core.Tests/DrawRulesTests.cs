using FluentAssertions;
using Queene.Core.Converters;
using Queene.Core.Engine.Search;
using Queene.Core.Magics;
using Queene.Core.MovesGenerating.Hashing;
using Xunit;

namespace Queene.Core.Tests
{
    public class DrawRulesTests
    {
        private readonly Game _game = new(new BitBoardContextConverter(new BoardStateToFenConverter()),
            new MagicsBinaryPersisterService(), new ZorbistHash());

        [Theory(DisplayName = "Should know when neither side can mate")]
        [InlineData("4k3/8/8/8/8/8/8/4K3 w - - 0 1", true)]
        [InlineData("4k3/8/8/8/8/8/8/3NK3 w - - 0 1", true)]
        [InlineData("4kb2/8/8/8/8/8/8/4K3 w - - 0 1", true)]
        [InlineData("4kb2/8/8/8/8/8/8/2B1K3 w - - 0 1", true)]      //bishops on squares of one color
        [InlineData("4kb2/8/8/8/8/8/8/4KB2 w - - 0 1", false)]      //on different colors
        [InlineData("4k3/8/8/8/8/8/8/2NNK3 w - - 0 1", false)]
        [InlineData("4kn2/8/8/8/8/8/8/3NK3 w - - 0 1", false)]
        [InlineData("4kn2/8/8/8/8/8/8/2B1K3 w - - 0 1", false)]
        [InlineData("4k3/8/8/8/8/8/4P3/4K3 w - - 0 1", false)]
        [InlineData("4k3/8/8/8/8/8/8/3RK3 w - - 0 1", false)]
        [InlineData("3qk3/8/8/8/8/8/8/4K3 w - - 0 1", false)]
        public void ShouldDetectInsufficientMaterial(string fen, bool expected)
        {
            _game.SetupPosition(fen);

            _game.IsInsufficientMaterial().Should().Be(expected);
        }

        [Theory(DisplayName = "Should apply the fifty-move rule after a hundred half moves")]
        [InlineData(99, false)]
        [InlineData(100, true)]
        public void ShouldDetectFiftyMoves(int halfMoves, bool expected)
        {
            _game.SetupPosition($"4k3/8/8/8/8/8/8/R3K3 w - - {halfMoves} 80");

            _game.IsFiftyMoveRule().Should().Be(expected);
        }

        [Fact(DisplayName = "Should score a rook up as a draw when the fiftieth move is reached")]
        public void ShouldSearchFiftyMoves()
        {
            _game.SetupPosition("4k3/8/8/8/8/8/8/R3K3 w - - 99 80");

            new ParallelSearch(_game).RunInParallel(4).Value.Value.Should().Be(0);
        }

        [Fact(DisplayName = "Should prefer a mate on the fiftieth move to the draw")]
        public void ShouldMateOnTheLastMove()
        {
            _game.SetupPosition("6k1/5ppp/8/8/8/8/8/R3K3 w - - 99 80");

            var best = new ParallelSearch(_game).RunInParallel(3).Value;

            best.Move.ToString().Should().BeEquivalentTo("a1-a8");
            best.Value.Should().BeGreaterThan(SearchEngine.Infinity - 100);
        }

        [Fact(DisplayName = "Should score a capture which leaves too little to mate as a draw")]
        public void ShouldSearchInsufficientMaterial()
        {
            //black takes the last pawn, which leaves a bishop only
            _game.SetupPosition("8/8/8/8/3kP3/8/8/4KB2 b - - 0 1");

            new ParallelSearch(_game).RunInParallel(4).Value.Value.Should().Be(0);
        }
    }
}
