using FluentAssertions;
using Queene.Core.Consts;
using Queene.Core.Enums;
using Queene.Core.Models;
using Queene.Core.MovesGenerating;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Queene.Core.Tests.MoveGenerating.Pieces
{
    /// <summary>
    /// Verifies the complete set of moves of one piece type: nothing missing and nothing extra
    /// </summary>
    public abstract class PieceTestsBase : TestsBase
    {
        /// <summary>
        /// Positions with checks, pins, castling, en passant and promotions, walked a few plies deep
        /// </summary>
        public static IEnumerable<object[]> ReferencePositions()
        {
            yield return new object[] { "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", 3 };
            yield return new object[] { "r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1", 3 };
            yield return new object[] { "8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1", 4 };
            yield return new object[] { "r3k2r/Pppp1ppp/1b3nbN/nP6/BBP1P3/q4N2/Pp1P2PP/R2Q1RK1 w kq - 0 1", 3 };
            yield return new object[] { "rnbq1k1r/pp1Pbppp/2p5/8/2B5/8/PPP1NnPP/RNBQK2R w KQ - 1 8", 3 };
            yield return new object[] { "r4rk1/1pp1qppp/p1np1n2/2b1p1B1/2B1P1b1/P1NP1N2/1PP1QPPP/R4RK1 w - - 0 10", 2 };
            yield return new object[] { "8/8/1k6/2b5/2pP4/8/5K2/8 b - d3 0 1", 4 };
            yield return new object[] { "r3k2r/1b4bq/8/8/8/8/7B/R3K2R w KQkq - 0 1", 3 };
            yield return new object[] { "r3k2r/8/3Q4/8/8/5q2/8/R3K2R b KQkq - 0 1", 3 };
            yield return new object[] { "4k3/1q2r2b/8/3QRB2/2NPKP1r/3BRN2/2b3q1/1r5q w - - 0 1", 2 };
        }

        /// <param name="expected">Moves separated by commas, e.g. "e2e4, e7e8=q, e1g1 castle"</param>
        protected void ShouldGenerate(PieceTypeEnum pieceType, string fen, string expected,
            MoveGenerationTypeEnum generationType = MoveGenerationTypeEnum.All)
        {
            var board = new Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame(fen);

            var moves = board.GenerateMoves(generationType)
                .Where(m => board.BoardContext.Squares[m.GetFromSquare()] == pieceType)
                .Select(Name);

            moves.Should().BeEquivalentTo(expected.Split(',', System.StringSplitOptions.RemoveEmptyEntries).Select(m => m.Trim()));
        }

        /// <summary>
        /// Compares moves of one piece type with ReferencePosition in every position of the tree
        /// </summary>
        protected void ShouldMatchReference(PieceTypeEnum pieceType, string fen, int depth)
        {
            var board = new Board(_bitBoardContextConverter, _zorbistHash);
            board.NewGame(fen);

            Compare(board, ReferencePosition.FromFen(fen), Symbol(pieceType), depth, fen);
        }

        private static void Compare(Board board, ReferencePosition position, char piece, int depth, string line)
        {
            AssertOccupancy(board, line);

            var expected = position.LegalMoves().ToList();

            foreach (var generationType in new[] { MoveGenerationTypeEnum.All, MoveGenerationTypeEnum.OnlyCaptures })
            {
                var wanted = expected
                    .Where(m => m.Piece == piece && (generationType == MoveGenerationTypeEnum.All || m.IsCapture))
                    .Select(m => m.Name)
                    .OrderBy(m => m, System.StringComparer.Ordinal)
                    .ToList();

                var actual = board.GenerateMoves(generationType)
                    .Where(m => Symbol(board.BoardContext.Squares[m.GetFromSquare()]) == piece)
                    .Select(Name)
                    .OrderBy(m => m, System.StringComparer.Ordinal)
                    .ToList();

                if (!actual.SequenceEqual(wanted))
                    Assert.Fail($"{generationType} moves differ after '{line}'. " +
                        $"Missing: {string.Join(", ", wanted.Except(actual))}. Unexpected: {string.Join(", ", actual.Except(wanted))}");
            }

            if (depth <= 1)
                return;

            //all moves of all pieces are walked, so both implementations have to agree on them
            var moves = board.GenerateMoves().ToDictionary(Name);
            moves.Keys.Should().BeEquivalentTo(expected.Select(m => m.Name), "moves after '{0}' should match", line);

            foreach (var reference in expected)
            {
                var extMove = board.MakeMove(moves[reference.Name]);
                Compare(board, position.Apply(reference), piece, depth - 1, $"{line} {reference.Name}");
                board.UnmakeMove(extMove);
                AssertOccupancy(board, $"{line} {reference.Name}, unmade");
            }
        }

        //occupancy is updated incrementally, so it must stay equal to the pieces of both players
        private static void AssertOccupancy(Board board, string line)
        {
            var context = board.BoardContext;
            var pieces = context.Pieces[BoardContext.Index(0, PieceTypeEnum.All)] | context.Pieces[BoardContext.Index(1, PieceTypeEnum.All)];

            if (context.OccupiedSquares != pieces)
                Assert.Fail($"Occupied squares differ from the pieces after '{line}'");
        }

        private static string Name(Move move)
        {
            var name = (BoardConsts.SQUARES_NAMES[move.GetFromSquare()] + BoardConsts.SQUARES_NAMES[move.GetToSquare()]).ToLowerInvariant();

            return move.GetMoveType() switch
            {
                MoveTypeEnum.Promotion => $"{name}={Symbol(move.GetPromotionPieceType())}",
                MoveTypeEnum.EnPassante => name + " ep",
                MoveTypeEnum.Castle => name + " castle",
                _ => name
            };
        }

        private static char Symbol(PieceTypeEnum pieceType)
        {
            return pieceType switch
            {
                PieceTypeEnum.Pawn => 'p',
                PieceTypeEnum.Knight => 'n',
                PieceTypeEnum.Bishop => 'b',
                PieceTypeEnum.Rook => 'r',
                PieceTypeEnum.Queen => 'q',
                PieceTypeEnum.King => 'k',
                _ => '.'
            };
        }
    }
}
