using FluentAssertions;
using Queene.Core.Converters;
using Queene.Core.Engine.Search;
using Queene.Core.Magics;
using Queene.Core.MovesGenerating.Hashing;
using Xunit;

namespace Queene.Core.Tests.Engine
{
    public class SearchHelpersTests
    {
        [Fact(DisplayName = "Should find the mate and leave the position when all threads search")]
        public void ShouldSearchWithAllThreads()
        {
            const string fen = "6k1/5ppp/8/8/8/8/8/R3K3 w - - 0 1";
            var game = new Game(new BitBoardContextConverter(new BoardStateToFenConverter()),
                new MagicsBinaryPersisterService(), new ZorbistHash());
            game.SetupPosition(fen);

            var move = new ParallelSearch(game).RunInParallel(8, useAllThreads: true);

            move.Value.Move.ToString().Should().BeEquivalentTo("a1-a8");
            game.GetFen().Should().Be(fen);
        }
    }
}
