using FluentAssertions;
using Queene.Core.Engine.Search;
using Queene.Core.Enums;
using Queene.Core.Models;
using Queene.Core.Tests.MoveGenerating;
using Xunit;

namespace Queene.Core.Tests.Engine
{
    public class TranspositionTableTests : TestsBase
    {
        private const int Infinity = SearchEngine.Infinity;

        [Theory(DisplayName = "Should return stored entry")]
        [InlineData(0, 1, BoundType.Exact)]
        [InlineData(-320, 7, BoundType.Lower)]
        [InlineData(Infinity, 32, BoundType.Upper)]
        [InlineData(-Infinity, 3, BoundType.Exact)]
        public void ShouldReturnStoredEntry(int score, int depth, BoundType bound)
        {
            var table = new TranspositionTable(4);
            var entry = new TranspositionEntry(score, depth, bound, new Move(52, 60, MoveTypeEnum.Promotion, PieceTypeEnum.Queen));

            table.Store(0x123, entry);

            table.TryGet(0x123, out var found).Should().BeTrue();
            found.Should().Be(entry);
        }

        [Fact(DisplayName = "Should find only stored position and replace older entry")]
        public void ShouldFindOnlyStoredPosition()
        {
            var table = new TranspositionTable(4);

            table.TryGet(0, out _).Should().BeFalse();

            table.Store(0x123, new TranspositionEntry(1, 5, BoundType.Exact, default));
            table.TryGet(0x133, out _).Should().BeFalse(); //same slot, other position

            table.Store(0x133, new TranspositionEntry(2, 1, BoundType.Exact, default));
            table.TryGet(0x123, out _).Should().BeFalse();
            table.TryGet(0x133, out var found).Should().BeTrue();
            found.BestMove.IsNullMove().Should().BeTrue();
        }

        [Theory(DisplayName = "Should find the same score with and without the table")]
        [InlineData("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", 4)]
        [InlineData("8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1", 5)]
        [InlineData("4k3/8/8/8/8/8/4P3/4K3 w - - 0 1", 7)]
        [InlineData("6k1/5ppp/8/8/8/8/8/R3K3 w - - 0 1", 3)]
        [InlineData("7k/8/8/8/8/8/R7/1R4K1 w - - 0 1", 5)] //mate in two
        public void ShouldFindTheSameScore(string fen, int depth)
        {
            var expected = Search(fen, depth, null).Item1;

            var table = new TranspositionTable();
            var (score, pv) = Search(fen, depth, table);

            score.Should().Be(expected);
            pv.Should().NotBeEmpty();
            Search(fen, depth, table).Item1.Should().Be(expected, "the filled table has to give the same result");
        }

        [Fact(DisplayName = "Should store mate distance counted from the stored position")]
        public void ShouldAdjustMateScore()
        {
            const string fen = "7k/8/8/8/8/8/R7/1R4K1 w - - 0 1";
            var table = new TranspositionTable();

            var (score, pv) = Search(fen, 5, table);
            score.Should().Be(Infinity - 3);

            //two plies further the same mate is only one half move away
            var board = CreateBoard(fen);
            board.MakeMove(pv[0]);
            board.MakeMove(pv[1]);

            table.TryGet(board.BoardContext.Hash, out var entry).Should().BeTrue();
            entry.Score.Should().Be(Infinity - 1);
        }

        private (int, Move[]) Search(string fen, int depth, TranspositionTable table)
        {
            //late move reductions make the score depend on what the table already holds
            var search = new SearchEngine(CreateBoard(fen), depth, table, useReductions: false);
            var score = search.Run(-Infinity, Infinity, depth);

            return (score, search.PrincipalVariation.ToArray());
        }

        private Board CreateBoard(string fen)
        {
            var board = new Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame(fen);

            return board;
        }
    }
}
