using FluentAssertions;
using Queene.Core.Engine.Search.Evaluation;
using System;
using Xunit;

namespace Queene.Core.Tests.Engine
{
    public class PawnHashTableTests
    {
        [Theory(DisplayName = "Should give the same score as without the table")]
        [InlineData(1)]     //two entries, so positions push each other out all the time
        [InlineData(14)]
        public void ShouldGiveTheSameScore(int bits)
        {
            var table = new PawnHashTable(bits);
            var random = new Random(bits);
            var positions = new (ulong White, ulong Black)[200];

            for (int i = 0; i < positions.Length; i++)
                positions[i] = (RandomPawns(random), RandomPawns(random));

            //the second round reads stored entries
            for (int round = 0; round < 2; round++)
                foreach (var (white, black) in positions)
                    table.Evaluate(white, black).Should().Be(PawnStructure.Evaluate(white, black));
        }

        [Fact(DisplayName = "Should tell positions with one side of the same pawns apart")]
        public void ShouldCompareBothSides()
        {
            const ulong pawns = 0x1800;
            var table = new PawnHashTable(1);

            table.Evaluate(pawns, 0).Should().Be(PawnStructure.Evaluate(pawns, 0));
            table.Evaluate(0, pawns).Should().Be(PawnStructure.Evaluate(0, pawns));
            table.Evaluate(0, 0).Should().Be(new PawnStructure.Score(0, 0));
        }

        //a few pawns on the second to the seventh rank
        private static ulong RandomPawns(Random random) =>
            (ulong)(random.NextInt64() & random.NextInt64() & random.NextInt64()) & 0x00FFFFFFFFFFFF00;
    }
}
