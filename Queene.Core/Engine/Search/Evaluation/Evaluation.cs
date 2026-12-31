using Queene.Core.Enums;
using Queene.Core.Models;
using Queene.Core.MovesGenerating;
using Queene.Core.MovesGenerating.Pieces;
using System.Numerics;

namespace Queene.Core.Engine.Search.Evaluation
{
    /// <summary>
    /// Material and piece-square tables of the Simplified Evaluation Function
    /// </summary>
    public static class Evaluation
    {
        public static readonly int[] SideToMoveMultiplier = [-1, 1];

        //tables start at a8 while bit 0 of a bitboard is h1: xor turns a square into a table index,
        //for black it also mirrors the board
        private static readonly int[] TableIndexXor = [7, 63];

        /// <returns>Score in centipawns from the point of view of the side to move</returns>
        public static int Evaluate(BoardContext context)
        {
            var kingTable = IsEndGame(context) ? PieceSquareTables.KingEndGame : PieceSquareTables.KingMiddleGame;
            var score = EvaluatePlayer(context, Player.White, kingTable) - EvaluatePlayer(context, Player.Black, kingTable);

            return score * SideToMoveMultiplier[context.Player.Current];
        }

        /// <summary>
        /// Every side which has a queen has no other piece except at most one knight or bishop.
        /// Positions without queens are end games too.
        /// </summary>
        public static bool IsEndGame(BoardContext context) =>
            IsEndGameSide(context, Player.White) && IsEndGameSide(context, Player.Black);

        private static bool IsEndGameSide(BoardContext context, int player)
        {
            var queens = Count(context, player, PieceTypeEnum.Queen);

            return queens == 0
                || (queens == 1
                    && Count(context, player, PieceTypeEnum.Rook) == 0
                    && Count(context, player, PieceTypeEnum.Knight) + Count(context, player, PieceTypeEnum.Bishop) <= 1);
        }

        private static int Count(BoardContext context, int player, PieceTypeEnum pieceType) =>
            BitOperations.PopCount(context.Pieces[BoardContext.Index(player, pieceType)]);

        //the kings are always on the board, so their material value cancels out and is left out
        private static int EvaluatePlayer(BoardContext context, int player, int[] kingTable) =>
            EvaluatePieces(context, player, PieceTypeEnum.Pawn, Pawn.Value, PieceSquareTables.Pawn)
            + EvaluatePieces(context, player, PieceTypeEnum.Knight, Knight.Value, PieceSquareTables.Knight)
            + EvaluatePieces(context, player, PieceTypeEnum.Bishop, Bishop.Value, PieceSquareTables.Bishop)
            + EvaluatePieces(context, player, PieceTypeEnum.Rook, Rook.Value, PieceSquareTables.Rook)
            + EvaluatePieces(context, player, PieceTypeEnum.Queen, Queen.Value, PieceSquareTables.Queen)
            + EvaluatePieces(context, player, PieceTypeEnum.King, 0, kingTable);

        private static int EvaluatePieces(BoardContext context, int player, PieceTypeEnum pieceType, int value, int[] table)
        {
            var score = 0;

            for (var pieces = context.Pieces[BoardContext.Index(player, pieceType)]; pieces != 0; pieces &= pieces - 1)
                score += value + table[BitOperations.TrailingZeroCount(pieces) ^ TableIndexXor[player]];

            return score;
        }
    }
}
