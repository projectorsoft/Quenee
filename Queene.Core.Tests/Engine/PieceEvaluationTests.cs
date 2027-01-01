using FluentAssertions;
using Queene.Core.Engine.Search.Evaluation;
using Queene.Core.Models;
using Queene.Core.Tests.MoveGenerating;
using System;
using System.Linq;
using Xunit;

namespace Queene.Core.Tests.Engine
{
    public class PieceEvaluationTests : TestsBase
    {
        [Theory(DisplayName = "Should penalize blocked central pawns")]
        [InlineData("4k3/8/8/8/8/8/4P3/4K3 w - - 0 1", 0)]
        [InlineData("4k3/8/8/8/8/4N3/4P3/4K3 w - - 0 1", -15)]
        public void ShouldEvaluatePawns(string fen, int expected) =>
            PieceEvaluation.Pawns(White(fen)).Should().Be(expected);

        [Theory(DisplayName = "Should evaluate knights")]
        [InlineData("4k3/8/8/3N4/4P3/8/8/4K3 w - - 0 1", 3)]      //outpost
        [InlineData("4k3/8/8/3N4/2P1P3/8/8/4K3 w - - 0 1", 12)]   //outpost defended twice
        [InlineData("4k3/2p5/8/3N4/4P3/8/8/4K3 w - - 0 1", -7)]   //the c pawn can attack the knight
        [InlineData("N3k3/p7/8/8/8/8/8/4K3 w - - 0 1", -120)]     //trapped in the corner
        [InlineData("4k3/8/8/8/3P4/2N5/2P5/4K3 w - - 0 1", -24)]  //blocks the c pawn
        public void ShouldEvaluateKnights(string fen, int expected)
        {
            var side = White(fen);

            PieceEvaluation.Knights(side, PieceEvaluation.DefendedSquares(side)).Should().Be(expected);
        }

        [Theory(DisplayName = "Should evaluate bishops")]
        [InlineData("4k3/8/8/8/8/8/8/2B1KB2 w - - 0 1", 45)]       //pair, one of them undefended
        [InlineData("4k3/5p1B/6p1/8/8/8/8/4K3 w - - 0 1", -155)]   //trapped on h7
        [InlineData("4k3/8/5p1B/6p1/8/8/8/4K3 w - - 0 1", -55)]    //trapped on h6
        [InlineData("4k3/8/8/8/8/8/3P1P2/2B1K3 w - - 0 1", -11)]   //pawns on squares of its colour
        [InlineData("4k3/8/8/8/8/6P1/6B1/4K3 w - - 0 1", 5)]       //fianchetto
        public void ShouldEvaluateBishops(string fen, int expected)
        {
            var side = White(fen);

            PieceEvaluation.Bishops(side, PieceEvaluation.DefendedSquares(side)).Should().Be(expected);
        }

        [Theory(DisplayName = "Should evaluate rooks")]
        [InlineData("4k3/8/8/8/8/8/8/3RK3 w - - 0 1", 35)]         //open file
        [InlineData("4k3/3p4/8/8/8/8/8/3RK3 w - - 0 1", 25)]       //semi-open file
        [InlineData("4k3/8/8/8/3P4/8/8/3RK3 w - - 0 1", 27)]       //behind a passed pawn
        [InlineData("4k3/3R4/8/8/3P4/8/8/4K3 w - - 0 1", 32)]      //seventh rank, in front of the pawn
        [InlineData("4k3/8/8/8/8/8/8/5KR1 w - - 0 1", -5)]         //shut in by the king
        [InlineData("4k3/8/8/8/8/8/8/R2RK3 w - - 0 1", 80)]        //connected
        [InlineData("3qk3/8/8/8/8/8/8/3RK3 w - - 0 1", 40)]        //on the file of the queen
        public void ShouldEvaluateRooks(string fen, int expected) =>
            PieceEvaluation.Rooks(White(fen)).Should().Be(expected);

        [Theory(DisplayName = "Should evaluate queens")]
        [InlineData("4k3/8/8/8/8/8/8/1N1QKBN1 w - - 0 1", 0)]      //at home, far from the king
        [InlineData("4k3/8/8/7Q/8/8/8/1N2KBN1 w - - 0 1", -7)]     //out before three minor pieces
        public void ShouldEvaluateQueens(string fen, int expected) =>
            PieceEvaluation.Queens(White(fen)).Should().Be(expected);

        [Theory(DisplayName = "Should evaluate the king")]
        [InlineData("4k3/8/8/8/8/8/5PPP/6K1 w - - 0 1", false, 30)]
        [InlineData("4k3/8/8/8/8/5PPP/8/6K1 w - - 0 1", false, 15)]
        [InlineData("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1", false, 20)]
        [InlineData("4k3/p7/8/8/8/8/P7/7K w - - 0 1", true, -20)]  //far from all pawns
        [InlineData("4k3/p7/8/8/8/8/P7/K7 w - - 0 1", true, 0)]
        public void ShouldEvaluateKing(string fen, bool isEndGame, int expected) =>
            PieceEvaluation.King(White(fen), isEndGame).Should().Be(expected);

        [Theory(DisplayName = "Should evaluate attacks on the enemy king")]
        [InlineData("6k1/8/8/8/8/8/8/6RK w - - 0 1", 0)]           //one attacker is no danger
        [InlineData("6k1/8/8/8/8/8/8/5QRK w - - 0 1", 180)]
        public void ShouldEvaluateKingAttack(string fen, int expected) =>
            PieceEvaluation.KingAttack(White(fen)).Should().Be(expected);

        [Theory(DisplayName = "Should count squares pieces can safely move to")]
        [InlineData("4k3/8/8/8/8/8/8/N3K3 w - - 0 1", -8)]
        [InlineData("4k3/8/8/8/p7/8/8/N3K3 w - - 0 1", -12)]       //the pawn covers b3
        public void ShouldEvaluateMobility(string fen, int expected) =>
            PieceEvaluation.Mobility(White(fen)).Should().Be(expected);

        [Theory(DisplayName = "Should score mirrored positions equally")]
        [InlineData("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", 1)]
        [InlineData("r1bqkbnr/pppp1ppp/2n5/4p3/2B1P3/5N2/PPPP1PPP/RNBQK2R b KQkq - 3 3", 2)]
        [InlineData("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1", 3)]
        [InlineData("8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1", 4)]
        public void ShouldBeSymmetric(string fen, int seed)
        {
            var random = new Random(seed);

            for (int game = 0; game < 20; game++)
            {
                var board = CreateBoard(fen);

                for (int ply = 0; ply < 60; ply++)
                {
                    var position = board.GetFen();
                    Evaluate(Mirror(position)).Should().Be(Evaluate(position), position);

                    var moves = board.GenerateMoves();

                    if (moves.Length == 0)
                        break;

                    board.MakeMove(moves[random.Next(moves.Length)]);
                }
            }
        }

        //swaps the colours and turns the board upside down
        private static string Mirror(string fen)
        {
            static string SwapCase(string text) =>
                string.Concat(text.Select(c => char.IsUpper(c) ? char.ToLower(c) : char.ToUpper(c)));

            var parts = fen.Split(' ');
            parts[0] = string.Join('/', SwapCase(parts[0]).Split('/').Reverse());
            parts[1] = parts[1] == "w" ? "b" : "w";

            if (parts[2] != "-")
                parts[2] = string.Concat(SwapCase(parts[2]).OrderBy(c => "KQkq".IndexOf(c)));

            if (parts[3] != "-")
                parts[3] = $"{parts[3][0]}{(parts[3][1] == '3' ? '6' : '3')}";

            return string.Join(' ', parts);
        }

        private int Evaluate(string fen) => Evaluation.Evaluate(CreateBoard(fen).BoardContext);

        private PieceEvaluation.Side White(string fen) => new(CreateBoard(fen).BoardContext, Player.White);

        private Board CreateBoard(string fen)
        {
            var board = new Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame(fen);

            return board;
        }
    }
}
