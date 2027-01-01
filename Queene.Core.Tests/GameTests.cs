using FluentAssertions;
using Queene.Core.Exceptions;
using Queene.Core.Tests.MoveGenerating;
using Xunit;

namespace Queene.Core.Tests
{
    public class GameTests : TestsBase
    {
        private const string OtherFen = "4k3/8/8/8/8/8/4P3/4K3 w - - 0 1";

        [Fact(DisplayName = "Should forget made moves on a new game")]
        public void ShouldClearHistoryOnNewGame()
        {
            var game = CreateGameAfterOneMove();

            game.NewGame();
            var fen = game.GetFen();

            game.UnmakeMove().Should().BeFalse();
            game.GetFen().Should().Be(fen);
        }

        [Fact(DisplayName = "Should forget made moves when a position is set")]
        public void ShouldClearHistoryOnSetupPosition()
        {
            var game = CreateGameAfterOneMove();

            game.SetupPosition(OtherFen);

            game.UnmakeMove().Should().BeFalse();
            game.GetFen().Should().Be(OtherFen);
        }

        [Fact(DisplayName = "Should keep position and made moves when the fen is invalid")]
        public void ShouldKeepHistoryOnInvalidFen()
        {
            var game = CreateGameAfterOneMove();
            var fen = game.GetFen();

            game.Invoking(x => x.SetupPosition("not a fen")).Should().Throw<FenValidationException>();

            game.GetFen().Should().Be(fen);
            game.UnmakeMove().Should().BeTrue();
        }

        private Game CreateGameAfterOneMove()
        {
            var game = new Game(_bitBoardContextConverter, _magicsBinaryPersister, _zorbistHash);
            game.NewGame();
            game.MakeMove(game.GenerateMoves()[0]);

            return game;
        }
    }
}
