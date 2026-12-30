using FluentAssertions;
using Queene.Core.Engine.Search;
using Queene.Core.Engine.Search.Evaluation;
using Queene.Core.Fen;
using Queene.Core.Tests.MoveGenerating;
using System.Linq;
using Xunit;

namespace Queene.Core.Tests.Engine.Search
{
    public class EvaluationTests : TestsBase
    {
        [Theory]
        [InlineData(Queene.Core.Enums.PieceTypeEnum.Pawn, 100)]
        [InlineData(Queene.Core.Enums.PieceTypeEnum.Knight, 300)]
        [InlineData(Queene.Core.Enums.PieceTypeEnum.Bishop, 350)]
        [InlineData(Queene.Core.Enums.PieceTypeEnum.Rook, 500)]
        [InlineData(Queene.Core.Enums.PieceTypeEnum.Queen, 900)]
        public void MaterialPieceValuesShouldUseTheCentipawnScale(
            Queene.Core.Enums.PieceTypeEnum pieceType, int expectedValue)
        {
            MaterialEvaluation.GetPieceValue(pieceType).Should().Be(expectedValue);
        }

        [Fact]
        public void MakeAndUnmakeMoveShouldRestoreMaterialEvaluation()
        {
            var board = new Queene.Core.Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame(FenHelper.FEN_INITIAL_START_POSITION);
            var initialScore = Evaluation.Evaluate(board.BoardContext);
            var move = board.GenerateMoves()[0];

            var madeMove = board.MakeMove(move);
            board.UnmakeMove(madeMove);

            Evaluation.Evaluate(board.BoardContext).Should().Be(initialScore);
        }

        [Theory]
        [InlineData("7k/8/8/4r3/3Q4/8/8/K7 w - - 0 1", false)]
        [InlineData("4k3/P7/8/8/8/8/8/4K3 w - - 0 1", true)]
        public void CapturesAndPromotionsShouldMatchFreshMaterialEvaluation(string fen, bool promote)
        {
            var board = new Queene.Core.Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame(fen);
            var initialScore = Evaluation.Evaluate(board.BoardContext);
            var legalMoves = board.GenerateMoves();
            var move = legalMoves.First(candidate =>
            {
                var extended = new Queene.Core.Models.ExtendedMove(candidate, board.BoardContext);
                return promote
                    ? candidate.IsPromotionMove()
                        && candidate.GetPromotionPieceType() == Queene.Core.Enums.PieceTypeEnum.Queen
                    : extended.Captured.HasValue;
            });

            var madeMove = board.MakeMove(move);
            var movedBoard = new Queene.Core.Board(_bitBoardContextConverter, _zorbistHash);
            movedBoard.NewGame(board.GetFen());
            Evaluation.Evaluate(board.BoardContext).Should().Be(Evaluation.Evaluate(movedBoard.BoardContext));

            board.UnmakeMove(madeMove);
            Evaluation.Evaluate(board.BoardContext).Should().Be(initialScore);
        }

        [Fact]
        public void EnPassantShouldUpdateAndRestorePawnStructureEvaluation()
        {
            var board = new Queene.Core.Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame("rnbqkbnr/1pp1pppp/p7/3pP3/8/8/PPPP1PPP/RNBQKBNR w KQkq d6 0 3");
            var initialScore = Evaluation.Evaluate(board.BoardContext);
            var enPassantMove = board.GenerateMoves().Single(move => move.IsEnPassantMove());

            var madeMove = board.MakeMove(enPassantMove);
            var movedBoard = new Queene.Core.Board(_bitBoardContextConverter, _zorbistHash);
            movedBoard.NewGame(board.GetFen());
            Evaluation.Evaluate(board.BoardContext).Should().Be(Evaluation.Evaluate(movedBoard.BoardContext));

            board.UnmakeMove(madeMove);
            Evaluation.Evaluate(board.BoardContext).Should().Be(initialScore);
        }

        [Fact]
        public void InitialPositionShouldEvaluateAsEqual()
        {
            _bitBoard.SetupBoard(FenHelper.CreateBoardState("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1"));

            Evaluation.Evaluate(_bitBoard.Context).Should().Be(0);
        }

        [Fact]
        public void PieceSquareTablesShouldBeSymmetricForBothColors()
        {
            for (byte square = 0; square < 64; square++)
            {
                for (var pieceType = Queene.Core.Enums.PieceTypeEnum.Knight;
                    pieceType <= Queene.Core.Enums.PieceTypeEnum.King; pieceType++)
                {
                    PieceSquareEvaluation.GetValue(Queene.Core.Models.Player.White, pieceType, square, false)
                        .Should().Be(PieceSquareEvaluation.GetValue(Queene.Core.Models.Player.Black,
                            pieceType, (byte)(63 - square), false));
                    PieceSquareEvaluation.GetValue(Queene.Core.Models.Player.White, pieceType, square, true)
                        .Should().Be(PieceSquareEvaluation.GetValue(Queene.Core.Models.Player.Black,
                            pieceType, (byte)(63 - square), true));
                }
            }
        }

        [Fact]
        public void PieceSquareTablesShouldRewardAdvancedPawnsAndCentralKnights()
        {
            PieceSquareEvaluation.GetValue(Queene.Core.Models.Player.White,
                Queene.Core.Enums.PieceTypeEnum.Pawn, 48, false)
                .Should().BeGreaterThan(PieceSquareEvaluation.GetValue(Queene.Core.Models.Player.White,
                    Queene.Core.Enums.PieceTypeEnum.Pawn, 8, false));
            PieceSquareEvaluation.GetValue(Queene.Core.Models.Player.White,
                Queene.Core.Enums.PieceTypeEnum.Knight, 27, false)
                .Should().BeGreaterThan(PieceSquareEvaluation.GetValue(Queene.Core.Models.Player.White,
                    Queene.Core.Enums.PieceTypeEnum.Knight, 0, false));
        }

        [Fact]
        public void RookShouldReceiveOpenFileAndSeventhRankBonuses()
        {
            _bitBoard.SetupBoard(FenHelper.CreateBoardState("7k/8/8/8/R7/8/8/4K3 w - - 0 1"));
            var openFileScore = PieceSquareEvaluation.EvaluateRookBonuses(_bitBoard.Context, 24);

            _bitBoard.SetupBoard(FenHelper.CreateBoardState("7k/8/8/8/R7/8/P7/4K3 w - - 0 1"));
            var blockedFileScore = PieceSquareEvaluation.EvaluateRookBonuses(_bitBoard.Context, 24);
            openFileScore.Should().BeGreaterThan(blockedFileScore);

            _bitBoard.SetupBoard(FenHelper.CreateBoardState("7k/R7/8/8/8/8/8/4K3 w - - 0 1"));
            var seventhRankScore = PieceSquareEvaluation.EvaluateRookBonuses(_bitBoard.Context, 24);
            seventhRankScore.Should().BeGreaterThan(openFileScore);
        }

        [Fact]
        public void RookBonusesShouldReverseForColorMirroredPositions()
        {
            _bitBoard.SetupBoard(FenHelper.CreateBoardState("7k/R7/8/8/8/8/8/4K3 w - - 0 1"));
            var whiteRookScore = PieceSquareEvaluation.EvaluateRookBonuses(_bitBoard.Context, 24);

            _bitBoard.SetupBoard(FenHelper.CreateBoardState("3K4/8/8/8/8/8/7r/k7 w - - 0 1"));
            var blackRookScore = PieceSquareEvaluation.EvaluateRookBonuses(_bitBoard.Context, 24);

            whiteRookScore.Should().Be(-blackRookScore);
        }

        [Fact]
        public void RookMoveShouldUpdateEvaluationAndUnmakeShouldRestoreIt()
        {
            var board = new Queene.Core.Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame("7k/8/8/8/R7/8/8/4K3 w - - 0 1");
            var initialScore = Evaluation.Evaluate(board.BoardContext);
            var rookMove = board.GenerateMoves().Single(move =>
                move.GetFromSquare() == 31 && move.GetToSquare() == 55);

            var madeMove = board.MakeMove(rookMove);
            var freshBoard = new Queene.Core.Board(_bitBoardContextConverter, _zorbistHash);
            freshBoard.NewGame(board.GetFen());
            Evaluation.Evaluate(board.BoardContext).Should().Be(Evaluation.Evaluate(freshBoard.BoardContext));

            board.UnmakeMove(madeMove);
            Evaluation.Evaluate(board.BoardContext).Should().Be(initialScore);
        }

        [Fact]
        public void MobilityShouldRewardAdditionalReachableSquares()
        {
            _bitBoard.SetupBoard(FenHelper.CreateBoardState("4k3/8/8/8/3N4/8/8/4K3 w - - 0 1"));
            var openMobility = MobilityEvaluation.Evaluate(_bitBoard.Context, _bitBoard.Context.GamePhase);

            _bitBoard.SetupBoard(FenHelper.CreateBoardState("4k3/8/2P5/8/3N4/8/8/4K3 w - - 0 1"));
            var blockedMobility = MobilityEvaluation.Evaluate(_bitBoard.Context, _bitBoard.Context.GamePhase);

            openMobility.Should().BeGreaterThan(blockedMobility);
        }

        [Fact]
        public void MobilityShouldReverseForColorMirroredPositions()
        {
            _bitBoard.SetupBoard(FenHelper.CreateBoardState("4k3/8/8/8/3N4/8/8/4K3 w - - 0 1"));
            var whiteKnightMobility = MobilityEvaluation.Evaluate(_bitBoard.Context, _bitBoard.Context.GamePhase);

            _bitBoard.SetupBoard(FenHelper.CreateBoardState("4k3/8/8/3n4/8/8/8/4K3 w - - 0 1"));
            var blackKnightMobility = MobilityEvaluation.Evaluate(_bitBoard.Context, _bitBoard.Context.GamePhase);

            whiteKnightMobility.Should().Be(-blackKnightMobility);
        }

        [Fact]
        public void ConnectivityShouldRewardProtectedPieces()
        {
            _bitBoard.SetupBoard(FenHelper.CreateBoardState("4k3/8/8/8/3N4/4P3/8/4K3 w - - 0 1"));
            var protectedScore = ConnectivityEvaluation.Evaluate(_bitBoard.Context);

            _bitBoard.SetupBoard(FenHelper.CreateBoardState("4k3/8/8/8/3NP3/8/8/4K3 w - - 0 1"));
            var looseScore = ConnectivityEvaluation.Evaluate(_bitBoard.Context);

            protectedScore.Should().BeGreaterThan(looseScore);
        }

        [Fact]
        public void ConnectivityShouldReverseForColorMirroredPositions()
        {
            _bitBoard.SetupBoard(FenHelper.CreateBoardState("4k3/8/8/8/3N4/4P3/8/4K3 w - - 0 1"));
            var whiteConnectivity = ConnectivityEvaluation.Evaluate(_bitBoard.Context);

            _bitBoard.SetupBoard(FenHelper.CreateBoardState("4k3/8/4p3/3n4/8/8/8/4K3 w - - 0 1"));
            var blackConnectivity = ConnectivityEvaluation.Evaluate(_bitBoard.Context);

            whiteConnectivity.Should().Be(-blackConnectivity);
        }

        [Fact]
        public void KingSafetyShouldRewardPawnShield()
        {
            _bitBoard.SetupBoard(FenHelper.CreateBoardState("4k3/8/8/8/8/8/3PPP2/4K3 w - - 0 1"));
            var shieldedKingSafety = KingSafetyEvaluation.Evaluate(_bitBoard.Context, 24);

            _bitBoard.SetupBoard(FenHelper.CreateBoardState("4k3/8/8/8/8/8/8/4K3 w - - 0 1"));
            var exposedKingSafety = KingSafetyEvaluation.Evaluate(_bitBoard.Context, 24);

            shieldedKingSafety.Should().BeGreaterThan(exposedKingSafety);
        }

        [Fact]
        public void KingSafetyShouldPenalizeCoordinatedAttacksOnKingZone()
        {
            _bitBoard.SetupBoard(FenHelper.CreateBoardState("7k/4r3/8/8/1b6/5n2/8/4K3 w - - 0 1"));
            var attackedKingSafety = KingSafetyEvaluation.Evaluate(_bitBoard.Context, 24);

            _bitBoard.SetupBoard(FenHelper.CreateBoardState("r1b3nk/8/8/8/8/8/8/4K3 w - - 0 1"));
            var safeKingSafety = KingSafetyEvaluation.Evaluate(_bitBoard.Context, 24);

            attackedKingSafety.Should().BeLessThan(safeKingSafety);
        }

        [Fact]
        public void KingSafetyShouldPenalizeNearbyEnemyQueenTropism()
        {
            _bitBoard.SetupBoard(FenHelper.CreateBoardState("7k/8/8/8/4q3/8/8/4K3 w - - 0 1"));
            var nearbyQueenSafety = KingSafetyEvaluation.Evaluate(_bitBoard.Context, 24);

            _bitBoard.SetupBoard(FenHelper.CreateBoardState("q6k/8/8/8/8/8/8/4K3 w - - 0 1"));
            var distantQueenSafety = KingSafetyEvaluation.Evaluate(_bitBoard.Context, 24);

            nearbyQueenSafety.Should().BeLessThan(distantQueenSafety);
        }

        [Fact]
        public void KingSafetyShouldReverseForColorMirroredPositions()
        {
            _bitBoard.SetupBoard(FenHelper.CreateBoardState("4k3/8/8/8/8/8/3PPP2/4K3 w - - 0 1"));
            var whiteShelterScore = KingSafetyEvaluation.Evaluate(_bitBoard.Context, 24);

            _bitBoard.SetupBoard(FenHelper.CreateBoardState("4k3/3ppp2/8/8/8/8/8/4K3 w - - 0 1"));
            var blackShelterScore = KingSafetyEvaluation.Evaluate(_bitBoard.Context, 24);

            whiteShelterScore.Should().Be(-blackShelterScore);
        }

        [Fact]
        public void EvaluationShouldFavorSideToMoveWithExtraQueen()
        {
            _bitBoard.SetupBoard(FenHelper.CreateBoardState("4k3/8/8/8/8/8/8/4KQ2 w - - 0 1"));

            Evaluation.Evaluate(_bitBoard.Context).Should().BeInRange(850, 1050);
        }

        [Fact]
        public void EvaluationShouldReverseForBlackToMove()
        {
            _bitBoard.SetupBoard(FenHelper.CreateBoardState("4k3/8/8/8/8/8/8/4KQ2 b - - 0 1"));

            Evaluation.Evaluate(_bitBoard.Context).Should().BeInRange(-1050, -850);
        }

        [Fact]
        public void BishopPairShouldBeRewardedAndReverseWithColor()
        {
            _bitBoard.SetupBoard(FenHelper.CreateBoardState("4k3/8/8/8/8/8/8/2B1KB2 w - - 0 1"));
            MaterialEvaluation.EvaluateBishopPair(_bitBoard.Context).Should()
                .Be(MaterialEvaluation.BishopPairBonus);
            var whitePairContext = _bitBoard.Context;
            var whitePairBase = (whitePairContext.OpeningEvaluation * System.Math.Min(24, whitePairContext.GamePhase)
                + whitePairContext.EndgameEvaluation * (24 - System.Math.Min(24, whitePairContext.GamePhase))) / 24;
            Evaluation.Evaluate(whitePairContext).Should().Be(whitePairBase
                + MaterialEvaluation.BishopPairBonus
                + MobilityEvaluation.Evaluate(whitePairContext, System.Math.Min(24, whitePairContext.GamePhase))
                + ConnectivityEvaluation.Evaluate(whitePairContext)
                + DevelopmentEvaluation.Evaluate(whitePairContext, whitePairContext.GamePhase));

            _bitBoard.SetupBoard(FenHelper.CreateBoardState("2b1kb2/8/8/8/8/8/8/4K3 w - - 0 1"));
            MaterialEvaluation.EvaluateBishopPair(_bitBoard.Context).Should()
                .Be(-MaterialEvaluation.BishopPairBonus);
            var blackPairContext = _bitBoard.Context;
            var blackPairBase = (blackPairContext.OpeningEvaluation * System.Math.Min(24, blackPairContext.GamePhase)
                + blackPairContext.EndgameEvaluation * (24 - System.Math.Min(24, blackPairContext.GamePhase))) / 24;
            Evaluation.Evaluate(blackPairContext).Should().Be(blackPairBase
                - MaterialEvaluation.BishopPairBonus
                + MobilityEvaluation.Evaluate(blackPairContext, System.Math.Min(24, blackPairContext.GamePhase))
                + ConnectivityEvaluation.Evaluate(blackPairContext)
                + DevelopmentEvaluation.Evaluate(blackPairContext, blackPairContext.GamePhase));

            _bitBoard.SetupBoard(FenHelper.CreateBoardState("4k3/8/8/8/8/4B3/8/2B1K3 w - - 0 1"));
            MaterialEvaluation.EvaluateBishopPair(_bitBoard.Context).Should().Be(0);
        }

        [Theory]
        [InlineData("4k3/8/8/8/8/8/8/4K3 w - - 0 1", true)]
        [InlineData("4k3/8/8/8/8/8/8/3BK3 w - - 0 1", true)]
        [InlineData("4k3/8/8/8/8/8/8/3NK3 w - - 0 1", true)]
        [InlineData("4k3/8/8/8/8/8/8/2NNK3 w - - 0 1", true)]
        [InlineData("4k3/8/8/8/8/8/P7/4K3 w - - 0 1", false)]
        [InlineData("4k3/8/8/8/8/8/8/2BNK3 w - - 0 1", false)]
        public void InsufficientMaterialRecognizesOnlyImplementedDeadMaterialCases(string fen, bool expected)
        {
            _bitBoard.SetupBoard(FenHelper.CreateBoardState(fen));

            MaterialEvaluation.IsInsufficientMaterial(_bitBoard.Context).Should().Be(expected);
        }

        [Fact]
        public void InsufficientMaterialSearchReturnsDraw()
        {
            var board = new Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame("4k3/8/8/8/8/8/8/3BK3 w - - 0 1");

            var result = new SearchEngine(board, 4).Run(
                -SearchEngine.Infinity, SearchEngine.Infinity, 4);

            result.Item1.Should().Be(0);
            result.Item2.Should().BeEmpty();
        }

        [Theory]
        // bishop developed on e3 against still on c1
        [InlineData("4k3/8/8/8/8/4B3/8/4K3 w - - 0 1", "4k3/8/8/8/8/8/8/2B1K3 w - - 0 1")]
        // knight developed against still on g1
        [InlineData("4k3/8/8/8/8/5N2/8/4K3 w - - 0 1", "4k3/8/8/8/8/8/8/4K1N1 w - - 0 1")]
        // d pawn free against blocked by a bishop on d3
        [InlineData("4k3/8/8/8/8/4B3/3P4/4K3 w - - 0 1", "4k3/8/8/8/8/3B4/3P4/4K3 w - - 0 1")]
        // castled king side against king left in the centre without rights
        [InlineData("4k3/8/8/8/8/8/8/5RK1 w - - 0 1", "4k3/8/8/8/8/8/8/4K2R w - - 0 1")]
        // castled queen side against king left in the centre without rights
        [InlineData("4k3/8/8/8/8/8/8/2KR4 w - - 0 1", "4k3/8/8/8/8/8/8/R3K3 w - - 0 1")]
        // keeping the right to castle against having lost it
        [InlineData("4k3/8/8/8/8/8/8/4K2R w K - 0 1", "4k3/8/8/8/8/8/8/4K2R w - - 0 1")]
        // castled against only being able to castle
        [InlineData("4k3/8/8/8/8/8/8/5RK1 w - - 0 1", "4k3/8/8/8/8/8/8/4K2R w K - 0 1")]
        // rook shut in the corner does not count as castled
        [InlineData("4k3/8/8/8/8/8/8/5RK1 w - - 0 1", "4k3/8/8/8/8/8/8/6KR w - - 0 1")]
        public void DevelopmentShouldPreferTheFirstPosition(string betterFen, string worseFen)
        {
            _bitBoard.SetupBoard(FenHelper.CreateBoardState(betterFen));
            var better = DevelopmentEvaluation.Evaluate(_bitBoard.Context, 24);

            _bitBoard.SetupBoard(FenHelper.CreateBoardState(worseFen));
            var worse = DevelopmentEvaluation.Evaluate(_bitBoard.Context, 24);

            better.Should().BeGreaterThan(worse);
        }

        [Fact]
        public void DevelopmentShouldReverseForColorsAndFadeOutInTheEndgame()
        {
            _bitBoard.SetupBoard(FenHelper.CreateBoardState("4k3/8/8/8/8/8/8/2B2RK1 w - - 0 1"));
            var whiteScore = DevelopmentEvaluation.Evaluate(_bitBoard.Context, 24);
            DevelopmentEvaluation.Evaluate(_bitBoard.Context, 0).Should().Be(0);

            _bitBoard.SetupBoard(FenHelper.CreateBoardState("2b2rk1/8/8/8/8/8/8/4K3 w - - 0 1"));

            DevelopmentEvaluation.Evaluate(_bitBoard.Context, 24).Should().Be(-whiteScore);
        }

        [Fact]
        public void IsolatedPawnShouldReducePawnStructureScore()
        {
            _bitBoard.SetupBoard(FenHelper.CreateBoardState("4k3/8/8/8/8/8/P7/7K w - - 0 1"));

            Evaluation.EvaluatePawnStructure(_bitBoard.Context, false).Should().BeLessThan(0);
        }

        [Fact]
        public void DoubledPawnShouldReducePawnStructureScore()
        {
            _bitBoard.SetupBoard(FenHelper.CreateBoardState("4k3/8/8/8/8/P7/P7/7K w - - 0 1"));

            Evaluation.EvaluatePawnStructure(_bitBoard.Context, false).Should().BeLessThan(0);
        }

        [Fact]
        public void PassedPawnShouldIncreasePawnStructureScore()
        {
            _bitBoard.SetupBoard(FenHelper.CreateBoardState("4k3/4P3/8/8/8/8/8/7K w - - 0 1"));

            Evaluation.EvaluatePawnStructure(_bitBoard.Context, false).Should().BeGreaterThan(0);
        }

        [Fact]
        public void ConnectedPawnsShouldIncreasePawnStructureScore()
        {
            _bitBoard.SetupBoard(FenHelper.CreateBoardState("4k3/8/8/8/8/8/PP6/7K w - - 0 1"));

            Evaluation.EvaluatePawnStructure(_bitBoard.Context, false).Should().BeGreaterThan(0);
        }
    }
}
