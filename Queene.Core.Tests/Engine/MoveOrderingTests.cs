using FluentAssertions;
using Queene.Core.Engine.Search;
using Queene.Core.Engine.Search.Evaluation;
using Queene.Core.Enums;
using Queene.Core.Models;
using Queene.Core.Tests.MoveGenerating;
using System;
using System.Linq;
using Xunit;

namespace Queene.Core.Tests.Engine
{
    public class MoveOrderingTests : TestsBase
    {
        [Theory(DisplayName = "Should order captures by victim and then by attacker")]
        //pawn, knight and queen can take the queen on d5, the queen could also take the rook on h5, but that loses the queen
        [InlineData("4k3/8/8/3q3r/4P3/2N5/8/3QK3 w - - 0 1", "E4-D5 C3-D5 D1-D5")]
        //en passant takes a pawn
        [InlineData("4k3/8/8/3pP3/8/8/8/4K3 w - d6 0 1", "E5-D6")]
        //the king is the most valuable attacker
        [InlineData("4k3/8/8/8/8/8/3pP3/3K4 w - - 0 1", "D1-D2")]
        public void ShouldOrderCaptures(string fen, string expected)
        {
            var board = CreateBoard(fen);

            var captures = Ordered(board, board.GenerateMoves(MoveGenerationTypeEnum.OnlyCaptures));

            string.Join(" ", captures.Select(m => m.ToString())).Should().StartWith(expected);
        }

        [Fact(DisplayName = "Should put queen promotion first and other promotions after quiet moves")]
        public void ShouldOrderPromotions()
        {
            var board = CreateBoard("4k3/P7/8/8/8/8/8/4K3 w - - 0 1");

            var moves = Ordered(board, board.GenerateMoves());

            moves[0].GetPromotionPieceType().Should().Be(PieceTypeEnum.Queen);
            moves.TakeLast(3).Should().OnlyContain(m => m.IsPromotionMove() && m.GetPromotionPieceType() != PieceTypeEnum.Queen);
        }

        [Fact(DisplayName = "Should keep every move while picking")]
        public void ShouldKeepEveryMove()
        {
            var board = CreateBoard("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1");
            var moves = board.GenerateMoves();

            Ordered(board, moves).Should().BeEquivalentTo(moves);
        }

        [Fact(DisplayName = "Should put the hash move first")]
        public void ShouldOrderHashMoveFirst()
        {
            var board = CreateBoard("4k3/8/8/3q3r/4P3/2N5/8/3QK3 w - - 0 1");
            var moves = board.GenerateMoves();
            var hashMove = moves.First(m => m.ToString() == "E1-F2");
            var scores = new int[moves.Length];

            MoveOrdering.ScoreMoves(board.BoardContext, moves, scores, hashMove);

            MoveOrdering.PickBest(moves, scores, 0).Should().Be(hashMove);
            MoveOrdering.PickBest(moves, scores, 1).ToString().Should().Be("E4-D5");
        }

        [Theory(DisplayName = "Should not change the result of the main search")]
        [InlineData("4k3/8/8/3q3r/4P3/2N5/8/3QK3 w - - 0 1", 3)]
        [InlineData("4k3/8/2p5/3p4/2B1N3/8/8/3RK3 w - - 0 1", 3)]
        [InlineData("4k3/1P6/8/2n5/8/8/6p1/4K2R w - - 0 1", 3)]
        [InlineData("8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1", 3)]
        [InlineData("7k/8/8/8/8/8/R7/1R4K1 w - - 0 1", 3)]
        public void ShouldNotChangeSearchResult(string fen, int depth)
        {
            var board = CreateBoard(fen);
            var expected = Reference(board, depth, depth);

            var (score, _) = new SearchEngine(board, depth).Run(-SearchEngine.Infinity, SearchEngine.Infinity, depth);

            score.Should().Be(expected);
        }

        //negamax without pruning and ordering
        private static int Reference(Board board, int depth, int initialDepth)
        {
            var ply = initialDepth - depth;

            if (depth == 0)
                return new QuiescenceSearch(board).Run(-SearchEngine.Infinity, SearchEngine.Infinity, ply).Item1;

            var moves = board.GenerateMoves();

            if (moves.Length == 0)
                return board.BoardContext.IsCheck ? -(SearchEngine.Infinity - ply) : 0;

            var best = -SearchEngine.Infinity;

            foreach (var move in moves)
            {
                var extMove = board.MakeMove(move);
                best = Math.Max(best, -Reference(board, depth - 1, initialDepth));
                board.UnmakeMove(extMove);
            }

            return best;
        }

        [Fact(DisplayName = "Should put killer moves after captures and before other quiet moves")]
        public void ShouldOrderKillerMoves()
        {
            var board = CreateBoard("4k3/8/8/3q3r/4P3/2N5/8/3QK3 w - - 0 1");
            var moves = board.GenerateMoves();
            Move Find(string name) => moves.First(m => m.ToString() == name);
            var killers = (Find("E1-F2"), Find("C3-B5"));

            var scores = new int[moves.Length];
            MoveOrdering.ScoreMoves(board.BoardContext, moves, scores, killers: killers);
            var ordered = Enumerable.Range(0, moves.Length).Select(i => MoveOrdering.PickBest(moves, scores, i).ToString()).ToList();

            ordered.Take(6).Should().Equal("E4-D5", "C3-D5", "D1-D5", "E1-F2", "C3-B5", "D1-H5");
        }

        [Fact(DisplayName = "Should keep two different newest killer moves of every ply")]
        public void ShouldKeepKillerMoves()
        {
            var killers = new KillerMoves(3);
            var first = new Move(1, 2, MoveTypeEnum.Move);
            var second = new Move(3, 4, MoveTypeEnum.Move);
            var third = new Move(5, 6, MoveTypeEnum.Move);

            killers.Add(1, first);
            killers.Add(1, first);
            Assert.Equal((first, default(Move)), killers.Get(1));

            killers.Add(1, second);
            Assert.Equal((second, first), killers.Get(1));

            killers.Add(1, third);
            Assert.Equal((third, second), killers.Get(1));
            Assert.Equal((default(Move), default(Move)), killers.Get(2));
        }

        [Fact(DisplayName = "Should order other quiet moves by history, after killer moves")]
        public void ShouldOrderByHistory()
        {
            var board = CreateBoard("4k3/8/8/3q3r/4P3/2N5/8/3QK3 w - - 0 1");
            var moves = board.GenerateMoves();
            Move Find(string name) => moves.First(m => m.ToString() == name);
            var player = board.BoardContext.Player.Current;
            var history = new HistoryTable();
            history.Add(player, Find("D1-D2"), 2);
            history.Add(player, Find("D1-C2"), 5);
            history.Add(player, Find("E4-D5"), 9); //captures keep their own order

            var scores = new int[moves.Length];
            MoveOrdering.ScoreMoves(board.BoardContext, moves, scores, killers: (Find("E1-F2"), default), history: history);
            var ordered = Enumerable.Range(0, moves.Length).Select(i => MoveOrdering.PickBest(moves, scores, i).ToString()).ToList();

            ordered.Take(7).Should().Equal("E4-D5", "C3-D5", "D1-D5", "E1-F2", "D1-H5", "D1-C2", "D1-D2");
        }

        [Fact(DisplayName = "Should add squared depth to history of the player and halve all scores at the limit")]
        public void ShouldKeepHistory()
        {
            var history = new HistoryTable();
            var move = new Move(1, 2, MoveTypeEnum.Move);
            var other = new Move(3, 4, MoveTypeEnum.Move);

            history.Add(0, move, 3);
            history.Add(0, move, 4);
            history.Get(0, move).Should().Be(25);
            history.Get(1, move).Should().Be(0);

            history.Add(0, other, 1024); //1024 * 1024 is above the limit
            history.Get(0, other).Should().Be(1024 * 1024 / 2);
            history.Get(0, move).Should().Be(12);
        }

        [Theory(DisplayName = "Should not change the result of quiescence search")]
        [InlineData("4k3/8/8/3q4/4P3/2N5/8/3QK2r w - - 0 1")]
        [InlineData("4k3/8/2p5/3p4/2B1N3/8/8/3RK3 w - - 0 1")]
        [InlineData("3rk3/8/8/3p4/4P3/8/3Q4/3RK3 b - - 0 1")]
        [InlineData("4k3/1P6/8/2n5/8/8/6p1/4K2R w - - 0 1")]
        [InlineData("4k3/8/8/3pP3/8/2n5/8/Q3K3 w - d6 0 1")]
        [InlineData("r3k3/1p6/2n5/3p4/4P3/2N5/1P6/R3K3 w - - 0 1")]
        public void ShouldNotChangeQuiescenceResult(string fen)
        {
            var board = CreateBoard(fen);
            var expected = Reference(board, 0);

            var (score, _) = new QuiescenceSearch(board).Run(-SearchEngine.Infinity, SearchEngine.Infinity);

            score.Should().Be(expected);
        }

        /// <summary>
        /// The same quiescence search without pruning and ordering
        /// </summary>
        private static int Reference(Board board, int ply)
        {
            var moves = board.GenerateMoves(MoveGenerationTypeEnum.OnlyCaptures);
            var searchEvasions = board.BoardContext.IsCheck && ply == 0;

            if (searchEvasions)
                moves = board.GenerateMoves();

            if (moves.Length == 0 && (searchEvasions || board.CountMoves() == 0))
                return board.BoardContext.IsCheck ? -(SearchEngine.Infinity - ply) : 0;

            var best = searchEvasions ? -SearchEngine.Infinity : Evaluation.Evaluate(board.BoardContext);

            foreach (var move in moves)
            {
                var extMove = board.MakeMove(move);
                best = Math.Max(best, -Reference(board, ply + 1));
                board.UnmakeMove(extMove);
            }

            return best;
        }

        private static Move[] Ordered(Board board, Move[] moves)
        {
            var ordered = moves.ToArray();
            var scores = new int[ordered.Length];
            MoveOrdering.ScoreMoves(board.BoardContext, ordered, scores);

            for (int i = 0; i < ordered.Length; i++)
                MoveOrdering.PickBest(ordered, scores, i);

            return ordered;
        }

        private Board CreateBoard(string fen)
        {
            var board = new Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame(fen);

            return board;
        }
    }
}
