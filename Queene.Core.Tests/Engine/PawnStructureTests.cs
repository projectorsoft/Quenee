using FluentAssertions;
using Queene.Core.Engine.Search.Evaluation;
using System.Linq;
using Xunit;

namespace Queene.Core.Tests.Engine
{
    public class PawnStructureTests
    {
        private const int Black = 0;
        private const int White = 1;

        [Theory(DisplayName = "Should find isolated pawns")]
        [InlineData("a2 h2", "a2 h2")]      //the edge files are not neighbours
        [InlineData("a2 b5", "")]
        [InlineData("d2 d4 f3", "d2 d4 f3")]
        public void ShouldFindIsolated(string pawns, string expected) =>
            PawnStructure.IsolatedPawns(Squares(pawns)).Should().Be(Squares(expected));

        [Theory(DisplayName = "Should find doubled pawns")]
        [InlineData("c2 c3 c5", White, "c2 c3")]
        [InlineData("c7 c5", Black, "c7")]
        [InlineData("c2 d3", White, "")]
        public void ShouldFindDoubled(string pawns, int player, string expected) =>
            PawnStructure.DoubledPawns(Squares(pawns), player).Should().Be(Squares(expected));

        [Theory(DisplayName = "Should find backward pawns")]
        [InlineData("d3 e4", "c5", White, "d3")]
        [InlineData("d3 c3", "c5", White, "")]      //the neighbour can still defend d4
        [InlineData("d3 e4", "", White, "")]        //nothing attacks d4
        [InlineData("d3", "c5", White, "")]         //isolated, not backward
        [InlineData("a3 b4", "b5", White, "a3")]  //b4 has already passed a3
        [InlineData("d6 e5", "c4", Black, "d6")]
        public void ShouldFindBackward(string own, string enemy, int player, string expected) =>
            PawnStructure.BackwardPawns(Squares(own), Squares(enemy), player).Should().Be(Squares(expected));

        [Theory(DisplayName = "Should find connected pawns")]
        [InlineData("d4 e4", White, "d4 e4")]       //phalanx
        [InlineData("d4 e5", White, "e5")]          //defended
        [InlineData("d5 e4", Black, "e4")]
        [InlineData("a4 h4", White, "")]
        public void ShouldFindConnected(string pawns, int player, string expected) =>
            PawnStructure.ConnectedPawns(Squares(pawns), player).Should().Be(Squares(expected));

        [Theory(DisplayName = "Should find passed pawns")]
        [InlineData("d4", "d6", White, "")]
        [InlineData("d4", "e6", White, "")]
        [InlineData("d4", "f6", White, "d4")]
        [InlineData("d4", "c4 e3 d3", White, "d4")]  //enemy pawns level or behind
        [InlineData("a5", "h6", White, "a5")]
        [InlineData("d4 d5", "", White, "d5")]       //only the front one of doubled pawns
        [InlineData("d5", "e6", Black, "d5")]   
        [InlineData("d5", "c4", Black, "")]
        public void ShouldFindPassed(string own, string enemy, int player, string expected) =>
            PawnStructure.PassedPawns(Squares(own), Squares(enemy), player).Should().Be(Squares(expected));

        [Theory(DisplayName = "Should score pawn structure")]
        [InlineData("", "", 0, 0)]
        [InlineData("a2", "a7", 0, 0)]                      //isolated on both sides
        [InlineData("a2", "", -20, -10)]                    //isolated, half-open file, passed
        [InlineData("d4 e4", "", 44, 84)]                    //connected passers
        [InlineData("d2 d3", "d7", -25, -35)]               //doubled and isolated against isolated
        public void ShouldScore(string white, string black, int middleGame, int endGame)
            {
            var score = PawnStructure.Evaluate(Squares(white), Squares(black));

            (score.MiddleGame, score.EndGame).Should().Be((middleGame, endGame));
        }

        //bit 0 is h1
        private static ulong Squares(string names) => names.Split(' ', System.StringSplitOptions.RemoveEmptyEntries)
            .Aggregate(0UL, (mask, name) => mask | 1UL << ((name[1] - '1') * 8 + ('h' - name[0])));
    }
}
