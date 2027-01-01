using FluentAssertions;
using Queene.Core.Consts;
using Queene.Core.Enums;
using Queene.Core.Models;
using Queene.Core.Notation;
using Queene.Core.Tests.MoveGenerating;
using System;
using System.Linq;
using Xunit;

namespace Queene.Core.Tests.Notation
{
    public class SanFormatterTests : TestsBase
    {
        private const string Start = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

        [Theory(DisplayName = "Should write moves in standard algebraic notation")]
        [InlineData(Start, "e2e4", "e4")]
        [InlineData(Start, "g1f3", "Nf3")]
        [InlineData("4k3/8/8/3p4/4P3/8/8/4K3 w - - 0 1", "e4d5", "exd5")]
        [InlineData("4k3/8/8/3pP3/8/8/8/4K3 w - d6 0 1", "e5d6", "exd6")]          //en passant
        [InlineData("4k3/8/8/3p4/8/4N3/8/4K3 w - - 0 1", "e3d5", "Nxd5")]
        [InlineData("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1", "e1g1", "O-O")]
        [InlineData("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1", "e1c1", "O-O-O")]
        [InlineData("r3k2r/8/8/8/8/8/8/R3K2R b KQkq - 0 1", "e8g8", "O-O")]
        [InlineData("4k3/8/8/8/8/5N2/8/1N2K3 w - - 0 1", "b1d2", "Nbd2")]          //files differ
        [InlineData("4k3/8/8/R7/8/8/8/R3K3 w - - 0 1", "a1a3", "R1a3")]            //same file
        [InlineData("1k6/8/8/8/4Q2Q/8/8/1K5Q w - - 0 1", "h4e1", "Qh4e1")]         //both needed
        [InlineData("4r2k/8/8/8/8/2N1N3/8/4K3 w - - 0 1", "c3d5", "Nd5")]          //the other knight is pinned
        [InlineData("7k/8/8/8/8/8/8/R3K3 w - - 0 1", "a1a8", "Ra8+")]
        [InlineData("6k1/5ppp/8/8/8/8/8/R3K3 w - - 0 1", "a1a8", "Ra8#")]
        [InlineData("4k3/8/8/8/8/8/8/R3K3 w Q - 0 1", "e1c1", "O-O-O")]
        [InlineData("3k4/8/8/8/8/8/8/R3K3 w Q - 0 1", "e1c1", "O-O-O+")]
        public void ShouldFormat(string fen, string move, string expected)
        {
            var game = CreateGame(fen);

            SanFormatter.Format(game, Find(game, move)).Should().Be(expected);
        }

        [Theory(DisplayName = "Should write the promoted piece")]
        [InlineData(PieceTypeEnum.Queen, "e8=Q+")]
        [InlineData(PieceTypeEnum.Knight, "e8=N")]
        public void ShouldFormatPromotion(PieceTypeEnum promoted, string expected)
        {
            var game = CreateGame("7k/4P3/8/8/8/8/8/4K3 w - - 0 1");
            var move = game.GenerateMoves().Single(m => m.IsPromotionMove() && m.GetPromotionPieceType() == promoted);

            SanFormatter.Format(game, move).Should().Be(expected);
        }

        [Theory(DisplayName = "Should write every move differently and keep the position")]
        [InlineData(Start, 1)]
        [InlineData("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1", 2)]
        [InlineData("8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1", 3)]
        public void ShouldBeUnique(string fen, int seed)
        {
            var random = new Random(seed);

            for (int run = 0; run < 10; run++)
            {
                var game = CreateGame(fen);

                for (int ply = 0; ply < 60; ply++)
                {
                    var position = game.GetFen();
                    var moves = game.GenerateMoves();

                    if (moves.Length == 0)
                        break;

                    moves.Select(m => SanFormatter.Format(game, m)).Should().OnlyHaveUniqueItems(position);
                    game.GetFen().Should().Be(position);

                    game.MakeMove(moves[random.Next(moves.Length)]);
                }
            }
        }

        private static Move Find(Game game, string move) => game.GenerateMoves().Single(m =>
            (BoardConsts.SQUARES_NAMES[m.GetFromSquare()] + BoardConsts.SQUARES_NAMES[m.GetToSquare()])
                .Equals(move, StringComparison.OrdinalIgnoreCase));

        private Game CreateGame(string fen)
        {
            var game = new Game(_bitBoardContextConverter, _magicsBinaryPersister, _zorbistHash);
            game.SetupPosition(fen);

            return game;
        }
    }
}
