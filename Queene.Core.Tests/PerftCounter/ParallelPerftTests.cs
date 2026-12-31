using FluentAssertions;
using Moq;
using Queene.Core.Engine.PerftCounter;
using Queene.Core.MovesGenerating.Hashing;
using Queene.Core.Tests.MoveGenerating;
using Queene.Core.Tests.PerftCounter.TestData;
using System.Collections.Concurrent;
using System.Linq;
using Xunit;

namespace Queene.Core.Tests.PerftCounter
{
    public class ParallelPerftTests : TestsBase
    {
        [Theory(DisplayName = "Should return correct results in parallel with and without transposition table")]
        [ClassData(typeof(PerftTestData))]
        public void ShouldReturnCorrectParallelResults(string fen, int ply, ulong expectedResult)
        {
            var perft = new ParallelPerft(CreateGame(fen));

            perft.RunInParallel(ply, 4).Should().Be(expectedResult);
            perft.RunInParallel(ply, 4, useTranspositionTable: true).Should().Be(expectedResult);
        }

        [Theory(DisplayName = "Should report every root move once with its node count")]
        [InlineData("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1", 1)]
        [InlineData("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1", 2)]
        [InlineData("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1", 3)]
        //some moves mate, so they have no replies
        [InlineData("6k1/5ppp/8/8/8/8/8/R3K3 w - - 0 1", 3)]
        public void ShouldReportEveryRootMove(string fen, int depth)
        {
            var game = CreateGame(fen);
            var board = game.CloneBoard();
            var expected = board.GenerateMoves().Select(move =>
            {
                var extMove = board.MakeMove(move);
                var nodes = depth > 1 ? new Perft(board).Run(depth - 1) : 1;
                board.UnmakeMove(extMove);
                return (move.ToString(), nodes);
            }).ToList();
            var reported = new ConcurrentBag<(string, ulong)>();
            var perft = new ParallelPerft(game);
            perft.OnPrintResults += (move, count) => reported.Add((move, count));

            var total = perft.RunInParallel(depth, 4);

            reported.Should().BeEquivalentTo(expected);
            total.Should().Be((ulong)expected.Sum(e => (long)e.Item2));
        }

        [Fact(DisplayName = "Should find only the stored position and depth in transposition table")]
        public void ShouldFindOnlyStoredPositionAndDepth()
        {
            var table = new PerftTranspositionTable(4);

            table.Store(0x123, 5, 1000);

            table.TryGet(0x123, 5, out var nodes).Should().BeTrue();
            nodes.Should().Be(1000);
            table.TryGet(0x123, 4, out _).Should().BeFalse();
            table.TryGet(0x133, 5, out _).Should().BeFalse(); //same slot, other position
        }

        private IQueeneGame CreateGame(string fen)
        {
            Board CreateBoard()
            {
                var board = new Board(_bitBoardContextConverter, _zorbistHash);
                board.NewGame(fen);
                return board;
            }

            var game = new Mock<IQueeneGame>();
            game.Setup(g => g.GenerateMoves(It.IsAny<Enums.MoveGenerationTypeEnum>())).Returns(() => CreateBoard().GenerateMoves());
            game.Setup(g => g.CloneBoard()).Returns(CreateBoard);

            return game.Object;
        }
    }
}
