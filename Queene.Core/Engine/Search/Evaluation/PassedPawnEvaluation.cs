using Queene.Core.Enums;
using Queene.Core.Models;
using Queene.Core.MovesGenerating;
using System;
using System.Numerics;

namespace Queene.Core.Engine.Search.Evaluation
{
    /// <summary>
    /// Rules for passed pawns which depend on the pieces, so they can not be kept in the pawn hash table,
    /// see https://www.chessprogramming.org/Passed_Pawn
    /// The values are a choice of this engine. All scores are centipawns.
    /// </summary>
    public static class PassedPawnEvaluation
    {
        private const int Unstoppable = 500;
        private const int UnstoppableMove = -10; //for every move left to the promotion
        private const int MaxKingDistance = 5; //further away makes no difference

        //for every square of difference between the kings, by rank as the owner of the pawn sees it
        private static readonly int[] KingDistance = [0, 0, 1, 2, 4, 6, 8, 0];

        private const ulong FileH = 0x0101010101010101;

        /// <param name="passed">Passed pawns of both players</param>
        /// <returns>Score of white minus score of black</returns>
        public static int Evaluate(BoardContext context, ulong passed, bool isEndGame)
        {
            if (passed == 0)
                return 0;

            var pawnEnding = HasOnlyPawns(context, Player.White) && HasOnlyPawns(context, Player.Black);

            return EvaluateSide(context, passed, Player.White, isEndGame, pawnEnding)
                - EvaluateSide(context, passed, Player.Black, isEndGame, pawnEnding);
        }

        private static int EvaluateSide(BoardContext context, ulong passed, int player, bool isEndGame, bool pawnEnding)
        {
            var enemy = player ^ 1;
            var enemyPieces = context.Pieces[BoardContext.Index(enemy, PieceTypeEnum.All)];
            var ownKing = KingSquare(context, player);
            var enemyKing = KingSquare(context, enemy);
            var score = 0;
            //only the fastest of the pawns which can not be caught counts
            var unstoppable = 0;

            for (var pawns = passed & context.Pieces[BoardContext.Index(player, PieceTypeEnum.Pawn)]; pawns != 0; pawns &= pawns - 1)
            {
                var square = BitOperations.TrailingZeroCount(pawns);
                var rank = player == Player.White ? square / 8 : 7 - square / 8;
                var stop = player == Player.White ? square + 8 : square - 8;

                //a blockaded pawn is worth half as much
                if ((enemyPieces & (1UL << stop)) != 0)
                    score -= (isEndGame ? PawnStructure.PassedEndGame[rank] : PawnStructure.PassedMiddleGame[rank]) / 2;

                if (isEndGame)
                    score += KingDistance[rank] * (Math.Min(Distance(enemyKing, stop), MaxKingDistance)
                        - Math.Min(Distance(ownKing, stop), MaxKingDistance));

                if (pawnEnding && IsUnstoppable(context, player, square, out var moves))
                    unstoppable = Math.Max(unstoppable, Unstoppable + UnstoppableMove * moves);
            }

            return score + unstoppable;
        }

        /// <summary>
        /// Rule of the square: nothing stands in the way of the pawn and the enemy king is too far to catch it,
        /// see https://www.chessprogramming.org/Square_Rule
        /// </summary>
        private static bool IsUnstoppable(BoardContext context, int player, int square, out int moves)
        {
            var isWhite = player == Player.White;
            var rank = square / 8;
            var relative = isWhite ? rank : 7 - rank;
            //the first move can be a double one
            moves = Math.Min(7 - relative, 5);

            var ahead = isWhite ? ulong.MaxValue << (8 * (rank + 1)) : (1UL << (8 * rank)) - 1;

            if ((context.OccupiedSquares & ahead & (FileH << (square % 8))) != 0)
                return false;

            var promotion = (isWhite ? 56 : 0) + square % 8;
            var tempo = context.Player.Current == player ? 0 : 1;

            return Distance(KingSquare(context, player ^ 1), promotion) - tempo > moves;
        }

        private static bool HasOnlyPawns(BoardContext context, int player) =>
            context.Pieces[BoardContext.Index(player, PieceTypeEnum.All)]
                == (context.Pieces[BoardContext.Index(player, PieceTypeEnum.Pawn)]
                    | context.Pieces[BoardContext.Index(player, PieceTypeEnum.King)]);

        private static int KingSquare(BoardContext context, int player) =>
            BitOperations.TrailingZeroCount(context.Pieces[BoardContext.Index(player, PieceTypeEnum.King)]);

        //number of king moves between the squares
        private static int Distance(int from, int to) =>
            Math.Max(Math.Abs(from / 8 - to / 8), Math.Abs(from % 8 - to % 8));
    }
}
