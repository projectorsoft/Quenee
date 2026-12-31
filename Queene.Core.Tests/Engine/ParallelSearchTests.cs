using FluentAssertions;
using Moq;
using Queene.Core.Engine.Search;
using Queene.Core.Enums;
using Queene.Core.Models;
using Queene.Core.Tests.MoveGenerating;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Queene.Core.Tests.Engine
{
    public class ParallelSearchTests : TestsBase
    {
        private const string Start = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
        private const string Italian = "r1bqkbnr/pppp1ppp/2n5/4p3/2B1P3/5N2/PPPP1PPP/RNBQK2R b KQkq - 3 3";
        private const string Endgame = "8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1";
        private const string MateInTwo = "7k/8/8/8/8/8/R7/1R4K1 w - - 0 1";

        [Theory(DisplayName = "Should report the best score and bounds of worse moves")]
        [InlineData(Start, 1)]
        [InlineData(Start, 4)]
        [InlineData(Italian, 3)]
        [InlineData(Endgame, 4)]
        [InlineData(MateInTwo, 4)]
        public void ShouldReportScoresAndBounds(string fen, int depth)
        {
            var exact = FullWindowScores(fen, depth);
            var reported = new ConcurrentDictionary<string, (long Score, bool IsUpperBound)>();
            var search = new ParallelSearch(CreateGame(fen));
            search.OnPrintResults += (move, score, _, isUpperBound) => reported.TryAdd(move, (score, isUpperBound)).Should().BeTrue();

            var best = search.RunInParallel(depth, useTranspositionTable: false).Value;

            var bestScore = exact.Values.Max();
            best.Value.Should().Be(bestScore);
            exact[best.Move.ToString()].Should().Be(bestScore);
            reported.Keys.Should().BeEquivalentTo(exact.Keys);

            foreach (var (move, result) in reported)
                if (result.IsUpperBound)
                {
                    ((long)exact[move]).Should().BeLessOrEqualTo(result.Score);
                    result.Score.Should().BeLessThan(bestScore);
                }
                else
                    result.Score.Should().Be(exact[move], move);
        }

        [Theory(DisplayName = "Should choose the same move every time")]
        [InlineData(Start, 4)]
        [InlineData(Italian, 4)]
        public void ShouldChooseTheSameMove(string fen, int depth)
        {
            var search = new ParallelSearch(CreateGame(fen));

            Enumerable.Range(0, 10)
                .Select(_ => search.RunInParallel(depth, useTranspositionTable: false).Value.ToString())
                .Distinct()
                .Should().HaveCount(1);
        }

        [Theory(DisplayName = "Should find the same best score with transposition table")]
        [InlineData(Start, 4)]
        [InlineData(Endgame, 5)]
        [InlineData(MateInTwo, 5)]
        public void ShouldFindTheSameScoreWithTable(string fen, int depth)
        {
            var search = new ParallelSearch(CreateGame(fen));

            search.RunInParallel(depth).Value.Value.Should().Be(FullWindowScores(fen, depth).Values.Max());
        }

        //every root move searched on its own, with the full window
        private Dictionary<string, int> FullWindowScores(string fen, int depth)
        {
            var board = CreateBoard(fen);

            return board.GenerateMoves().ToDictionary(move => move.ToString(), move =>
            {
                var extMove = board.MakeMove(move);
                var (score, _) = new SearchEngine(board, depth - 1).Run(-SearchEngine.Infinity, SearchEngine.Infinity, depth - 1);
                board.UnmakeMove(extMove);

                return -score;
            });
        }

        private IQueeneGame CreateGame(string fen)
        {
            var game = new Mock<IQueeneGame>();
            game.Setup(g => g.GenerateMoves(It.IsAny<MoveGenerationTypeEnum>())).Returns(() => CreateBoard(fen).GenerateMoves());
            game.Setup(g => g.CloneBoard()).Returns(() => CreateBoard(fen));

            return game.Object;
        }

        private Board CreateBoard(string fen)
        {
            var board = new Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame(fen);

            return board;
        }
    }
}
