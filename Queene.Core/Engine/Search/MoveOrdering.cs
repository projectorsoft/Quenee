using Queene.Core.Enums;
using Queene.Core.Models;
using Queene.Core.MovesGenerating;
using System;

namespace Queene.Core.Engine.Search
{
    /// <summary>
    /// Scores moves so that the likely good ones are searched first and alpha-beta cuts off sooner,
    /// see https://www.chessprogramming.org/Move_Ordering
    /// Captures are ordered by MVV-LVA: most valuable victim first, then least valuable attacker.
    /// </summary>
    public static class MoveOrdering
    {
        //indexed by PieceTypeEnum: knight, bishop, rook, queen, pawn, king
        private static readonly int[] Ranks = [2, 3, 4, 5, 1, 6];

        //greater than any attacker rank, so the victim always decides first
        private const int VictimWeight = 8;

        /// <returns>Positive for captures and queen promotions, zero for quiet moves, negative for underpromotions</returns>
        public static int Score(BoardContext context, Move move)
        {
            var moveType = move.GetMoveType();
            var victim = moveType == MoveTypeEnum.EnPassante
                ? PieceTypeEnum.Pawn
                : context.GetPieceType(move.GetToSquare(), context.Player.Oponnent);

            var score = victim == PieceTypeEnum.Empty
                ? 0
                : (Ranks[(int)victim] * VictimWeight) - Ranks[(int)context.Squares[move.GetFromSquare()]];

            if (moveType != MoveTypeEnum.Promotion)
                return score;

            //other promotions are rarely better than the queen one
            return move.GetPromotionPieceType() == PieceTypeEnum.Queen
                ? score + (Ranks[(int)PieceTypeEnum.Queen] * VictimWeight)
                : -1;
        }

        /// <summary>
        /// Has to be called before any of the moves is made
        /// </summary>
        public static void ScoreMoves(BoardContext context, ReadOnlySpan<Move> moves, Span<int> scores)
        {
            for (int i = 0; i < moves.Length; i++)
                scores[i] = Score(context, moves[i]);
        }

        /// <summary>
        /// Puts the best of the remaining moves at the index. Picking one at a time is cheaper than sorting,
        /// as after a cut off the rest is never needed.
        /// </summary>
        public static Move PickBest(Span<Move> moves, Span<int> scores, int index)
        {
            var best = index;

            for (int i = index + 1; i < moves.Length; i++)
                if (scores[i] > scores[best])
                    best = i;

            (moves[index], moves[best]) = (moves[best], moves[index]);
            (scores[index], scores[best]) = (scores[best], scores[index]);

            return moves[index];
        }
    }
}
