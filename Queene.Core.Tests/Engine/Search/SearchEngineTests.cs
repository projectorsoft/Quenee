using FluentAssertions;
using Queene.Core.Engine.Search;
using Queene.Core.MovesGenerating;
using Queene.Core.MovesGenerating.Hashing;
using Queene.Core.Fen;
using Queene.Core.Tests.MoveGenerating;
using Moq;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace Queene.Core.Tests.Engine.Search
{
    public class SearchEngineTests : TestsBase
    {
        [Fact]
        public void SearchShouldReturnNoPrincipalVariationAtCheckmate()
        {
            _bitBoard.SetupBoard(Queene.Core.Fen.FenHelper.CreateBoardState("7k/6Q1/6K1/8/8/8/8/8 b - - 0 1"));

            var board = new Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame("7k/6Q1/6K1/8/8/8/8/8 b - - 0 1");
            var search = new SearchEngine(board, 2);

            var result = search.Run(-SearchEngine.Infinity, SearchEngine.Infinity, 2);

            result.Item2.Should().BeEmpty();
        }

        [Fact]
        public void SearchShouldReturnNoPrincipalVariationAtStalemate()
        {
            _bitBoard.SetupBoard(Queene.Core.Fen.FenHelper.CreateBoardState("7k/5Q2/6K1/8/8/8/8/8 b - - 0 1"));

            var board = new Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame("7k/5Q2/6K1/8/8/8/8/8 b - - 0 1");
            var search = new SearchEngine(board, 2);

            var result = search.Run(-SearchEngine.Infinity, SearchEngine.Infinity, 2);

            result.Item2.Should().BeEmpty();
        }

        [Fact]
        public void HorizonSearchShouldRecognizeCheckmateAndStalemate()
        {
            var checkmateBoard = new Board(_bitBoardContextConverter, _zorbistHash);
            checkmateBoard.NewGame("7k/6Q1/6K1/8/8/8/8/8 b - - 0 1");
            var checkmate = new SearchEngine(checkmateBoard, 0).Run(
                -SearchEngine.Infinity, SearchEngine.Infinity, 0);

            checkmate.Item1.Should().BeLessThan(-SearchEngine.Infinity + 100);
            checkmate.Item2.Should().BeEmpty();

            var stalemateBoard = new Board(_bitBoardContextConverter, _zorbistHash);
            stalemateBoard.NewGame("7k/5Q2/6K1/8/8/8/8/8 b - - 0 1");
            var stalemate = new SearchEngine(stalemateBoard, 0).Run(
                -SearchEngine.Infinity, SearchEngine.Infinity, 0);

            stalemate.Item1.Should().Be(0);
            stalemate.Item2.Should().BeEmpty();
        }

        [Fact]
        public void HorizonSearchShouldCountOnlyQuiescenceNodesAndAvoidDuplicateMoveLists()
        {
            var board = new Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame(FenHelper.FEN_INITIAL_START_POSITION);
            var search = new SearchEngine(board, 0);

            search.Run(-SearchEngine.Infinity, SearchEngine.Infinity, 0);

            search.Stats.NodesSearched.Should().Be(0);
            search.Stats.QuiescenceNodesSearched.Should().Be(1);
            search.Stats.TotalNodesSearched.Should().Be(1);
            search.Stats.MovesGenerated.Should().Be(20);
        }

        [Fact]
        public void BoardShouldReuseCallerProvidedMoveBuffer()
        {
            var board = new Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame(FenHelper.FEN_INITIAL_START_POSITION);
            var expected = board.GenerateMoves();
            var buffer = new Queene.Core.Models.Move[128];

            var actualBuffer = board.GenerateMoves(buffer, out var count);

            actualBuffer.Should().BeSameAs(buffer);
            count.Should().Be(expected.Length);
            actualBuffer.Take(count).Should().BeEquivalentTo(expected);
        }

        [Fact]
        public void SearchShouldFindMateInOne()
        {
            var board = new Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame("7k/5Q2/6K1/8/8/8/8/8 w - - 0 1");
            var search = new SearchEngine(board, 1);

            var result = search.Run(-SearchEngine.Infinity, SearchEngine.Infinity, 1);

            result.Item2.Should().NotBeEmpty();
            result.Item1.Should().BeGreaterThan(SearchEngine.Infinity - 100);
        }

        [Fact]
        public void SearchShouldCompleteAtDepthFiveFromInitialPosition()
        {
            var board = new Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame(FenHelper.FEN_INITIAL_START_POSITION);
            var search = new SearchEngine(board, 5);

            var result = search.Run(-SearchEngine.Infinity, SearchEngine.Infinity, 5);

            result.Item2.Should().NotBeEmpty();
        }

        [Fact]
        public void MoveOrderingShouldPreferCapturesOverQuietMoves()
        {
            var board = new Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame("7k/8/8/4r3/3Q4/8/8/K7 w - - 0 1");
            var moves = board.GenerateMoves();
            var quietMove = moves.First(move => MoveOrdering.IsQuiet(move, board.BoardContext));
            var heuristics = new SearchHeuristics();
            heuristics.RecordQuietCutoff(quietMove, board.BoardContext, 0, 3);

            MoveOrdering.SelectNextMove(moves, 0, board.BoardContext, default, heuristics, 0);

            var firstMove = new Queene.Core.Models.ExtendedMove(moves[0], board.BoardContext);
            firstMove.Captured.HasValue.Should().BeTrue();
            firstMove.Captured.Value.Should().Be(Queene.Core.Enums.PieceTypeEnum.Rook);
        }

        [Fact]
        public void MoveOrderingShouldPreferKillerMovesOverOtherQuietMoves()
        {
            var board = new Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame(FenHelper.FEN_INITIAL_START_POSITION);
            var moves = board.GenerateMoves();
            var killer = moves.First(move => MoveOrdering.IsQuiet(move, board.BoardContext));
            var heuristics = new SearchHeuristics();

            heuristics.RecordQuietCutoff(killer, board.BoardContext, 3, 2);
            MoveOrdering.SelectNextMove(moves, 0, board.BoardContext, default, heuristics, 3);

            moves[0].Should().Be(killer);
            heuristics.GetKillerMove(3, 0).Should().Be(killer);
        }

        [Fact]
        public void SearchHeuristicsShouldRetainTwoKillerMovesPerPly()
        {
            var board = new Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame(FenHelper.FEN_INITIAL_START_POSITION);
            var moves = board.GenerateMoves().Where(move => MoveOrdering.IsQuiet(move, board.BoardContext)).Take(2).ToArray();
            var heuristics = new SearchHeuristics();

            heuristics.RecordQuietCutoff(moves[0], board.BoardContext, 5, 2);
            heuristics.RecordQuietCutoff(moves[1], board.BoardContext, 5, 2);

            heuristics.GetKillerMove(5, 0).Should().Be(moves[1]);
            heuristics.GetKillerMove(5, 1).Should().Be(moves[0]);
        }

        [Fact]
        public void MoveOrderingShouldUseHistoryForQuietMovesAfterKillerMoves()
        {
            var board = new Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame(FenHelper.FEN_INITIAL_START_POSITION);
            var moves = board.GenerateMoves();
            var rewardedMove = moves.First(move => MoveOrdering.IsQuiet(move, board.BoardContext));
            var penalizedMove = moves.First(move => move != rewardedMove && MoveOrdering.IsQuiet(move, board.BoardContext));
            var heuristics = new SearchHeuristics();

            heuristics.RecordQuietCutoff(rewardedMove, board.BoardContext, 2, 3);
            heuristics.RecordQuietFailure(penalizedMove, board.BoardContext, 3);
            MoveOrdering.SelectNextMove(moves, 0, board.BoardContext, default, heuristics, 4);

            moves[0].Should().Be(rewardedMove);
            heuristics.GetHistoryScore(rewardedMove, board.BoardContext).Should().BeGreaterThan(
                heuristics.GetHistoryScore(penalizedMove, board.BoardContext));
        }

        [Fact]
        public void MoveOrderingShouldPreferHashMoveAheadOfCaptures()
        {
            var board = new Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame("7k/8/8/4r3/3Q4/8/8/K7 w - - 0 1");
            var moves = board.GenerateMoves();
            var hashMove = moves.First(move => MoveOrdering.IsQuiet(move, board.BoardContext));

            MoveOrdering.SelectNextMove(moves, 0, board.BoardContext, default, hashMove: hashMove);

            moves[0].Should().Be(hashMove);
        }

        [Fact]
        public void StaticExchangeEvaluationShouldReflectWinningAndLosingCaptures()
        {
            var winningBoard = new Board(_bitBoardContextConverter, _zorbistHash);
            winningBoard.NewGame("7k/8/8/4r3/3Q4/8/8/K7 w - - 0 1");
            var winningCapture = winningBoard.GenerateMoves().Single(move =>
                !MoveOrdering.IsQuiet(move, winningBoard.BoardContext));

            MoveOrdering.StaticExchangeEvaluation(winningCapture, winningBoard.BoardContext).Should().Be(500);

            var losingBoard = new Board(_bitBoardContextConverter, _zorbistHash);
            losingBoard.NewGame("7k/8/3p4/4r3/3Q4/8/8/K7 w - - 0 1");
            var losingCapture = losingBoard.GenerateMoves().Single(move =>
                new Queene.Core.Models.ExtendedMove(move, losingBoard.BoardContext).Captured
                    == Queene.Core.Enums.PieceTypeEnum.Rook);

            MoveOrdering.StaticExchangeEvaluation(losingCapture, losingBoard.BoardContext).Should().Be(-400);

            var enPassantBoard = new Board(_bitBoardContextConverter, _zorbistHash);
            enPassantBoard.NewGame("7k/8/8/3pP3/8/8/8/K7 w - d6 0 1");
            var enPassantCapture = enPassantBoard.GenerateMoves().Single(move => move.IsEnPassantMove());

            MoveOrdering.StaticExchangeEvaluation(enPassantCapture, enPassantBoard.BoardContext).Should().Be(100);
        }

        [Fact]
        public void MoveOrderingShouldPreservePreferredPvMoveAheadOfCaptures()
        {
            var board = new Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame("7k/8/8/4r3/3Q4/8/8/K7 w - - 0 1");
            var moves = board.GenerateMoves();
            var preferredMove = moves.First(move =>
                !new Queene.Core.Models.ExtendedMove(move, board.BoardContext).Captured.HasValue);
            var hashMove = moves.First(move => !MoveOrdering.IsQuiet(move, board.BoardContext));

            MoveOrdering.SelectNextMove(moves, 0, board.BoardContext, preferredMove,
                moveCount: moves.Length, hashMove: hashMove);

            moves[0].Should().Be(preferredMove);
        }

        [Fact]
        public void RootSearchShouldUseSharedAlphaAndReuseEachCandidatesPreviousPv()
        {
            var rootBoard = new Board(_bitBoardContextConverter, _zorbistHash);
            rootBoard.NewGame(FenHelper.FEN_INITIAL_START_POSITION);
            var legalMoves = rootBoard.GenerateMoves();
            var game = new Mock<Queene.Core.IQueeneGame>();
            game.Setup(value => value.GenerateMoves(It.IsAny<Queene.Core.Enums.MoveGenerationTypeEnum>()))
                .Returns(legalMoves);
            game.Setup(value => value.CloneBoard()).Returns(() =>
            {
                var clone = new Board(_bitBoardContextConverter, _zorbistHash);
                clone.NewGame(FenHelper.FEN_INITIAL_START_POSITION);
                return clone;
            });

            var search = new ParallelSearch(game.Object);
            var reportedMoves = 0;
            search.OnPrintResults += (_, _, _) => reportedMoves++;

            var bestMove = search.RunRootSearch(3);

            legalMoves.Should().Contain(move => move == bestMove.Move);
            search.Stats.SearchIterations.Should().Be(3);
            search.Stats.PV.Should().NotBeEmpty();
            search.Stats.PV[0].Move.Should().Be(bestMove.Move);
            search.Stats.TotalNodesSearched.Should().BeGreaterThan(0);
            search.Stats.TotalNodesSearched.Should().Be(
                search.Stats.NodesSearched + search.Stats.QuiescenceNodesSearched);
            reportedMoves.Should().Be(legalMoves.Length);
            game.Verify(value => value.CloneBoard(), Times.Once);
        }

        [Fact]
        public void RootSearchShouldReportExactScoresForEveryMoveAtRequestedDepth()
        {
            const int depth = 2;
            var rootBoard = new Board(_bitBoardContextConverter, _zorbistHash);
            rootBoard.NewGame(FenHelper.FEN_INITIAL_START_POSITION);
            var rootMoves = rootBoard.GenerateMoves();
            var expectedScores = new System.Collections.Generic.Dictionary<string, int>();

            foreach (var move in rootMoves)
            {
                SearchTranspositionTable.Init(12);
                var childBoard = new Board(_bitBoardContextConverter, _zorbistHash);
                childBoard.NewGame(FenHelper.FEN_INITIAL_START_POSITION);
                var rootMove = childBoard.MakeMove(move);
                var childSearch = new SearchEngine(childBoard, depth - 1);
                expectedScores[rootMove.ToString()] = -childSearch.RunFixedDepth(
                    -SearchEngine.Infinity, SearchEngine.Infinity, depth - 1).Item1;
            }

            SearchTranspositionTable.Init(12);
            var game = new Mock<Queene.Core.IQueeneGame>();
            game.Setup(value => value.GenerateMoves(It.IsAny<Queene.Core.Enums.MoveGenerationTypeEnum>()))
                .Returns(rootMoves);
            game.Setup(value => value.CloneBoard()).Returns(() =>
            {
                var clone = new Board(_bitBoardContextConverter, _zorbistHash);
                clone.NewGame(FenHelper.FEN_INITIAL_START_POSITION);
                return clone;
            });

            var search = new ParallelSearch(game.Object);
            var reportedScores = new System.Collections.Generic.Dictionary<string, long>();
            search.OnPrintResults += (move, score, _) => reportedScores[move] = score;

            search.RunRootSearch(depth);

            reportedScores.Should().HaveCount(rootMoves.Length);
            foreach (var expected in expectedScores)
                reportedScores[expected.Key].Should().Be(expected.Value);
        }

        [Fact]
        public void SharedAlphaRootSearchShouldStayWithinSeventyFivePercentOfIndependentSearchNodeCount()
        {
            const int depth = 3;
            SearchTranspositionTable.Init(12);
            var baselineBoard = new Board(_bitBoardContextConverter, _zorbistHash);
            baselineBoard.NewGame(FenHelper.FEN_INITIAL_START_POSITION);
            var rootMoves = baselineBoard.GenerateMoves();
            long independentNodes = 0;
            var independentBestScore = -SearchEngine.Infinity;

            for (var iterationDepth = 1; iterationDepth <= depth; iterationDepth++)
            {
                foreach (var move in rootMoves)
                {
                    var childBoard = new Board(_bitBoardContextConverter, _zorbistHash);
                    childBoard.NewGame(FenHelper.FEN_INITIAL_START_POSITION);
                    childBoard.MakeMove(move);
                    var childSearch = new SearchEngine(childBoard, iterationDepth - 1);
                    var result = childSearch.RunFixedDepth(-SearchEngine.Infinity,
                        SearchEngine.Infinity, iterationDepth - 1);
                    independentNodes += childSearch.Stats.TotalNodesSearched;
                    if (iterationDepth == depth && -result.Item1 > independentBestScore)
                        independentBestScore = -result.Item1;
                }
            }

            SearchTranspositionTable.Init(12);
            var game = new Mock<Queene.Core.IQueeneGame>();
            game.Setup(value => value.GenerateMoves(It.IsAny<Queene.Core.Enums.MoveGenerationTypeEnum>()))
                .Returns(rootMoves);
            game.Setup(value => value.CloneBoard()).Returns(() =>
            {
                var clone = new Board(_bitBoardContextConverter, _zorbistHash);
                clone.NewGame(FenHelper.FEN_INITIAL_START_POSITION);
                return clone;
            });

            var sharedAlphaSearch = new ParallelSearch(game.Object);
            var bestMove = sharedAlphaSearch.RunRootSearch(depth);

            bestMove.Value.Should().Be(independentBestScore);
            sharedAlphaSearch.Stats.TotalNodesSearched.Should()
                .BeLessThan((long)(independentNodes * 1.75));
        }

        [Fact]
        public void PrincipalVariationSearchShouldMatchFullWindowScoreAndTrackResearches()
        {
            const int depth = 4;
            SearchTranspositionTable.Init(12);
            var baselineBoard = new Board(_bitBoardContextConverter, _zorbistHash);
            baselineBoard.NewGame(FenHelper.FEN_INITIAL_START_POSITION);
            var baselineSearch = new SearchEngine(baselineBoard, depth, new SearchHeuristics(), false);
            var baselineResult = baselineSearch.RunFixedDepth(
                -SearchEngine.Infinity, SearchEngine.Infinity, depth);

            SearchTranspositionTable.Init(12);
            var pvsBoard = new Board(_bitBoardContextConverter, _zorbistHash);
            pvsBoard.NewGame(FenHelper.FEN_INITIAL_START_POSITION);
            var pvsSearch = new SearchEngine(pvsBoard, depth, new SearchHeuristics(), true);
            var pvsResult = pvsSearch.RunFixedDepth(
                -SearchEngine.Infinity, SearchEngine.Infinity, depth);

            pvsResult.Item1.Should().Be(baselineResult.Item1);
            pvsResult.Item2.Should().NotBeEmpty();
            pvsSearch.Stats.PvsResearches.Should().BeGreaterThan(0);
        }

        [Fact]
        public void RootSearchShouldReturnNoMoveForInsufficientMaterial()
        {
            var board = new Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame("4k3/8/8/8/8/8/8/3BK3 w - - 0 1");
            var game = new Mock<Queene.Core.IQueeneGame>();
            game.Setup(value => value.CloneBoard()).Returns(board);
            var search = new ParallelSearch(game.Object);

            var bestMove = search.RunRootSearch(3);

            bestMove.Move.IsNullMove().Should().BeTrue();
            game.Verify(value => value.GenerateMoves(It.IsAny<Queene.Core.Enums.MoveGenerationTypeEnum>()), Times.Never);
        }

        [Fact]
        public void SearchShouldRecordBaselineNodeAndCutoffCounters()
        {
            var board = new Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame(FenHelper.FEN_INITIAL_START_POSITION);
            var search = new SearchEngine(board, 1);

            search.Run(-SearchEngine.Infinity, SearchEngine.Infinity, 1);

            search.Stats.NodesSearched.Should().BeGreaterThan(0);
            search.Stats.QuiescenceNodesSearched.Should().BeGreaterThan(0);
            search.Stats.TotalNodesSearched.Should().Be(search.Stats.NodesSearched + search.Stats.QuiescenceNodesSearched);
            search.Stats.MovesGenerated.Should().BeGreaterThan(0);
        }

        [Fact]
        public void FixedDepthSearchShouldNotRepeatShallowerIterations()
        {
            var board = new Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame(FenHelper.FEN_INITIAL_START_POSITION);
            var search = new SearchEngine(board, 3);

            var result = search.RunFixedDepth(-SearchEngine.Infinity, SearchEngine.Infinity, 3);

            result.Item2.Should().NotBeEmpty();
            search.Stats.SearchIterations.Should().Be(0);
            search.Stats.NodesSearched.Should().BeGreaterThan(0);
        }

        [Fact]
        public void SearchShouldIterateThroughEveryDepthAndKeepTheLastPv()
        {
            var board = new Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame(FenHelper.FEN_INITIAL_START_POSITION);
            var search = new SearchEngine(board, 2);

            var result = search.Run(-SearchEngine.Infinity, SearchEngine.Infinity, 2);

            search.Stats.SearchIterations.Should().Be(2);
            search.Stats.PV.Should().Equal(result.Item2);
            result.Item2.Should().NotBeEmpty();
        }

        [Fact]
        public void SearchShouldReuseTranspositionTableBoundsWithoutChangingTheScore()
        {
            SearchTranspositionTable.Init(10);
            var board = new Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame(FenHelper.FEN_INITIAL_START_POSITION);
            var rootHash = board.BoardContext.Hash;
            var firstSearch = new SearchEngine(board, 2);
            var firstResult = firstSearch.Run(-SearchEngine.Infinity, SearchEngine.Infinity, 2);
            SearchTranspositionTable.TryGetBestMove(rootHash, out var storedRootMove).Should().BeTrue();
            storedRootMove.IsValidMove().Should().BeTrue();
            board.BoardContext.Hash.Should().Be(rootHash);

            var secondSearch = new SearchEngine(board, 2);
            var secondResult = secondSearch.Run(-SearchEngine.Infinity, SearchEngine.Infinity, 2);

            secondResult.Item1.Should().Be(firstResult.Item1);
            secondResult.Item2.Should().NotBeEmpty();
            secondSearch.Stats.TranspositionTableHits.Should().BeGreaterThan(0);
            secondSearch.Stats.TranspositionTableCutoffs.Should().BeGreaterThan(0);
        }

        [Fact]
        public void TranspositionTableShouldNormalizeMateScoresAcrossPly()
        {
            SearchTranspositionTable.Init(4);
            var key = 123456789UL;
            var storedScore = SearchEngine.Infinity - 5;
            var move = new Queene.Core.Models.Move(8, 16, Queene.Core.Enums.MoveTypeEnum.Move);

            SearchTranspositionTable.Store(key, 5, storedScore,
                SearchTranspositionTable.FlagExact, move, 5);
            var hit = SearchTranspositionTable.TryProbe(key, 5, -SearchEngine.Infinity,
                SearchEngine.Infinity, 2, out var score, out var bestMove, out var canCutoff);

            hit.Should().BeTrue();
            canCutoff.Should().BeTrue();
            score.Should().Be(SearchEngine.Infinity - 2);
            bestMove.Should().Be(move);
        }

        [Fact]
        public void TranspositionTableShouldApplyBoundsOnlyWhenTheyCutOff()
        {
            SearchTranspositionTable.Init(4);
            var key = 987654321UL;
            var move = new Queene.Core.Models.Move(8, 16, Queene.Core.Enums.MoveTypeEnum.Move);
            SearchTranspositionTable.Store(key, 4, 25,
                SearchTranspositionTable.FlagLower, move);

            var hit = SearchTranspositionTable.TryProbe(key, 3, 0, 20, 0,
                out var score, out var bestMove, out var canCutoff);
            hit.Should().BeTrue();
            canCutoff.Should().BeTrue();
            score.Should().Be(25);
            bestMove.Should().Be(move);

            hit = SearchTranspositionTable.TryProbe(key, 3, 0, 30, 0,
                out score, out bestMove, out canCutoff);
            hit.Should().BeTrue();
            canCutoff.Should().BeFalse();
            bestMove.Should().Be(move);

            const ulong upperBoundKey = 987654322UL;
            SearchTranspositionTable.Store(upperBoundKey, 4, 25,
                SearchTranspositionTable.FlagUpper, move);

            hit = SearchTranspositionTable.TryProbe(upperBoundKey, 3, 30, 40, 0,
                out score, out bestMove, out canCutoff);
            hit.Should().BeTrue();
            canCutoff.Should().BeTrue();
            score.Should().Be(25);
            bestMove.Should().Be(move);

            hit = SearchTranspositionTable.TryProbe(upperBoundKey, 3, 20, 40, 0,
                out score, out bestMove, out canCutoff);
            hit.Should().BeTrue();
            canCutoff.Should().BeFalse();
        }

        [Fact]
        public void TranspositionTableShouldKeepTheDeepestConcurrentEntry()
        {
            SearchTranspositionTable.Init(8);
            const ulong key = 246813579UL;
            var move = new Queene.Core.Models.Move(8, 16, Queene.Core.Enums.MoveTypeEnum.Move);

            Parallel.For(1, 33, depth => SearchTranspositionTable.Store(
                key, depth, depth, SearchTranspositionTable.FlagExact, move));

            var hit = SearchTranspositionTable.TryProbe(key, 32, -SearchEngine.Infinity,
                SearchEngine.Infinity, 0, out var score, out var bestMove, out var canCutoff);

            hit.Should().BeTrue();
            canCutoff.Should().BeTrue();
            score.Should().Be(32);
            bestMove.Should().Be(move);
        }

    }
}
