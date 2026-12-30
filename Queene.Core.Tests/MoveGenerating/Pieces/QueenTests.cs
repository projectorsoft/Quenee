using Queene.Core.Enums;
using Xunit;

namespace Queene.Core.Tests.MoveGenerating.Pieces
{
    public class QueenTests : PieceTestsBase
    {
        [Theory(DisplayName = "Should generate exactly the expected queen moves")]
        //open board
        [InlineData("4k3/8/8/8/3Q4/8/8/4K3 w - - 0 1",
            "d4a4, d4b4, d4c4, d4e4, d4f4, d4g4, d4h4, d4d1, d4d2, d4d3, d4d5, d4d6, d4d7, d4d8, " +
            "d4a1, d4b2, d4c3, d4e5, d4f6, d4g7, d4h8, d4a7, d4b6, d4c5, d4e3, d4f2, d4g1")]
        //pinned on a file and on a diagonal
        [InlineData("4r1k1/8/8/8/8/8/4Q3/4K3 w - - 0 1", "e2e3, e2e4, e2e5, e2e6, e2e7, e2e8")]
        [InlineData("4k3/8/8/1b6/8/3Q4/4K3/8 w - - 0 1", "d3c4, d3b5")]
        //check can only be blocked
        [InlineData("4r1k1/8/8/8/8/8/3Q4/4K3 w - - 0 1", "d2e2, d2e3")]
        //double check, only the king can move
        [InlineData("4r1k1/8/8/8/8/5n2/3Q4/4K3 w - - 0 1", "")]
        public void ShouldGenerateExactlyQueenMoves(string fen, string expected)
        {
            ShouldGenerate(PieceTypeEnum.Queen, fen, expected);
        }

        [Fact(DisplayName = "Should generate only queen captures")]
        public void ShouldGenerateOnlyQueenCaptures()
        {
            ShouldGenerate(PieceTypeEnum.Queen, "4k3/3p4/8/8/1P1Q2p1/8/8/4K3 w - - 0 1", "d4d7, d4g4",
                MoveGenerationTypeEnum.OnlyCaptures);
        }

        [Theory(DisplayName = "Should generate the same queen moves as the reference generator")]
        [MemberData(nameof(ReferencePositions))]
        public void ShouldMatchReferenceQueenMoves(string fen, int depth)
        {
            ShouldMatchReference(PieceTypeEnum.Queen, fen, depth);
        }
    }
}
