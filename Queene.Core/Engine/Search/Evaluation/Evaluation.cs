using Queene.Core.Enums;
using Queene.Core.Models;
using Queene.Core.MovesGenerating;
using Queene.Core.MovesGenerating.Pieces;
using System;
using System.Numerics;

namespace Queene.Core.Engine.Search.Evaluation
{
    /// <summary>
    /// Material and piece-square tables of the Simplified Evaluation Function, and the rules of PieceEvaluation, PawnStructure and PassedPawnEvaluation
    /// </summary>
    public static class Evaluation
    {
        public static readonly int[] SideToMoveMultiplier = [-1, 1];

        //one for every thread of the parallel search, so no locks are needed
        [ThreadStatic]
        private static PawnHashTable _pawnTable;

        //tables start at a8 while bit 0 of a bitboard is h1: xor turns a square into a table index,
        //for black it also mirrors the board
        private static readonly int[] TableIndexXor = [7, 63];

        /// <returns>Score in centipawns from the point of view of the side to move</returns>
        public static int Evaluate(BoardContext context)
        {
            var isEndGame = IsEndGame(context);
            var pawns = (_pawnTable ??= new PawnHashTable()).Evaluate(
                context.Pieces[BoardContext.Index(Player.White, PieceTypeEnum.Pawn)],
                context.Pieces[BoardContext.Index(Player.Black, PieceTypeEnum.Pawn)]);
            var score = MaterialAndSquares(context, isEndGame) + PieceEvaluation.Evaluate(context, isEndGame)
                + (isEndGame ? pawns.EndGame : pawns.MiddleGame) + PassedPawnEvaluation.Evaluate(context, pawns.Passed, isEndGame);

            return score * SideToMoveMultiplier[context.Player.Current];
        }

        /// <returns>Material and piece-square tables only, white minus black</returns>
        public static int MaterialAndSquares(BoardContext context, bool isEndGame)
        {
            var kingTable = isEndGame ? PieceSquareTables.KingEndGame : PieceSquareTables.KingMiddleGame;

            return EvaluatePlayer(context, Player.White, kingTable) - EvaluatePlayer(context, Player.Black, kingTable);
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
