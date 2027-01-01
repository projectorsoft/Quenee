using Queene.Core.Consts;
using Queene.Core.Enums;
using Queene.Core.Models;
using System;
using System.Globalization;
using System.Text;

namespace Queene.Core.Notation
{
    /// <summary>
    /// Standard algebraic notation of moves, like Nf3, exd5, O-O or e8=Q+,
    /// see https://www.chessprogramming.org/Algebraic_Chess_Notation
    /// </summary>
    public static class SanFormatter
    {
        /// <param name="game">Position before the move. The move is made and taken back to find checks.</param>
        /// <param name="move">Legal move in the position</param>
        public static string Format(IQueeneGame game, Move move)
        {
            ArgumentNullException.ThrowIfNull(game);

            var text = FormatWithoutCheck(game, move);

            game.MakeMove(move);
            var replies = game.GenerateMoves();
            var isCheck = game.Context.IsCheck;
            game.UnmakeMove();

            return isCheck ? text + (replies.Length == 0 ? "#" : "+") : text;
        }

        private static string FormatWithoutCheck(IQueeneGame game, Move move)
        {
            var from = move.GetFromSquare();
            var to = move.GetToSquare();

            //bit 0 is h1, so the destination of the king side castling is the lower square
            if (move.IsCastleMove())
                return to < from ? "O-O" : "O-O-O";

            var pieceType = game.Context.Squares[from];
            var isCapture = move.IsEnPassantMove() || (game.Context.OccupiedSquares & (1UL << to)) != 0;
            var text = new StringBuilder();

            if (pieceType != PieceTypeEnum.Pawn)
                text.Append(Letter(pieceType)).Append(Disambiguation(game, move, pieceType));
            else if (isCapture)
                text.Append(File(from));

            if (isCapture)
                text.Append('x');

            text.Append(File(to)).Append(Rank(to));

            if (move.IsPromotionMove())
                text.Append('=').Append(Letter(move.GetPromotionPieceType()));

            return text.ToString();
        }

        //the file, the rank or both of the source square, when another piece of the type can move there too
        private static string Disambiguation(IQueeneGame game, Move move, PieceTypeEnum pieceType)
        {
            var from = move.GetFromSquare();
            bool isAmbiguous = false, sameFile = false, sameRank = false;

            //only legal moves count, a pinned piece does not
            foreach (var other in game.GenerateMoves())
            {
                var otherFrom = other.GetFromSquare();

                if (otherFrom == from || other.GetToSquare() != move.GetToSquare() || game.Context.Squares[otherFrom] != pieceType)
                    continue;

                isAmbiguous = true;
                sameFile |= File(otherFrom) == File(from);
                sameRank |= Rank(otherFrom) == Rank(from);
            }

            if (!isAmbiguous)
                return "";

            if (!sameFile)
                return File(from).ToString();

            return sameRank ? $"{File(from)}{Rank(from)}" : Rank(from).ToString(CultureInfo.InvariantCulture);
        }

        private static char Letter(PieceTypeEnum pieceType) => pieceType switch
        {
            PieceTypeEnum.Knight => 'N',
            PieceTypeEnum.Bishop => 'B',
            PieceTypeEnum.Rook => 'R',
            PieceTypeEnum.Queen => 'Q',
            PieceTypeEnum.King => 'K',
            _ => throw new ArgumentOutOfRangeException(nameof(pieceType), pieceType, "Piece has no letter")
        };

        private static char File(int square) => char.ToLowerInvariant(BoardConsts.SQUARES_NAMES[square][0]);

        private static int Rank(int square) => square / 8 + 1;
    }
}
