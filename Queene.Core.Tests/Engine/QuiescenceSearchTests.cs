using FluentAssertions;
using Queene.Core.Engine.Search;
using Queene.Core.Tests.MoveGenerating;
using Xunit;

namespace Queene.Core.Tests.Engine
{
    public class QuiescenceSearchTests : TestsBase
    {
        private const int Infinity = SearchEngine.Infinity;

        [Theory(DisplayName = "Should detect mate")]
        [InlineData("7k/6Q1/6K1/8/8/8/8/8 b - - 0 1", 0)]
        [InlineData("R5k1/5ppp/8/8/8/8/8/4K3 b - - 0 1", 3)]
        public void ShouldDetectMate(string fen, int ply)
        {
            var (score, pv) = Run(fen, ply);

            score.Should().Be(-(Infinity - ply));
            pv.Should().BeEmpty();
        }

        [Theory(DisplayName = "Should detect stalemate")]
        [InlineData(-Infinity, Infinity)]
        [InlineData(-Infinity, -10000)] //also when the material alone would cut off
        public void ShouldDetectStalemate(int alpha, int beta)
        {
            var board = CreateBoard("7k/5Q2/6K1/8/8/8/8/8 b - - 0 1");

            new QuiescenceSearch(board).Run(alpha, beta).Should().Be(0);
        }

        [Fact(DisplayName = "Should evaluate position with only quiet moves")]
        public void ShouldEvaluateQuietPosition()
        {
            Run("4k3/8/8/8/4P3/8/8/4K3 w - - 0 1", 0).Score.Should().Be(133); //with the isolated, passed pawn, which the enemy king is closer to
        }

        [Fact(DisplayName = "Should find mate by capture")]
        public void ShouldFindMateByCapture()
        {
            var (score, pv) = Run("4r1k1/5ppp/8/8/8/8/8/4R1K1 w - - 0 1", 0);

            score.Should().Be(Infinity - 1);
            pv.Should().HaveCount(1);
        }

        [Fact(DisplayName = "Should search quiet evasions when in check")]
        public void ShouldSearchEvasions()
        {
            //the knight forks king and queen, the material before the evasion favours white
            var (score, _) = Run("4k3/7p/8/8/8/8/2n5/Q3K3 w - - 0 1", 0);

            score.Should().BeNegative();
        }

        [Fact(DisplayName = "Should leave the board unchanged")]
        public void ShouldLeaveBoardUnchanged()
        {
            const string fen = "4k3/8/8/8/8/8/2n5/Q3K3 w - - 0 1";
            var board = CreateBoard(fen);
            var hash = board.BoardContext.Hash;

            new QuiescenceSearch(board).Run(-Infinity, Infinity);

            board.GetFen().Should().Be(fen);
            board.BoardContext.Hash.Should().Be(hash);
        }

        [Theory(DisplayName = "Should find mate in one with one ply search")]
        [InlineData("6k1/5ppp/8/8/8/8/8/R3K3 w - - 0 1")]
        [InlineData("r3k3/8/8/8/8/8/5PPP/6K1 b - - 0 1")]
        public void ShouldFindMateInOne(string fen)
        {
            var search = new SearchEngine(CreateBoard(fen), 1);

            search.Run(-Infinity, Infinity, 1).Should().Be(Infinity - 1);
        }

        private (int Score, Core.Models.Move[] Line) Run(string fen, int ply)
        {
            var table = new PrincipalVariationTable();
            var score = new QuiescenceSearch(CreateBoard(fen), pv: table).Run(-Infinity, Infinity, ply);

            return (score, table.Line(ply).ToArray());
        }

        private Board CreateBoard(string fen)
        {
            var board = new Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame(fen);

            return board;
        }
    }
}
